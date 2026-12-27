using System;
using Game.Workshop;
using UnityEngine;

namespace Core.Tests
{
    /// <summary>Мышь, которой водит робот: идёт туда, куда подсказывает текущий этап.</summary>
    internal sealed class RobotPointer : IBenchPointer
    {
        private readonly WorkshopFlow _flow;
        private readonly float _pixelsPerRead;
        private PointerState _state;

        /// <summary>Дрожание руки в пикселях.</summary>
        public float Shake { get; set; }

        /// <summary>Свой сценарий вместо подсказки этапа.</summary>
        public Func<PointerState, PointerState?> Override { get; set; }

        public RobotPointer(WorkshopFlow flow, float pixelsPerRead)
        {
            _flow = flow;
            _pixelsPerRead = pixelsPerRead;
        }

        public PointerState Read()
        {
            PointerState target = _state;
            target.Scroll = 0f;
            if (Override?.Invoke(_state) is { } own)
                target = own;
            else if (_flow.Stage != null && _flow.Stage.Guide(_state, out PointerState guide))
                target = guide;
            else
                target.Pressed = false;

            Vector2 position = Vector2.MoveTowards(_state.Position, target.Position, _pixelsPerRead);
            if (Shake > 0f)
                position += new Vector2(Mathf.PerlinNoise(Time.time * 9f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 9f) - 0.5f) * Shake;

            _state = new PointerState
            {
                Position = position,
                Delta = position - _state.Position,
                Pressed = target.Pressed,
                Down = target.Pressed && !_state.Pressed,
                Up = !target.Pressed && _state.Pressed,
                Orbit = target.Orbit,
            };
            return _state;
        }
    }
}
