using Core.DI.Dependency;
using Core.Services.Windows;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;

namespace Core.Services.SceneLoader
{
    /// <summary>
    /// Экран загрузки на основе окна: показывает и прячет TWindow через WindowService.
    /// Регистрация: RegisterNonMonoService&lt;ILoadingScreen&gt;(new WindowLoadingScreen&lt;LoadingWindow&gt;()).
    /// </summary>
    public class WindowLoadingScreen<TWindow> : ILoadingScreen where TWindow : Window
    {
        [Inject] private WindowService _windowService;

        public UniTask Show() => _windowService.Show<TWindow>();

        public UniTask Hide() => _windowService.Hide<TWindow>();
    }
}
