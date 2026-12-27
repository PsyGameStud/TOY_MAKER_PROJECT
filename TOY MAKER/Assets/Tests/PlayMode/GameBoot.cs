using System.Collections;
using Core.DI;
using Core.Services.Saves;
using Core.Services.SceneLoader;
using Core.Services.Windows;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Tests
{
    /// <summary>
    /// Запуск игры так же, как в билде: Boot-сцена → глобальные сервисы → MainMenu.
    /// Глобальные сервисы живут до конца Play Mode, поэтому игра поднимается один раз на прогон.
    /// </summary>
    internal static class GameBoot
    {
        public const string BOOT_SCENE = "Boot";
        public const string MAIN_MENU_SCENE = "MainMenu";
        private const float TIMEOUT = 30f;

        public static bool IsBooted { get; private set; }

        public static IEnumerator EnsureBooted()
        {
            if (IsBooted && Container.TryResolve(out WindowService _))
                yield break;

            // Сохранение игрока тестам трогать нельзя.
            SaveService.FolderName = "TestSaves";
            if (SceneManager.GetActiveScene().name != MAIN_MENU_SCENE)
                SceneManager.LoadScene(BOOT_SCENE);

            yield return WaitFor(() => SceneManager.GetActiveScene().name == MAIN_MENU_SCENE, "MainMenu to become active");
            yield return Await(Container.WaitUntilReady(), out var ready);

            Assert.That(ready.Value, Is.True, "Services failed: " + Container.DescribeFailedServices());
            // Меню уже активно, но загрузочное окно ещё закрывается — для загрузчика это та же загрузка.
            yield return WaitFor(() => !Container.Resolve<SceneLoadService>().IsLoading, "the boot loading to finish");
            IsBooted = true;
        }

        public static IEnumerator WaitFor(System.Func<bool> condition, string what, float timeout = TIMEOUT)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > timeout)
                    Assert.Fail($"Timed out after {timeout}s waiting for {what}.");

                yield return null;
            }
        }

        public sealed class Result<T>
        {
            public T Value;
        }

        /// <summary>Дождаться UniTask внутри [UnityTest] и забрать результат.</summary>
        public static IEnumerator Await<T>(UniTask<T> task, out Result<T> result)
        {
            var box = new Result<T>();
            result = box;
            return AwaitInto(task, box);
        }

        public static IEnumerator Await(UniTask task)
        {
            float start = Time.realtimeSinceStartup;
            while (task.Status == UniTaskStatus.Pending)
            {
                if (Time.realtimeSinceStartup - start > TIMEOUT)
                    Assert.Fail($"Task did not finish in {TIMEOUT}s.");

                yield return null;
            }

            task.GetAwaiter().GetResult();
        }

        private static IEnumerator AwaitInto<T>(UniTask<T> task, Result<T> box)
        {
            float start = Time.realtimeSinceStartup;
            while (task.Status == UniTaskStatus.Pending)
            {
                if (Time.realtimeSinceStartup - start > TIMEOUT)
                    Assert.Fail($"Task did not finish in {TIMEOUT}s.");

                yield return null;
            }

            box.Value = task.GetAwaiter().GetResult();
        }
    }
}
