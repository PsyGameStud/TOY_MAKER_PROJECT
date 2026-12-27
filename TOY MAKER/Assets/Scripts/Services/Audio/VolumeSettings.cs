using System;
using Core.Services.Configurations.Audio;
using UnityEngine;

namespace Core.Services.Audio
{
    public enum VolumeChannel
    {
        Master,
        Music,
        Ambient,
        Sfx
    }

    /// <summary>
    /// Громкость каналов (0…1): ставится в микшер и сохраняется между запусками (PlayerPrefs).
    /// </summary>
    public sealed class VolumeSettings
    {
        private const string PREFS_PREFIX = "Audio.Volume.";
        private const float MIN_LINEAR = 0.0001f; // -80 дБ: тише микшер не умеет
        private const float MUTED_DB = -80f;

        private readonly AudioConfig _config;
        private readonly float[] _volumes = new float[4];

        public VolumeSettings(AudioConfig config)
        {
            _config = config;

            foreach (VolumeChannel channel in (VolumeChannel[])Enum.GetValues(typeof(VolumeChannel)))
                _volumes[(int)channel] = Mathf.Clamp01(PlayerPrefs.GetFloat(PREFS_PREFIX + channel, 1f));
        }

        /// <summary>Громкость канала изменилась (канал, новое значение).</summary>
        public event Action<VolumeChannel, float> Changed;

        public float Get(VolumeChannel channel) => _volumes[(int)channel];

        public void Set(VolumeChannel channel, float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (Mathf.Approximately(_volumes[(int)channel], volume))
                return;

            _volumes[(int)channel] = volume;
            PlayerPrefs.SetFloat(PREFS_PREFIX + channel, volume);
            Apply(channel);
            Changed?.Invoke(channel, volume);
        }

        /// <summary>
        /// Записать всё в микшер. Значения, выставленные до первого кадра микшера, он сбрасывает
        /// к снимку, поэтому AudioService вызывает это ещё раз в Start.
        /// </summary>
        public void ApplyAll()
        {
            foreach (VolumeChannel channel in (VolumeChannel[])Enum.GetValues(typeof(VolumeChannel)))
                Apply(channel);
        }

        /// <summary>Сохранить на диск сейчас (иначе PlayerPrefs пишутся при выходе).</summary>
        public void Save() => PlayerPrefs.Save();

        private void Apply(VolumeChannel channel)
        {
            if (_config.Mixer == null)
                return;

            string parameter = ParameterOf(channel);
            if (string.IsNullOrEmpty(parameter))
                return;

            float volume = _volumes[(int)channel];
            float decibels = Mathf.Log10(Mathf.Max(volume, MIN_LINEAR)) * 20f;

            // Музыка сводится тише эффектов на MusicMixOffsetDb; полная тишина остаётся тишиной.
            if (channel == VolumeChannel.Music && volume > MIN_LINEAR)
                decibels = Mathf.Max(MUTED_DB, decibels + _config.MusicMixOffsetDb);

            // SetFloat отказывает и до запуска микшера, а GetFloat видит параметр всегда: ошибка только при неверном имени.
            if (!_config.Mixer.SetFloat(parameter, decibels) && !_config.Mixer.GetFloat(parameter, out _))
                Debug.LogError($"[VolumeSettings] Exposed parameter '{parameter}' is not found in '{_config.Mixer.name}'.");
        }

        private string ParameterOf(VolumeChannel channel) => channel switch
        {
            VolumeChannel.Master => _config.MasterVolumeParameter,
            VolumeChannel.Music => _config.MusicVolumeParameter,
            VolumeChannel.Ambient => _config.AmbientVolumeParameter,
            VolumeChannel.Sfx => _config.SfxVolumeParameter,
            _ => null
        };
    }
}
