using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Workshop
{
    /// <summary>Мышь над столом в этом кадре.</summary>
    public struct PointerState
    {
        public Vector2 Position;
        public Vector2 Delta;
        /// <summary>Левая кнопка: держат, только что нажали, только что отпустили.</summary>
        public bool Pressed, Down, Up;
        public float Scroll;
        /// <summary>Держат правую кнопку — вращают изделие.</summary>
        public bool Orbit;
        public bool OverUi;
    }

    public interface IBenchPointer
    {
        PointerState Read();
    }

    /// <summary>Настоящая мышь. Нажатие, начатое на интерфейсе, до стола не доходит.</summary>
    public sealed class MousePointer : IBenchPointer
    {
        private bool _held;

        public PointerState Read()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return default;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool down = mouse.leftButton.wasPressedThisFrame && !overUi;
            bool wasHeld = _held;
            _held = mouse.leftButton.isPressed && (down || _held);

            return new PointerState
            {
                Position = mouse.position.ReadValue(),
                Delta = mouse.delta.ReadValue(),
                Down = down,
                Pressed = _held,
                Up = wasHeld && !_held,
                Scroll = overUi ? 0f : Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f),
                Orbit = mouse.rightButton.isPressed && !overUi,
                OverUi = overUi,
            };
        }
    }
}
