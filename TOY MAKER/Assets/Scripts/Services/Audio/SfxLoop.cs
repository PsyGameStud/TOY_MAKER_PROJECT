using Core.Services.Configurations.Audio;
using UnityEngine;

namespace Core.Services.Audio
{
    /// <summary>
    /// Петля из пула (мотор, скрежет): <see cref="Set"/> каждый кадр задаёт громкость и высоту (доли от тех, что в <see cref="SfxDefinition"/>).
    /// Почти неслышная — сама отдаёт голос пулу, зазвучала снова — берёт заново. Звук петли в определении должен быть с <c>Loop</c>.
    /// </summary>
    public sealed class SfxLoop
    {
        private const float SILENT = 0.005f;
        private const float RETRY = 0.25f;

        private readonly AudioService _audio;
        private readonly Transform _follow;
        private SfxHandle _handle;
        private SfxId _playing;
        private float _retryAt;

        /// <summary>Какой звук играет петля; смена — на следующем <see cref="Set"/>.</summary>
        public SfxId Id { get; set; }
        public float Volume { get; private set; }
        public bool IsPlaying => _audio != null && _audio.IsSfxPlaying(_handle);

        /// <param name="follow">За чем звук едет в мире; null — звук «у себя» (2D).</param>
        public SfxLoop(AudioService audio, SfxId id, Transform follow = null)
        {
            _audio = audio;
            Id = id;
            _follow = follow;
        }

        public void Set(float volume, float pitch = 1f)
        {
            Volume = volume;
            if (_audio == null)
                return;
            if (volume <= SILENT)
            {
                Stop();
                return;
            }
            if (_audio.IsSfxPlaying(_handle) && _playing == Id)
            {
                _audio.SetSfxModulation(_handle, volume, pitch);
                return;
            }
            // Не завёлся (далеко от слушателя, пул занят) — пробуем снова не каждый кадр.
            if (_playing == Id && Time.unscaledTime < _retryAt)
                return;
            _retryAt = Time.unscaledTime + RETRY;
            _audio.StopSfx(_handle, true);
            _playing = Id;
            _handle = _follow != null
                ? _audio.PlaySfxAttached(Id, _follow, volume, pitch)
                : _audio.PlaySfx(Id, volume, pitch);
        }

        public void Stop()
        {
            Volume = 0f;
            if (_audio != null && _handle.IsValid)
                _audio.StopSfx(_handle);
            _handle = SfxHandle.Invalid;
            _playing = SfxId.None;
        }
    }
}
