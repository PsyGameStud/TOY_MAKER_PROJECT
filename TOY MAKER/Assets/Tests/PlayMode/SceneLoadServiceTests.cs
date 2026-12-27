using System.Collections;
using System.Text.RegularExpressions;
using Core.DI;
using Core.Services.SceneLoader;
using Core.Services.Windows;
using Game.UI.Windows.Loading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Core.Tests
{
    public class SceneLoadServiceTests
    {
        private SceneLoadService _loader;
        private WindowService _windows;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return GameBoot.EnsureBooted();
            _loader = Container.Resolve<SceneLoadService>();
            _windows = Container.Resolve<WindowService>();
        }

        [UnityTest]
        public IEnumerator UnknownScene_ReturnsFalse_AndLeavesNoState()
        {
            LogAssert.Expect(LogType.Error, new Regex("is not in Build Settings"));

            yield return GameBoot.Await(_loader.LoadScene("NoSuchScene_42"), out var result);

            Assert.That(result.Value, Is.False);
            Assert.That(_loader.IsLoading, Is.False);
            Assert.That(_windows.IsBackBlocked, Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameBoot.MAIN_MENU_SCENE));
        }

        [UnityTest]
        public IEnumerator BuildIndexOutOfRange_ReturnsFalse()
        {
            LogAssert.Expect(LogType.Error, new Regex("out of Build Settings"));

            yield return GameBoot.Await(_loader.LoadScene(999), out var result);

            Assert.That(result.Value, Is.False);
            Assert.That(_loader.IsLoading, Is.False);
        }

        [UnityTest]
        public IEnumerator ConcurrentLoads_RunOneAfterAnother_AndBothSucceed()
        {
            var first = _loader.LoadScene(SceneName.MainMenu, showLoadingWindow: false);
            var second = _loader.LoadScene(SceneName.MainMenu, showLoadingWindow: false);
            Assert.That(_loader.IsLoading, Is.True);

            yield return GameBoot.Await(first, out var firstResult);
            yield return GameBoot.Await(second, out var secondResult);

            Assert.That(firstResult.Value, Is.True);
            Assert.That(secondResult.Value, Is.True);
            Assert.That(_loader.IsLoading, Is.False);
            Assert.That(_windows.IsBackBlocked, Is.False);

            yield return GameBoot.Await(Container.WaitUntilReady(), out var ready);
            Assert.That(ready.Value, Is.True, Container.DescribeFailedServices());
        }

        [UnityTest]
        public IEnumerator Reload_WithLoadingWindow_EndsWithLoadingWindowClosed()
        {
            yield return GameBoot.Await(_loader.LoadScene(SceneName.MainMenu), out var result);

            Assert.That(result.Value, Is.True);
            Assert.That(_windows.IsOpened<LoadingWindow>(), Is.False);
        }
    }
}
