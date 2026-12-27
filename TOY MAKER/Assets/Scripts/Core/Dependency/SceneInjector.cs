using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.DI.Dependency
{
    /// <summary>
    /// Запускает инициализацию scope и заполняет [Inject]-зависимости у всех объектов каждой
    /// загруженной сцены. Благодаря этому атрибут работает на любом MonoBehaviour без наследования
    /// от специального базового класса и без ручных вызовов.
    ///
    /// Порядок кадра при загрузке сцены:
    /// Awake всех объектов (регистраторы кладут сервисы в scope)
    /// → инициализация scope: инъекция в сервисы, Initialize / PostInitialize в порядке зависимостей
    ///   (синхронная часть выполняется сразу, асинхронная продолжается в следующих кадрах)
    /// → инъекция в объекты сцены → [Inject]-методы → Start.
    /// Поэтому логику, которой нужны зависимости, размещайте в [Inject]-методе или в Start,
    /// но не в Awake. Объектам, созданным в рантайме, зависимости выдаёт
    /// Container.Instantiate / Container.InjectGameObject.
    /// </summary>
    internal static class SceneInjector
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>
        /// Страховка для самой первой сцены: выполняется после её загрузки, но до Start.
        /// Повторной работы не будет — scope помнит уже обработанные сервисы и объекты.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InjectStartupScene()
        {
            Process(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Process(scene);
        }

        private static void Process(Scene scene)
        {
            if (!scene.isLoaded)
                return;

            Container.InitializeAsync(scene).Forget(exception => Debug.LogException(exception));

            // Ошибка одного объекта не должна оставить без зависимостей остальную сцену.
            foreach (GameObject root in scene.GetRootGameObjects())
                Container.InjectGameObject(root, true, (exception, context) => Debug.LogException(exception, context));
        }
    }
}
