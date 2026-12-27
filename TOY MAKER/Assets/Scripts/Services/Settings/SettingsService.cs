using Core.DI.Dependency;
using Core.Services.Audio;
using UnityEngine;

namespace Core.Services.Settings
{
    public enum VolumeKind
    {
        Master,
        Sfx,
        Ambient,
    }

    /// <summary>Настройки игрока: громкость и экран. Хранятся отдельно от сохранения игры. Язык — в LocalizationService.</summary>
    public sealed class SettingsService : IDependency, IInitializable
    {
        private const float DEFAULT_VOLUME = 0.8f;

        [Inject] private AudioService _audio;

        public bool Fullscreen => Screen.fullScreen;

        public void Initialize()
        {
            foreach (VolumeKind kind in System.Enum.GetValues(typeof(VolumeKind)))
                Apply(kind, GetVolume(kind));
        }

        public float GetVolume(VolumeKind kind) => PlayerPrefs.GetFloat(Key(kind), DEFAULT_VOLUME);

        public void SetVolume(VolumeKind kind, float volume)
        {
            PlayerPrefs.SetFloat(Key(kind), volume);
            Apply(kind, volume);
        }

        public void SetFullscreen(bool value)
        {
            Resolution display = Screen.currentResolution;
            if (value)
                Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(display.width * 3 / 4, display.height * 3 / 4, FullScreenMode.Windowed);
        }

        private static string Key(VolumeKind kind) => "volume." + kind;

        private void Apply(VolumeKind kind, float volume)
        {
            switch (kind)
            {
                case VolumeKind.Master:
                    _audio.MainVolume(volume);
                    break;
                case VolumeKind.Sfx:
                    _audio.SfxVolume(volume);
                    break;
                case VolumeKind.Ambient:
                    _audio.AmbientVolume(volume);
                    break;
            }
        }
    }
}
