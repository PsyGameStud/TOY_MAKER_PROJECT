using System.Collections;
using System.Collections.Generic;
using Core.DI.Dependency;
using UnityEngine;

namespace Core.Services.Coroutines
{
    /// <summary>
    /// Запуск корутин из кода, у которого нет своего MonoBehaviour.
    /// Для нового кода предпочтительнее async (UniTask): его проще отменять и ждать.
    /// Завершившиеся корутины сразу забываются, StopAll останавливает только запущенные здесь.
    /// </summary>
    public class CoroutineRunner : MonoBehaviour, IDependency
    {
        private readonly Dictionary<IEnumerator, Coroutine> _running = new();

        public int RunningCount => _running.Count;

        public Coroutine Run(IEnumerator routine)
        {
            if (routine == null)
                return null;

            Coroutine coroutine = StartCoroutine(Track(routine));

            // Корутина могла закончиться синхронно, в первом же шаге.
            if (_running.ContainsKey(routine))
                _running[routine] = coroutine;

            return coroutine;
        }

        /// <summary>Остановить корутину по routine, переданному в Run.</summary>
        public void Stop(IEnumerator routine)
        {
            if (routine == null || !_running.Remove(routine, out Coroutine coroutine))
                return;

            if (coroutine != null)
                StopCoroutine(coroutine);
        }

        /// <summary>Остановить корутину по значению, которое вернул Run.</summary>
        public void Stop(Coroutine coroutine)
        {
            if (coroutine == null)
                return;

            foreach (KeyValuePair<IEnumerator, Coroutine> pair in _running)
            {
                if (pair.Value != coroutine)
                    continue;

                _running.Remove(pair.Key);
                StopCoroutine(coroutine);
                return;
            }
        }

        public void StopAll()
        {
            foreach (Coroutine coroutine in _running.Values)
            {
                if (coroutine != null)
                    StopCoroutine(coroutine);
            }

            _running.Clear();
        }

        private IEnumerator Track(IEnumerator routine)
        {
            _running[routine] = null;

            try
            {
                while (routine.MoveNext())
                    yield return routine.Current;
            }
            finally
            {
                _running.Remove(routine);
            }
        }
    }
}
