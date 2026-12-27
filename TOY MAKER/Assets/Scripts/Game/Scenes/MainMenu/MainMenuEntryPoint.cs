using Core.DI.Dependency;
using Core.Services.Scenes;
using Core.Services.Windows;
using Cysharp.Threading.Tasks;
using Game.UI.Windows.MainMenu;

namespace Game.Scenes.MainMenu
{
    /// <summary>
    /// Точка входа сцены главного меню. Сервисы, нужные сцене для старта,
    /// объявляются здесь через [Inject] и используются в Enter.
    /// </summary>
    public class MainMenuEntryPoint : SceneEntryPoint
    {
        [Inject] private WindowService _windowService;

        protected override async UniTask Enter()
        {
            await _windowService.Show<MainMenuWindow>();
        }
    }
}
