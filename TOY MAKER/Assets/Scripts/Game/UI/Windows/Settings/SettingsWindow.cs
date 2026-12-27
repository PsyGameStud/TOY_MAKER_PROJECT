using System.Collections.Generic;
using Core.DI.Dependency;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Core.Services.Localization;
using Core.Services.Settings;
using Core.UI.Windows.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Settings
{
    /// <summary>Громкость, язык и полный экран. Всё применяется сразу.</summary>
    public class SettingsWindow : Window
    {
        [Tooltip("По порядку VolumeKind: общая, эффекты, фон.")]
        [SerializeField] private Slider[] _volumes;
        [SerializeField] private Button _languageButton;
        [SerializeField] private TMP_Text _language;
        [SerializeField] private Button _screenButton;
        [SerializeField] private TMP_Text _screen;
        [SerializeField] private Button _closeButton;

        [Inject] private SettingsService _settings;
        [Inject] private LocalizationService _localization;
        [Inject] private AudioService _audio;

        private bool _fullscreen;

        public override void Setup()
        {
            _fullscreen = _settings.Fullscreen;
            for (int i = 0; i < _volumes.Length; i++)
            {
                var kind = (VolumeKind)i;
                _volumes[i].SetValueWithoutNotify(_settings.GetVolume(kind));
                _volumes[i].onValueChanged.AddListener(value => _settings.SetVolume(kind, value));
            }

            _languageButton.onClick.AddListener(NextLanguage);
            _screenButton.onClick.AddListener(ToggleScreen);
            _closeButton.onClick.AddListener(CloseWindow);
            _localization.Changed += Refresh;
            Refresh();
        }

        protected override void OnDestroy()
        {
            if (_localization != null)
                _localization.Changed -= Refresh;
            base.OnDestroy();
        }

        private void NextLanguage()
        {
            _audio.PlaySfx(SfxId.UI_Select);
            IReadOnlyList<string> languages = _localization.Languages;
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i] != _localization.Language)
                    continue;
                _localization.SetLanguage(languages[(i + 1) % languages.Count]);
                return;
            }
        }

        private void ToggleScreen()
        {
            _audio.PlaySfx(SfxId.UI_Select);
            // Screen.fullScreen меняется только в конце кадра, поэтому помним выбор сами.
            _fullscreen = !_fullscreen;
            _settings.SetFullscreen(_fullscreen);
            Refresh();
        }

        private void Refresh()
        {
            _language.text = _localization.Get("settings.language_name");
            _screen.text = _localization.Get(_fullscreen ? "settings.fullscreen" : "settings.windowed");
        }
    }
}
