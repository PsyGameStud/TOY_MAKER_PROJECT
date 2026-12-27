using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace Core.Tests
{
    /// <summary>
    /// Ядро не ждёт кадров: всё, что тестируется здесь, завершается синхронно.
    /// Wait проверяет это и отдаёт результат — тестам не нужен PlayerLoop.
    /// </summary>
    internal static class Sync
    {
        public static void Wait(UniTask task)
        {
            Assert.That(task.Status, Is.Not.EqualTo(UniTaskStatus.Pending), "Task was expected to finish synchronously.");
            task.GetAwaiter().GetResult();
        }

        public static T Wait<T>(UniTask<T> task)
        {
            Assert.That(task.Status, Is.Not.EqualTo(UniTaskStatus.Pending), "Task was expected to finish synchronously.");
            return task.GetAwaiter().GetResult();
        }
    }
}
