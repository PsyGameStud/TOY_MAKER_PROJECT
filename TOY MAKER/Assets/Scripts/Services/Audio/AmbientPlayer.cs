using Core.Foundation.Tweening;
using Core.Services.Configurations.Audio;
using UnityEngine;

namespace Core.Services.Audio
{
    /// <summary>
    /// Фон сцены (ветер, лес): один зацикленный клип. Обычно включается сам из AudioConfig.Scenes;
    /// Play(clip) / Stop() — чтобы поменять вручную. Смена: старый затихает, затем нарастает новый.
    /// </summary>
    public sealed class AmbientPlayer
    {
        private readonly AudioConfig _config;
        private readonly AudioSource _source;
        private Tween _fade;

        internal AmbientPlayer(AudioConfig config, Transform root)
        {
            _config = config;
            _source = AudioService.CreateLoopSource("Ambient", root, config.AmbientGroup);
        }

        public AudioClip Current { get; private set; }

        /// <summary>Сменить фон. null — затихнуть.</summary>
        public void Play(AudioClip clip)
        {
            if (clip == Current)
                return;

            Current = clip;
            _fade?.Kill();

            if (_source.isPlaying)
                Fade(0f, _config.FadeOutDuration, () => Begin(clip));
            else
                Begin(clip);
        }

        public void Stop() => Play(null);

        internal void Dispose() => _fade?.Kill();

        private void Begin(AudioClip clip)
        {
            _source.Stop();
            _source.volume = 0f;
            _source.clip = clip;

            if (clip == null)
                return;

            _source.Play();
            Fade(1f, _config.FadeInDuration, null);
        }

        private void Fade(float target, float fullDuration, System.Action onComplete)
        {
            float duration = fullDuration * Mathf.Clamp01(Mathf.Abs(_source.volume - target));
            if (duration <= 0f)
            {
                _source.volume = target;
                onComplete?.Invoke();
                return;
            }

            _fade = Tweens.Float(_source.volume, target, duration, value => _source.volume = value)
                .SetEase(Ease.Linear)
                .SetIgnoreTimeScale()
                .SetLink(_source);

            if (onComplete != null)
                _fade.OnComplete(onComplete);
        }
    }
}
