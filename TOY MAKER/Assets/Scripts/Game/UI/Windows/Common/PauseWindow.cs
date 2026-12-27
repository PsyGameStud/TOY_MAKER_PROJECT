using System;
using Core.DI.Dependency;
using Core.Services.Windows;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using Game.UI.Windows.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Common
{
    public readonly struct PauseArgs
    {
        public readonly Action Closed;
        public readonly Action Leave;

        public PauseArgs(Action closed, Action leave)
        {
            Closed = closed;
            Leave = leave;
        }
    }

    /// <summary>Меню в мастерской: продолжить, настройки, выйти в главное меню.</summary>
    public class PauseWindow : Window<PauseArgs>
    {
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _leaveButton;

        [Inject] private WindowService _windows;

        public override void Setup()
        {
            _continueButton.onClick.AddListener(CloseWindow);
            _settingsButton.onClick.AddListener(() => _windows.Show<SettingsWindow>().Forget());
            _leaveButton.onClick.AddListener(() => Args.Leave?.Invoke());
            OnClosedWindow += () => Args.Closed?.Invoke();
        }

        protected override void Bind(PauseArgs args) { }
    }
}
