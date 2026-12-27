using UnityEngine;

namespace Toys.Sewing
{
    /// <summary>
    /// Натяжение нити. Тянешь — щель сходится; отпустил — нить держит почти всё набранное, можно перехватить и дотянуть.
    /// Дальше полного стягивания нить тянется туго: шов собирается складками, но не рвётся.
    /// </summary>
    public sealed class ThreadPull
    {
        private const float CLOSED = 0.97f;
        private const float RELAX = 0.04f;
        private const float STIFFNESS = 0.45f;
        private const float MAX = 1.3f;

        private float _held;

        /// <summary>0 — нить свободна, 1 — щель закрыта, больше — перетянуто.</summary>
        public float Tension { get; private set; }

        public float Closure => Mathf.Clamp01(Tension);

        /// <summary>0..1 — насколько перетянуто.</summary>
        public float Overtight => Mathf.InverseLerp(1f, MAX, Tension);

        public bool IsClosed => Tension >= CLOSED;

        /// <param name="distance">Как далеко утянули нить с момента захвата; 1 — полная длина натяжения.</param>
        public void Drag(float distance)
        {
            float raw = _held + Mathf.Max(0f, distance);
            Tension = raw <= 1f ? raw : Mathf.Min(MAX, 1f + (raw - 1f) * STIFFNESS);
        }

        /// <returns>true — шов закрыт и закреплён.</returns>
        public bool Release()
        {
            if (IsClosed)
            {
                Tension = Mathf.Max(1f, Tension);
                return true;
            }

            Tension = Mathf.Max(0f, Tension - RELAX);
            _held = Tension;
            return false;
        }
    }
}
