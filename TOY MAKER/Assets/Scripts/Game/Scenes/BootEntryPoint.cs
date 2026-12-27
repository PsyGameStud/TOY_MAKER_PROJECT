using Core.DI.Dependency;
using Core.Services.SceneLoader;
using Core.Services.Scenes;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Scenes
{
    /// <summary>
    /// Точка входа Boot-сцены: дожидается готовности глобальных сервисов
    /// и загружает сцену из поля First Scene (по умолчанию — главное меню).
    /// Так же работает и холодный старт из редактора: Play с любой сцены → Boot → First Scene.
    /// </summary>
    public class BootEntryPoint : SceneEntryPoint
    {
        [SerializeField] private SceneName _firstScene = SceneName.MainMenu;

        [Inject] private SceneLoadService _sceneLoadService;

        protected override async UniTask Enter()
        {
            await _sceneLoadService.LoadScene(_firstScene);
        }
    }
}
