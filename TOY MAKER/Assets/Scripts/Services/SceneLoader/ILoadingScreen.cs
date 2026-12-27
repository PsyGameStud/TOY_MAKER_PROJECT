using Core.DI.Dependency;
using Cysharp.Threading.Tasks;

namespace Core.Services.SceneLoader
{
    /// <summary>
    /// Экран загрузки, который SceneLoadService показывает на время смены сцены.
    /// Реализацию регистрирует проект (см. WindowLoadingScreen) — сервис не знает, как экран выглядит.
    /// Если реализация не зарегистрирована, сцены грузятся без экрана загрузки.
    /// </summary>
    public interface ILoadingScreen : IDependency
    {
        UniTask Show();
        UniTask Hide();
    }
}
