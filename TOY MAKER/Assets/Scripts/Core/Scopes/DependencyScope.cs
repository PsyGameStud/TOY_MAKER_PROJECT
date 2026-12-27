using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Core.DI.Dependency;
using Cysharp.Threading.Tasks;

namespace Core.DI.Scopes
{
    /// <summary>
    /// Набор сервисов и конфигов с общим жизненным циклом.
    /// Глобальный scope живёт всю игру, scope сцены — пока загружена сцена; сценовый ищет
    /// зависимости сначала у себя, потом у родителя, поэтому может перекрыть глобальный сервис.
    ///
    /// Жизненный цикл: регистрация → <see cref="InitializePendingAsync"/> (инъекция, Initialize,
    /// PostInitialize в порядке зависимостей) → <see cref="DisposeAsync"/> (в обратном порядке).
    ///
    /// Не зависит от UnityEngine — проверяется обычными тестами.
    /// </summary>
    public sealed class DependencyScope
    {
        /// <summary>
        /// Обязательная зависимость не нашлась → InjectionException (true) или только лог (false).
        /// Container включает это в редакторе и dev-билде.
        /// </summary>
        public static bool FailFast { get; set; }

        /// <summary>Куда писать ошибки. Container подставляет Debug.LogError.</summary>
        public static Action<string> LogError { get; set; }

        private static ConditionalWeakTable<object, object> _injected = new();
        private static readonly object INJECTED_MARKER = new();

        private readonly Dictionary<Type, object> _services = new();
        private readonly Dictionary<Type, object> _configs = new();
        private readonly List<object> _pending = new();
        private readonly List<object> _initialized = new();
        private readonly HashSet<object> _failed = new(ReferenceComparer.Instance);

        private UniTaskCompletionSource _currentRun;

        public DependencyScope(string name, DependencyScope parent = null)
        {
            Name = name;
            Parent = parent;
        }

        public string Name { get; }
        public DependencyScope Parent { get; }
        public ScopeState State { get; private set; } = ScopeState.Ready;

        /// <summary>Прогресс текущей инициализации, 0…1. Вне инициализации — 1.</summary>
        public float Progress { get; private set; } = 1f;

        /// <summary>Есть что инициализировать или инициализация идёт прямо сейчас.</summary>
        public bool IsBusy => _currentRun != null || _pending.Count > 0;

        public bool HasFailedServices => _failed.Count > 0;

        /// <summary>Сервисы в порядке, в котором они были проинициализированы.</summary>
        public IReadOnlyList<object> InitializedServices => _initialized;

        /// <summary>Сброс общей таблицы «уже проинжекчено» (новый запуск Play Mode без Domain Reload).</summary>
        internal static void ResetInjectionTracking() => _injected = new ConditionalWeakTable<object, object>();

        // ------------------------------ RESOLVE ------------------------------

        /// <summary>Сервис или конфиг этого scope, иначе — родителя.</summary>
        public bool TryResolve(Type type, out object value)
        {
            for (DependencyScope scope = this; scope != null; scope = scope.Parent)
            {
                if (scope._services.TryGetValue(type, out value) || scope._configs.TryGetValue(type, out value))
                    return true;
            }

            value = null;
            return false;
        }

        public bool CanResolve(Type type) => TryResolve(type, out _);

        // ------------------------------ REGISTRATION ------------------------------

        /// <summary>
        /// Регистрирует экземпляр под контрактами (по умолчанию — под его собственным типом).
        /// Возвращает контракты, которые реально зарегистрированы: именно их нужно снять при выгрузке.
        /// </summary>
        public IReadOnlyList<Type> RegisterService(object instance, params Type[] contractTypes)
        {
            var registered = new List<Type>();
            ThrowIfDisposed();

            if (instance == null)
            {
                Error($"[{Name}] Trying to register a null service instance.");
                return registered;
            }

            if (contractTypes == null || contractTypes.Length == 0)
                contractTypes = new[] { instance.GetType() };

            foreach (Type contract in contractTypes)
            {
                if (contract == null)
                    continue;

                if (!contract.IsInstanceOfType(instance))
                {
                    Error($"[{Name}] '{instance.GetType().Name}' does not implement contract '{contract.Name}'.");
                    continue;
                }

                if (_services.TryGetValue(contract, out object existing))
                {
                    if (!ReferenceEquals(existing, instance))
                        Error($"[{Name}] Contract '{contract.Name}' is already registered by '{existing.GetType().Name}'. Registration of '{instance.GetType().Name}' skipped.");
                    continue;
                }

                _services.Add(contract, instance);
                registered.Add(contract);
            }

            if (registered.Count > 0 && !IsKnown(instance))
            {
                _pending.Add(instance);
                if (_currentRun == null)
                    State = ScopeState.Registering;
            }

            return registered;
        }

        public bool RegisterConfig(Type configType, object config)
        {
            ThrowIfDisposed();

            if (config == null)
            {
                Error($"[{Name}] Trying to register a null config for '{configType?.Name}'.");
                return false;
            }

            if (_configs.TryGetValue(configType, out object existing))
            {
                if (!ReferenceEquals(existing, config))
                    Error($"[{Name}] Config '{configType.Name}' is already registered. Registration skipped.");
                return false;
            }

            _configs.Add(configType, config);
            return true;
        }

        public void UnregisterConfig(Type configType) => _configs.Remove(configType);

        /// <summary>
        /// Снимает контракты. Экземпляр, у которого не осталось ни одного контракта, освобождается
        /// (в порядке, обратном инициализации).
        /// </summary>
        public async UniTask UnregisterAsync(IReadOnlyList<Type> contractTypes)
        {
            if (State == ScopeState.Disposed)
                return;

            var candidates = new List<object>();
            foreach (Type contract in contractTypes)
            {
                if (_services.TryGetValue(contract, out object instance))
                {
                    _services.Remove(contract);
                    if (!candidates.Contains(instance, ReferenceComparer.Instance))
                        candidates.Add(instance);
                }
            }

            List<object> orphans = candidates.Where(instance => !_services.ContainsValue(instance)).ToList();
            await DisposeInstancesAsync(orphans);
        }

        // ------------------------------ INITIALIZATION ------------------------------

        /// <summary>
        /// Инъекция и Initialize / PostInitialize для всех ещё не обработанных сервисов —
        /// в порядке зависимостей. Повторный вызов во время работы дождётся текущего прохода
        /// и обработает то, что успели зарегистрировать за это время.
        /// </summary>
        public async UniTask InitializePendingAsync()
        {
            while (true)
            {
                if (State == ScopeState.Disposed)
                    return;

                if (_currentRun != null)
                {
                    await _currentRun.Task;
                    continue;
                }

                if (_pending.Count == 0)
                    return;

                await RunAsync();
            }
        }

        private async UniTask RunAsync()
        {
            var run = new UniTaskCompletionSource();
            _currentRun = run;
            State = ScopeState.Initializing;
            Progress = 0f;

            try
            {
                List<object> batch = _pending.ToList();
                _pending.Clear();

                foreach (object instance in batch)
                {
                    try
                    {
                        Inject(instance);
                    }
                    catch (Exception exception)
                    {
                        MarkFailed(instance, "[Inject]", exception);
                    }
                }

                List<object> order = InitializationOrder.Sort(batch, LocalDependenciesOf, out var cycles);
                foreach (IReadOnlyList<object> cycle in cycles)
                    Error($"[{Name}] Dependency cycle: {string.Join(" → ", cycle.Select(o => o.GetType().Name))}. These services are initialized in registration order — break the cycle.");

                // Initialize: ошибка одного сервиса не оставляет остальных без инициализации.
                for (int i = 0; i < order.Count; i++)
                {
                    object instance = order[i];
                    if (!_failed.Contains(instance))
                    {
                        try
                        {
                            if (instance is IInitializable initializable)
                                initializable.Initialize();
                            if (instance is IAsyncInitializable asyncInitializable)
                                await asyncInitializable.Initialize();
                        }
                        catch (Exception exception)
                        {
                            MarkFailed(instance, "Initialize", exception);
                        }
                    }

                    _initialized.Add(instance);
                    Progress = (i + 1f) / (order.Count * 2f);
                }

                // PostInitialize — когда все Initialize этого прохода завершены.
                for (int i = 0; i < order.Count; i++)
                {
                    object instance = order[i];
                    if (!_failed.Contains(instance) && State != ScopeState.Disposed)
                    {
                        try
                        {
                            if (instance is IPostInitializable postInitializable)
                                postInitializable.PostInitialize();
                            if (instance is IAsyncPostInitializable asyncPostInitializable)
                                await asyncPostInitializable.PostInitialize();
                        }
                        catch (Exception exception)
                        {
                            MarkFailed(instance, "PostInitialize", exception);
                        }
                    }

                    Progress = (order.Count + i + 1f) / (order.Count * 2f);
                }
            }
            finally
            {
                Progress = 1f;
                _currentRun = null;

                if (State != ScopeState.Disposed)
                {
                    if (_pending.Count > 0)
                        State = ScopeState.Registering;
                    else
                        State = _failed.Count > 0 ? ScopeState.Failed : ScopeState.Ready;
                }

                run.TrySetResult();
            }
        }

        /// <summary>Сервисы этого же scope, которые instance получает через [Inject].</summary>
        private IEnumerable<object> LocalDependenciesOf(object instance)
        {
            foreach (Type type in DependencyTypesOf(instance.GetType()))
            {
                if (_services.TryGetValue(type, out object dependency))
                    yield return dependency;
            }
        }

        internal static IEnumerable<Type> DependencyTypesOf(Type type)
        {
            InjectionProfile profile = InjectionProfile.Get(type);

            foreach (InjectionMember member in profile.Members)
                yield return member.ValueType;

            foreach (InjectionMethod method in profile.Methods)
            foreach (InjectionParameter parameter in method.Parameters)
                yield return parameter.Type;
        }

        public string DescribeFailed() => string.Join(", ", _failed.Select(instance => instance.GetType().Name));

        // ------------------------------ INJECTION ------------------------------

        /// <summary>
        /// Заполняет [Inject]-точки target из этого scope (и родителей).
        /// Повторный вызов для того же объекта игнорируется; force — выполнить заново (объект из пула).
        /// При FailFast отсутствие обязательной зависимости — InjectionException, иначе — лог.
        /// </summary>
        public void Inject(object target, bool force = false)
        {
            if (target == null)
                return;

            if (_injected.TryGetValue(target, out _))
            {
                if (!force)
                    return;
            }
            else
            {
                _injected.Add(target, INJECTED_MARKER);
            }

            List<string> problems = null;
            Injector.Inject(target, TryResolve, message => (problems ??= new List<string>()).Add(message));

            if (problems == null)
                return;

            if (FailFast)
                throw new InjectionException(target.GetType(), problems);

            foreach (string problem in problems)
                Error($"[{Name}] {problem}");
        }

        // ------------------------------ DISPOSE ------------------------------

        /// <summary>Освобождает все сервисы в порядке, обратном инициализации, и закрывает scope.</summary>
        public async UniTask DisposeAsync()
        {
            if (State == ScopeState.Disposed)
                return;

            List<object> all = _services.Values.Distinct(ReferenceComparer.Instance).ToList();
            State = ScopeState.Disposed;
            _services.Clear();
            _configs.Clear();

            await DisposeInstancesAsync(all);

            _pending.Clear();
            _initialized.Clear();
            _failed.Clear();
        }

        private async UniTask DisposeInstancesAsync(List<object> instances)
        {
            // Сначала те, кто проинициализирован позже (они зависят от более ранних);
            // не дошедшие до инициализации — первыми.
            List<object> ordered = instances
                .OrderByDescending(instance =>
                {
                    int index = IndexOf(_initialized, instance);
                    return index < 0 ? int.MaxValue : index;
                })
                .ToList();

            foreach (object instance in ordered)
            {
                _pending.Remove(instance);
                _initialized.Remove(instance);
                _failed.Remove(instance);

                try
                {
                    if (instance is IAsyncDisposable asyncDisposable)
                        await asyncDisposable.DisposeAsync();
                    else if (instance is IDisposable disposable)
                        disposable.Dispose();
                }
                catch (Exception exception)
                {
                    Error($"[{Name}] Error disposing '{instance.GetType().Name}': {exception}");
                }
            }
        }

        // ------------------------------ HELPERS ------------------------------

        private bool IsKnown(object instance) =>
            IndexOf(_pending, instance) >= 0 || IndexOf(_initialized, instance) >= 0;

        private static int IndexOf(List<object> list, object instance)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], instance))
                    return i;
            }

            return -1;
        }

        private void MarkFailed(object instance, string stage, Exception exception)
        {
            _failed.Add(instance);
            Error($"[{Name}] '{instance.GetType().Name}'.{stage} failed — the service is left uninitialized.\n{exception}");
        }

        private void ThrowIfDisposed()
        {
            if (State == ScopeState.Disposed)
                throw new ObjectDisposedException(Name);
        }

        private static void Error(string message) => LogError?.Invoke(message);

        public override string ToString() => $"{Name} ({State})";
    }
}
