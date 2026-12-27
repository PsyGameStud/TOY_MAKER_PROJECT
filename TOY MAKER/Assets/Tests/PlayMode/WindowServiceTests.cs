using System.Collections;
using Core.DI;
using Core.Services.Windows;
using Game.UI.Windows.Loading;
using Game.UI.Windows.MainMenu;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Core.Tests
{
    /// <summary>Показ и скрытие окон проекта через WindowService (стек «назад» — в WindowStackManagerTests).</summary>
    public class WindowServiceTests
    {
        private WindowService _windows;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return GameBoot.EnsureBooted();
            _windows = Container.Resolve<WindowService>();

            // Каждый тест начинает с открытого главного меню.
            yield return GameBoot.Await(_windows.Show<MainMenuWindow>());
        }

        [UnityTest]
        public IEnumerator Show_OpensWindow()
        {
            Assert.That(_windows.IsOpened<MainMenuWindow>(), Is.True);
            Assert.That(_windows.TryGetWindow(out MainMenuWindow window), Is.True);
            Assert.That(window.IsTransitioning, Is.False, "Show awaits the animation.");
            yield break;
        }

        [UnityTest]
        public IEnumerator Hide_ClosesWindow_AfterAnimation()
        {
            _windows.TryGetWindow(out MainMenuWindow window);

            yield return GameBoot.Await(_windows.Hide<MainMenuWindow>());

            Assert.That(_windows.IsOpened<MainMenuWindow>(), Is.False);
            Assert.That(window.gameObject.activeSelf, Is.False);
            Assert.That(window.IsTransitioning, Is.False);
        }

        [UnityTest]
        public IEnumerator Show_AfterHide_ReusesSameInstance()
        {
            _windows.TryGetWindow(out MainMenuWindow first);

            yield return GameBoot.Await(_windows.Hide<MainMenuWindow>());
            yield return GameBoot.Await(_windows.Show<MainMenuWindow>());

            Assert.That(_windows.TryGetWindow(out MainMenuWindow second), Is.True);
            Assert.That(second, Is.SameAs(first));
            Assert.That(second.IsOpened, Is.True);
        }

        [UnityTest]
        public IEnumerator HideAll_SkipsWindowsMarkedIgnoreHideAll()
        {
            yield return GameBoot.Await(_windows.Show<LoadingWindow>());

            yield return GameBoot.Await(_windows.HideAll());

            Assert.That(_windows.IsOpened<MainMenuWindow>(), Is.False);
            Assert.That(_windows.IsOpened<LoadingWindow>(), Is.True);

            yield return GameBoot.Await(_windows.Hide<LoadingWindow>());
            Assert.That(_windows.IsOpened<LoadingWindow>(), Is.False);
        }

        [UnityTest]
        public IEnumerator BlockBack_StacksAndReleases()
        {
            var first = _windows.BlockBack();
            var second = _windows.BlockBack();
            Assert.That(_windows.IsBackBlocked, Is.True);

            first.Dispose();
            Assert.That(_windows.IsBackBlocked, Is.True);

            second.Dispose();
            second.Dispose();
            Assert.That(_windows.IsBackBlocked, Is.False);
            yield break;
        }
    }
}
