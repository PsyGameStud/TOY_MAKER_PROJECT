using System;
using System.Reflection;
using Core.DI;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Core.Services.Scenes
{
    /// <summary>
    /// Точка входа сцены: дожидается готовности контейнера и запускает сценовую логику.
    /// Свой код выполняет раньше любых обычных скриптов сцены (см. EXECUTION_ORDER),
    /// но позже регистраторов — поэтому к моменту Enter сервисы уже зарегистрированы,
    /// проинициализированы и разложены по [Inject]-полям.
    ///
    /// Не объявляйте Start в наследниках, при переопределении Awake/OnDestroy вызывайте base.
    /// Exit вызывается SceneLoadService перед сменой сцены.
    /// </summary>
    [DefaultExecutionOrder(EXECUTION_ORDER)]
    public abstract class SceneEntryPoint : MonoBehaviour
    {
        /// <summary>
        /// Позже ConfigRegistrator (-5000) и ComponentRegistrator (-4000),
        /// но раньше обычных скриптов сцены (0).
        /// </summary>
        public const int EXECUTION_ORDER = -3000;

        public static SceneEntryPoint Current { get; private set; }

        /// <summary>Enter уже отработал.</summary>
        public bool IsEntered { get; private set; }

        protected virtual void Awake()
        {
            if (Current != null && Current != this)
                Debug.LogWarning($"[SceneEntryPoint] '{Current.GetType().Name}' replaced by '{GetType().Name}' — keep one entry point per scene.");

            Current = this;

            WarnIfStartIsHidden();
        }

        protected virtual void OnDestroy()
        {
            if (Current == this)
                Current = null;
        }

        private async void Start()
        {
            bool ready = await Container.WaitUntilReady();

            // Сцену могли выгрузить, пока шла инициализация сервисов.
            if (this == null)
                return;

            // Сценарий на полуинициализированных сервисах сломается в непредсказуемом месте —
            // лучше не стартовать и сразу назвать причину.
            if (!ready)
            {
                Debug.LogError($"[SceneEntryPoint] '{GetType().Name}'.Enter() skipped: services failed to initialize — {Container.DescribeFailedServices()}. See errors above.");
                return;
            }

            try
            {
                await Enter();
                IsEntered = true;
            }
            catch (OperationCanceledException)
            {
                // Сцену выгрузили посреди Enter — это не ошибка.
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SceneEntryPoint] '{GetType().Name}'.Enter() failed: {exception}");
            }
        }

        /// <summary>Сценарий сцены: открыть окно, собрать уровень, запустить геймплей.</summary>
        protected abstract UniTask Enter();

        /// <summary>Подготовка к выгрузке сцены — сохранить прогресс, остановить процессы.</summary>
        public virtual UniTask Exit() => UniTask.CompletedTask;

        /// <summary>
        /// Собственный Start в наследнике перекрывает базовый, и Enter не будет вызван никогда.
        /// Ошибку легко не заметить, поэтому проверяем явно.
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void WarnIfStartIsHidden()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (Type type = GetType(); type != null && type != typeof(SceneEntryPoint); type = type.BaseType)
            {
                if (type.GetMethod("Start", flags) == null)
                    continue;

                Debug.LogError($"[SceneEntryPoint] '{type.Name}' declares its own Start — it hides the base one and Enter() will never be called. Move that logic into Enter().");
                return;
            }
        }
    }
}
