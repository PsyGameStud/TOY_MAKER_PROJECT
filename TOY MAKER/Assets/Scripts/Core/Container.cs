using System;
using System.Collections.Generic;
using System.Linq;
using Core.DI.Dependency;
using Core.DI.Scopes;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Core.DI
{
    /// <summary>
    /// Точка доступа к scope зависимостей.
    ///
    /// Scope два уровня: <see cref="Global"/> живёт всю игру, у каждой загруженной сцены
    /// может быть свой дочерний scope (создаёт его регистратор со ScopeType.Scene).
    /// Сценовый ищет зависимости у себя, затем в глобальном, и освобождается при выгрузке сцены.
    ///
    /// Основной способ получить зависимость — [Inject]. Resolve / GetConfig оставлены для мест,
    /// куда инъекция не дотягивается, и ищут в scope активной сцены, затем в глобальном.
    /// </summary>
    public static class Container
    {
        private static readonly Dictionary<SceneHandle, DependencyScope> SCENE_SCOPES = new();

        public static DependencyScope Global { get; private set; } = new("Global");

        /// <summary>Scope активной сцены, если он есть, иначе глобальный.</summary>
        public static DependencyScope Current => FindSceneScope(SceneManager.GetActiveScene()) ?? Global;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            // Чистый старт и при отключённом Domain Reload (Enter Play Mode Options).
            Global = new DependencyScope("Global");
            SCENE_SCOPES.Clear();

            InjectionProfile.ClearCache();
            InjectionProfile.Diagnostics = message => Debug.LogError($"[Container] {message}");
            DependencyScope.ResetInjectionTracking();
            DependencyScope.LogError = message => Debug.LogError($"[Container] {message}");
            DependencyScope.FailFast = Application.isEditor || Debug.isDebugBuild;

            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            Application.quitting -= Shutdown;
            Application.quitting += Shutdown;
        }

        // ------------------------------ SCOPES ------------------------------

        /// <summary>Scope сцены; create — создать, если его ещё нет.</summary>
        public static DependencyScope GetSceneScope(Scene scene, bool create)
        {
            DependencyScope scope = FindSceneScope(scene);
            if (scope != null || !create)
                return scope;

            scope = new DependencyScope($"Scene '{scene.name}'", Global);
            SCENE_SCOPES.Add(scene.handle, scope);
            return scope;
        }

        private static DependencyScope FindSceneScope(Scene scene)
        {
            return scene.IsValid() && SCENE_SCOPES.TryGetValue(scene.handle, out DependencyScope scope) ? scope : null;
        }

        /// <summary>Scope, из которого получает зависимости объект этой сцены.</summary>
        public static DependencyScope ScopeFor(Scene scene) => FindSceneScope(scene) ?? Global;

        /// <summary>
        /// Инициализировать всё зарегистрированное: сначала глобальный scope, потом scope сцены
        /// (сценовые сервисы могут зависеть от глобальных, но не наоборот).
        /// </summary>
        public static async UniTask InitializeAsync(Scene scene)
        {
            await Global.InitializePendingAsync();

            DependencyScope sceneScope = FindSceneScope(scene);
            if (sceneScope != null)
                await sceneScope.InitializePendingAsync();
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (!SCENE_SCOPES.Remove(scene.handle, out DependencyScope scope))
                return;

            scope.DisposeAsync().Forget(exception => Debug.LogException(exception));
        }

        // ------------------------------ RESOLVE ------------------------------

        public static T Resolve<T>()
        {
            if (Current.TryResolve(typeof(T), out object value))
                return (T)value;

            Debug.LogError($"[Container] '{typeof(T).Name}' is not registered.");
            return default;
        }

        public static bool TryResolve<T>(out T dependency)
        {
            if (Current.TryResolve(typeof(T), out object value))
            {
                dependency = (T)value;
                return true;
            }

            dependency = default;
            return false;
        }

        /// <summary>То же, что Resolve: конфиги и сервисы ищутся по одним правилам.</summary>
        public static T GetConfig<T>() => Resolve<T>();

        public static bool TryGetConfig<T>(out T config) => TryResolve(out config);

        /// <summary>
        /// Ожидание, пока глобальный scope и scope активной сцены закончат инициализацию.
        /// </summary>
        /// <returns>true — все сервисы готовы; false — кто-то упал (подробности в логе и DescribeFailedServices).</returns>
        public static async UniTask<bool> WaitUntilReady()
        {
            while (Global.IsBusy || Current.IsBusy)
                await UniTask.Yield();

            return !Global.HasFailedServices && !Current.HasFailedServices;
        }

        /// <summary>Имена сервисов, упавших при инициализации, — для сообщений об ошибке.</summary>
        public static string DescribeFailedServices()
        {
            IEnumerable<string> parts = new[] { Global, Current }
                .Distinct()
                .Where(scope => scope.HasFailedServices)
                .Select(scope => $"{scope.Name}: {scope.DescribeFailed()}");

            return string.Join("; ", parts);
        }

        // ------------------------------ INJECTION ------------------------------

        /// <summary>
        /// Заполняет у target все [Inject]-точки. Компонент получает зависимости из scope своей сцены,
        /// обычный объект — из scope активной сцены. Повторный вызов игнорируется (force — выполнить заново).
        /// В редакторе и dev-билде отсутствие обязательной зависимости — InjectionException.
        /// </summary>
        public static void InjectInto(object target, bool force = false)
        {
            DependencyScope scope = target is Component component ? ScopeFor(component.gameObject.scene) : Current;
            scope.Inject(target, force);
        }

        /// <summary>
        /// Инъекция во все компоненты объекта (по умолчанию — вместе с дочерними, включая выключенные).
        /// Нужна для объектов, созданных в рантайме. Ошибки всех компонентов собираются и бросаются вместе.
        /// </summary>
        public static void InjectGameObject(GameObject target, bool includeChildren = true)
        {
            List<Exception> errors = null;
            InjectGameObject(target, includeChildren, (exception, _) => (errors ??= new List<Exception>()).Add(exception));

            if (errors == null)
                return;

            if (errors.Count == 1)
                throw errors[0];

            throw new AggregateException($"Injection into '{target.name}' failed for {errors.Count} components.", errors);
        }

        /// <summary>Как InjectGameObject, но ошибка каждого компонента отдаётся в onError, обход продолжается.</summary>
        internal static void InjectGameObject(GameObject target, bool includeChildren, Action<Exception, Object> onError)
        {
            if (target == null)
                return;

            DependencyScope scope = ScopeFor(target.scene);
            MonoBehaviour[] behaviours = includeChildren
                ? target.GetComponentsInChildren<MonoBehaviour>(true)
                : target.GetComponents<MonoBehaviour>();

            foreach (MonoBehaviour behaviour in behaviours)
            {
                // null встречается при потерянном скрипте на префабе.
                if (behaviour == null)
                    continue;

                try
                {
                    scope.Inject(behaviour);
                }
                catch (Exception exception)
                {
                    onError(exception, behaviour);
                }
            }
        }

        /// <summary>Instantiate + инъекция зависимостей в созданный объект.</summary>
        public static T Instantiate<T>(T prefab, Transform parent = null) where T : Component
        {
            T instance = Object.Instantiate(prefab, parent);
            InjectGameObject(instance.gameObject);
            return instance;
        }

        // ------------------------------ SHUTDOWN ------------------------------

        private static void Shutdown()
        {
            // Сначала сцены (они зависят от глобальных сервисов), потом глобальный scope.
            foreach (DependencyScope scope in SCENE_SCOPES.Values.ToList())
                scope.DisposeAsync().Forget(exception => Debug.LogException(exception));

            SCENE_SCOPES.Clear();
            Global.DisposeAsync().Forget(exception => Debug.LogException(exception));

            Debug.Log("[Container] Shutdown complete.");
        }
    }
}
