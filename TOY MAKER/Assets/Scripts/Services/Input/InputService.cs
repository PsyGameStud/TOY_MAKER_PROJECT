using System;
using System.Collections.Generic;
using System.Linq;
using Core.DI.Dependency;
using Core.Services.Windows;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.UI;

namespace Core.Services.Input
{
    public enum InputType
    {
        Default = 0,
        UI = 1,
        Player = 2,
    }

    public enum ControlSchemeType
    {
        Undefined = -1,
        KeyboardAndMouse,
        Gamepad
    }
    
    public enum InputDeviceType
    {
        None = -1,
        KeyboardAndMouse,
        Xbox,
        DualShock,
        DualSense,
        NintendoSwitch
    }

    /// <summary>
    /// Ввод. Единственный экземпляр действий — сгенерированный <see cref="InputControl"/>: им же пользуются
    /// UI-модуль EventSystem и определение устройства, поэтому включение карт и ребайнды едины для всех.
    ///
    /// Схема управления и устройство определяются по последнему сработавшему действию.
    /// Курсором сервис не управляет — это делает CursorService по событию ControlSchemeChanged.
    /// </summary>
    public class InputService : MonoBehaviour, IInitializable, IDisposable, IDependency, IBackButtonSource
    {
        public event Action ControlSchemeChanged;
        public event Action OnDeviceChanged;

        /// <summary>Нажата пауза / «назад» (карта Default, действие Pause).</summary>
        public event Action BackPressed;

        private Dictionary<InputType, InputActionMap> _inputMaps = new();
        private InputControl _gameInput;
        private EventSystem _eventSystem;
        private InputDevice _currentDevice;

        private InputType[] _currentInputTypes = Array.Empty<InputType>();

        public EventSystem CurrentEventSystem => _eventSystem;
        public InputType CurrentInput { get; private set; }

        /// <summary>Те самые действия, что работают в игре и UI (для ребайндов и сохранения привязок).</summary>
        public InputActionAsset Actions => _gameInput?.asset;

        public InputControl.UIActions UIActions { get; private set; }
        public InputControl.PlayerActions PlayerActions { get; private set; }
        public InputControl.DefaultActions DefaultActions { get; private set; }

        public ControlSchemeType ControlScheme { get; private set; } = ControlSchemeType.Undefined;
        public InputDeviceType DeviceType { get; private set; } = InputDeviceType.None;
        public string CurrentDeviceTag { get; private set; }

        public void Initialize()
        {
            _gameInput = new InputControl();

            UIActions = _gameInput.UI;
            PlayerActions = _gameInput.Player;
            DefaultActions = _gameInput.Default;

            // Карту UI сюда не кладём: её включает модуль EventSystem, и SetInput не должен её выключать,
            // иначе интерфейс перестанет реагировать на мышь и геймпад.
            _inputMaps = new Dictionary<InputType, InputActionMap>
            {
                { InputType.Player, PlayerActions },
                { InputType.Default, DefaultActions },
            };

            // Default (пауза / назад) нужна всегда: по ней закрываются окна.
            SetInput(InputType.Default, InputType.Player);
            DefaultActions.Pause.started += OnPausePressed;

            var eventSystemObject = new GameObject("[EVENT_SYSTEM]", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.transform.SetParent(transform, false);
            _eventSystem = eventSystemObject.GetComponent<EventSystem>();

            // UI читает тот же экземпляр действий; карту UI модуль включает сам.
            _eventSystem.GetComponent<InputSystemUIInputModule>().actionsAsset = _gameInput.asset;

            InputSystem.onActionChange += OnActionChange;
        }

        private void OnPausePressed(InputAction.CallbackContext context) => BackPressed?.Invoke();

        public void Dispose()
        {
            InputSystem.onActionChange -= OnActionChange;

            if (_gameInput == null)
                return;

            DefaultActions.Pause.started -= OnPausePressed;
            _gameInput.Disable();
            _gameInput.Dispose();
            _gameInput = null;
        }

        private void OnDestroy() => Dispose();

        public InputType[] GetCurrentInput() => _currentInputTypes;

        /// <summary>
        /// Включить перечисленные карты и выключить остальные. Карта UI всегда работает
        /// (ей управляет EventSystem), InputType.UI здесь означает «только интерфейс, без геймплея».
        /// Чтобы запретить клики по окну, используйте Window.SetInteractable.
        /// </summary>
        public void SetInput(params InputType[] inputTypes)
        {
            _currentInputTypes = inputTypes ?? Array.Empty<InputType>();

            CurrentInput = _currentInputTypes.Length > 0 ? _currentInputTypes[^1] : InputType.Default;

            foreach (KeyValuePair<InputType, InputActionMap> map in _inputMaps)
            {
                if (_currentInputTypes.Contains(map.Key))
                    map.Value.Enable();
                else
                    map.Value.Disable();
            }
        }

        // Срабатывание любого действия наших карт говорит, каким устройством сейчас играют.
        private void OnActionChange(object action, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || action is not InputAction inputAction)
                return;

            if (_gameInput == null || inputAction.actionMap?.asset != _gameInput.asset)
                return;

            InputDevice device = inputAction.activeControl?.device;
            if (device == null || device == _currentDevice)
                return;

            _currentDevice = device;
            CurrentDeviceTag = device is Mouse or Keyboard ? device.name : GAMEPAD_TAG;
            OnDeviceChanged?.Invoke();

            UpdateScheme(device);
        }

        private const string GAMEPAD_TAG = "Gamepad";

        private void UpdateScheme(InputDevice device)
        {
            ControlSchemeType scheme;
            InputDeviceType type;

            switch (device)
            {
                case Gamepad gamepad:
                    scheme = ControlSchemeType.Gamepad;
#if PLATFORM_SWITCH
                    type = InputDeviceType.NintendoSwitch;
#else
                    if (gamepad is DualSenseGamepadHID)
                        type = InputDeviceType.DualSense;
                    else if (gamepad is DualShockGamepad)
                        type = InputDeviceType.DualShock;
                    else
                        type = InputDeviceType.Xbox;
#endif
                    break;
                case Keyboard:
                case Mouse:
                    scheme = ControlSchemeType.KeyboardAndMouse;
                    type = InputDeviceType.KeyboardAndMouse;
                    break;
                default:
                    return;
            }

            if (ControlScheme == scheme && DeviceType == type)
                return;

            ControlScheme = scheme;
            DeviceType = type;
            ControlSchemeChanged?.Invoke();
        }
    }
}
