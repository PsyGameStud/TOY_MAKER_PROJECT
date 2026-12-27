using System;
using Core.DI.Dependency;
using UnityEngine;

namespace Core.Services.Input
{
    /// <summary>
    /// Курсор мыши: виден при игре с клавиатуры и мыши, скрыт на геймпаде.
    /// Геймплей может временно захватить курсор (Lock) — например, для обзора камерой;
    /// захваты складываются, курсор освобождается, когда сняты все.
    /// </summary>
    public sealed class CursorService : IDependency, IInitializable, IDisposable
    {
        [Inject] private InputService _input;

        private int _locks;

        public bool IsLocked => _locks > 0;

        public void Initialize()
        {
            _input.ControlSchemeChanged += Apply;
            Apply();
        }

        public void Dispose()
        {
            if (_input != null)
                _input.ControlSchemeChanged -= Apply;
        }

        /// <summary>Спрятать и запереть курсор до Dispose результата.</summary>
        public IDisposable Lock()
        {
            _locks++;
            Apply();
            return new LockHandle(this);
        }

        private void Apply()
        {
            bool gamepad = _input.ControlScheme == ControlSchemeType.Gamepad;

            Cursor.lockState = IsLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !IsLocked && !gamepad;
        }

        private sealed class LockHandle : IDisposable
        {
            private CursorService _owner;

            public LockHandle(CursorService owner) => _owner = owner;

            public void Dispose()
            {
                if (_owner == null)
                    return;

                _owner._locks--;
                _owner.Apply();
                _owner = null;
            }
        }
    }
}
