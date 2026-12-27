using System.Collections;
using Core.DI;
using Core.DI.Scopes;
using Core.Services.Audio;
using Core.Services.EventBus;
using Core.Services.Input;
using Core.Services.SceneLoader;
using Core.Services.Windows;
using Game.UI.Windows.MainMenu;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Core.Tests
{
    public class BootTests
    {
        [UnityTest]
        public IEnumerator Boot_LoadsMainMenu_WithAllServicesReady()
        {
            yield return GameBoot.EnsureBooted();

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameBoot.MAIN_MENU_SCENE));
            Assert.That(Container.Global.State, Is.EqualTo(ScopeState.Ready));
            Assert.That(Container.Global.HasFailedServices, Is.False, Container.DescribeFailedServices());
        }

        [UnityTest]
        public IEnumerator GlobalServices_AreResolvable()
        {
            yield return GameBoot.EnsureBooted();

            Assert.That(Container.TryResolve(out WindowService _), Is.True, nameof(WindowService));
            Assert.That(Container.TryResolve(out SceneLoadService _), Is.True, nameof(SceneLoadService));
            Assert.That(Container.TryResolve(out AudioService _), Is.True, nameof(AudioService));
            Assert.That(Container.TryResolve(out InputService _), Is.True, nameof(InputService));
            Assert.That(Container.TryResolve(out EventBusService _), Is.True, nameof(EventBusService));
            Assert.That(Container.TryResolve(out CursorService _), Is.True, nameof(CursorService));
        }

        [UnityTest]
        public IEnumerator MainMenu_ShowsMainMenuWindow()
        {
            yield return GameBoot.EnsureBooted();
            var windows = Container.Resolve<WindowService>();

            yield return GameBoot.WaitFor(() => windows.IsOpened<MainMenuWindow>(), "MainMenuWindow to open");
        }
    }
}
