using System;
using System.Threading;
using Core.DI.Dependency;
using Core.Services.Scenes;
using Core.Services.Windows;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Services.SceneLoader
{
    /// <summary>
    /// Смена сцены (одна активная сцена). Запросы выполняются по очереди: загрузка, начатая во время
    /// другой, дождётся её конца. Сцены удобнее всего указывать сгенерированным enum SceneName
    /// (меню «Core Engine → Generate Scene Names», обновляется само при изменении Build Settings).
    /// </summary>
    public class SceneLoadService : IDependency
    {
        [Inject] private WindowService _windowService;
        [Inject(Optional = true)] private ILoadingScreen _loadingScreen;

        private readonly SemaphoreSlim _queue = new(1, 1);
        private int _requests;

        /// <summary>Идёт загрузка или в очереди есть запросы.</summary>
        public bool IsLoading => _requests > 0;

        /// <returns>true — сцена загружена; false — сцены нет в Build Settings или загрузка упала (причина в логе).</returns>
        public UniTask<bool> LoadScene(int buildIndex, bool showLoadingWindow = true)
        {
            if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError($"[SceneLoadService] Build index {buildIndex} is out of Build Settings (0..{SceneManager.sceneCountInBuildSettings - 1}).");
                return UniTask.FromResult(false);
            }

            string path = SceneUtility.GetScenePathByBuildIndex(buildIndex);
            return LoadScene(System.IO.Path.GetFileNameWithoutExtension(path), showLoadingWindow);
        }

        /// <returns>true — сцена загружена; false — сцены нет в Build Settings или загрузка упала (причина в логе).</returns>
        public async UniTask<bool> LoadScene(string sceneName, bool showLoadingWindow = true)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoadService] Scene '{sceneName}' is not in Build Settings.");
                return false;
            }

            _requests++;
            try
            {
                await _queue.WaitAsync();
            }
            catch
            {
                _requests--;
                throw;
            }

            try
            {
                return await LoadQueued(sceneName, showLoadingWindow);
            }
            finally
            {
                _requests--;
                _queue.Release();
            }
        }

        private async UniTask<bool> LoadQueued(string sceneName, bool showLoadingWindow)
        {
            bool loadingShown = false;
            IDisposable backBlock = _windowService.BlockBack();

            try
            {
                if (showLoadingWindow && _loadingScreen != null)
                {
                    loadingShown = true;
                    await _loadingScreen.Show();
                }

                // Точка входа текущей сцены готовится к выгрузке.
                if (SceneEntryPoint.Current != null)
                    await SceneEntryPoint.Current.Exit();

                await SceneManager.LoadSceneAsync(sceneName);

                if (loadingShown)
                {
                    loadingShown = false;
                    await _loadingScreen.Hide();
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SceneLoadService] Failed to load scene '{sceneName}': {exception}");
                return false;
            }
            finally
            {
                backBlock.Dispose();

                // Сюда попадаем с открытым экраном загрузки только после ошибки — не оставляем его висеть.
                if (loadingShown)
                    _loadingScreen.Hide().Forget();
            }
        }
    }
}
