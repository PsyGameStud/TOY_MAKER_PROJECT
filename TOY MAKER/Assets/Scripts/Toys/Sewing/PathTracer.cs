using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toys.Sewing
{
    /// <summary>
    /// Ведение инструмента вдоль линии: игла по отверстиям, нож по контуру. Точки — на экране, поэтому линия
    /// может двигаться и поворачиваться. Вперёд инструмент идёт, пока курсор рядом с линией; убежать вперёд
    /// рывком нельзя. Провалить нельзя: ушёл в сторону — инструмент просто ждёт.
    /// </summary>
    public sealed class PathTracer
    {
        private const int LOOK_AHEAD = 3;

        private readonly float _maxSpeed;
        private readonly List<float> _deviations = new();
        private readonly List<float> _times = new();
        private float _elapsed;
        private float _lastDeviation;

        /// <param name="count">Число точек. Линия замкнута: после последней точки — возврат к первой.</param>
        /// <param name="maxSpeed">Предел скорости, точек в секунду.</param>
        public PathTracer(int count, float maxSpeed)
        {
            Count = count;
            _maxSpeed = maxSpeed;
        }

        public int Count { get; }

        /// <summary>Пройдено точек, дробное: 2.5 — посередине между третьей и четвёртой.</summary>
        public float Progress { get; private set; }

        public bool IsDone => Progress >= Count;

        /// <summary>Отклонение от линии у каждой пройденной точки: 0 — по линии, ±1 — на границе допуска; знак — сторона.</summary>
        public IReadOnlyList<float> Deviations => _deviations;

        /// <summary>Ровность 0..1: насколько близко к линии и насколько плавно вели.</summary>
        public float Evenness => ComputeEvenness();

        /// <returns>Сколько новых точек пройдено за этот шаг.</returns>
        public int Step(Vector2 pointer, Func<int, Vector2> point, float tolerance, float deltaTime)
        {
            if (IsDone)
                return 0;

            _elapsed += deltaTime;

            float target = Progress;
            int first = Mathf.FloorToInt(Progress);
            for (int i = first; i < first + LOOK_AHEAD; i++)
            {
                Vector2 a = point(i % Count), b = point((i + 1) % Count), line = b - a;
                float along = Vector2.Dot(pointer - a, line) / Mathf.Max(line.sqrMagnitude, 1e-6f);
                // На следующий отрезок переходим, только когда курсор действительно над ним: рядом с углом он близко к обоим.
                if (i > first && along <= 0f)
                    continue;

                float t = Mathf.Clamp01(along);
                if ((pointer - (a + line * t)).magnitude > tolerance || i + t <= target)
                    continue;

                target = i + t;
                // Только вбок: вдоль линии курсор вправе опережать иглу.
                Vector2 offset = pointer - a;
                _lastDeviation = (line.x * offset.y - line.y * offset.x) / (Mathf.Max(line.magnitude, 1e-3f) * tolerance);
            }

            int before = Mathf.FloorToInt(Progress);
            // Линия замкнута: проскочил за начало — тоже дошёл. Точную последнюю точку мышью не поймать.
            if (target > Count - 0.15f)
                target = Count;
            Progress = Mathf.Min(target, Progress + _maxSpeed * deltaTime);

            int passed = Mathf.FloorToInt(Progress) - before;
            for (int i = 0; i < passed; i++)
            {
                _deviations.Add(_lastDeviation);
                _times.Add(_elapsed / passed);
            }

            if (passed > 0)
                _elapsed = 0f;

            return passed;
        }

        /// <summary>Кнопку отпустили: пауза не должна считаться рывком.</summary>
        public void Pause() => _elapsed = 0f;

        private float ComputeEvenness()
        {
            if (_deviations.Count == 0)
                return 1f;

            float deviation = 0f, mean = 0f, variance = 0f;
            for (int i = 0; i < _deviations.Count; i++)
            {
                deviation += Mathf.Abs(_deviations[i]);
                mean += _times[i];
            }

            deviation /= _deviations.Count;
            mean /= _times.Count;
            foreach (float time in _times)
                variance += (time - mean) * (time - mean);

            float jerkiness = mean > 1e-5f ? Mathf.Sqrt(variance / _times.Count) / mean : 0f;
            return Mathf.Clamp01(1.08f - deviation * 1.1f - Mathf.Min(jerkiness, 1.5f) * 0.16f);
        }
    }
}
