using System;
using System.Collections.Generic;
using Core.Foundation.Tweening;
using Core.Services.Configurations.Audio;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Core.Services.Audio
{
    /// <summary>
    /// Музыка из плейлистов AudioConfig. Обычно ей управляет AudioService сам (музыка сцены, кью),
    /// вручную — Play(playlist) / Stop / Next / SetPaused.
    ///
    /// Смена плейлиста: старый трек затихает (FadeOutDuration), новый одновременно нарастает (FadeInDuration)
    /// на втором источнике. Трек, который уже играет и есть в новом плейлисте, не перезапускается.
    /// Трек доиграл сам — следующий входит с коротким нарастанием (PlaylistNextTrackFadeIn).
    /// </summary>
    public sealed class MusicPlayer
    {
        private const float MIN_PLAY_TIME_BEFORE_ADVANCE = 0.5f;

        private readonly AudioConfig _config;
        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly Tween[] _fades = new Tween[2];
        private readonly List<AudioClip> _order = new();
        private int _active;

        private MusicPlaylist _playlist;
        private int _index;
        private float _clipStartedAt;

        internal MusicPlayer(AudioConfig config, Transform root)
        {
            _config = config;
            _sources[0] = AudioService.CreateLoopSource("Music_A", root, config.MusicGroup);
            _sources[1] = AudioService.CreateLoopSource("Music_B", root, config.MusicGroup);
        }

        /// <summary>Сменился плейлист или трек, музыку поставили на паузу или сняли с неё.</summary>
        public event Action StateChanged;

        public MusicPlaylist ActivePlaylist => _playlist;
        public AudioClip CurrentClip => Active.clip;
        public int TrackIndex => _index;
        public int TrackCount => _order.Count;
        public bool IsPaused { get; private set; }

        private AudioSource Active => _sources[_active];

        /// <summary>Играть плейлист. null или пустой — музыка затихает.</summary>
        public void Play(MusicPlaylist playlist)
        {
            if (playlist != null && playlist.IsEmpty)
                playlist = null;

            if (ReferenceEquals(playlist, _playlist) && !IsPaused)
                return;

            _playlist = playlist;
            IsPaused = false;
            BuildOrder(avoidFirst: null);

            if (_order.Count == 0)
            {
                SwitchTo(null, _config.FadeInDuration);
                StateChanged?.Invoke();
                return;
            }

            // Тот же трек есть в новом плейлисте — пусть играет дальше.
            int current = Active.clip != null && Active.isPlaying ? _order.IndexOf(Active.clip) : -1;
            _index = current >= 0 ? current : 0;

            SwitchTo(_order[_index], _config.FadeInDuration);
            StateChanged?.Invoke();
        }

        public void Stop() => Play(null);

        /// <summary>Следующий трек плейлиста сразу.</summary>
        public void Next()
        {
            if (_order.Count < 2)
                return;

            IsPaused = false;
            Advance(_config.FadeInDuration);
        }

        /// <summary>Пауза помнит место: продолжение играет тот же трек с того же места.</summary>
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused || Active.clip == null)
                return;

            IsPaused = paused;
            AudioSource source = Active;

            if (paused)
            {
                FadeSource(_active, 0f, _config.FadeOutDuration, () => source.Pause());
            }
            else
            {
                source.UnPause();
                if (!source.isPlaying)
                    source.Play();

                _clipStartedAt = Time.unscaledTime;
                FadeSource(_active, 1f, _config.FadeInDuration, null);
            }

            StateChanged?.Invoke();
        }

        internal void Tick()
        {
            if (_order.Count < 2 || IsPaused || Active.clip == null || IsFading(_active))
                return;

            if (Active.isPlaying || Time.unscaledTime - _clipStartedAt < MIN_PLAY_TIME_BEFORE_ADVANCE)
                return;

            Advance(_config.PlaylistNextTrackFadeIn);
        }

        internal void Dispose()
        {
            foreach (Tween fade in _fades)
                fade?.Kill();
        }

        private void Advance(float fadeIn)
        {
            _index++;

            if (_index >= _order.Count)
            {
                BuildOrder(avoidFirst: _order[^1]);
                _index = 0;
            }

            SwitchTo(_order[_index], fadeIn);
            StateChanged?.Invoke();
        }

        private void BuildOrder(AudioClip avoidFirst)
        {
            _order.Clear();

            if (_playlist == null)
                return;

            foreach (AudioClip clip in _playlist.Clips)
            {
                if (clip != null)
                    _order.Add(clip);
            }

            if (_playlist.Order != MusicOrder.Shuffle)
                return;

            for (int i = _order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }

            // Новый круг не начинается с только что сыгранного трека.
            if (avoidFirst != null && _order.Count > 1 && _order[0] == avoidFirst)
                (_order[0], _order[1]) = (_order[1], _order[0]);
        }

        private void SwitchTo(AudioClip clip, float fadeIn)
        {
            bool single = _order.Count == 1;

            // Нужный трек уже звучит — только довести громкость и поправить зацикливание.
            if (clip != null && Active.clip == clip && Active.isPlaying)
            {
                Active.loop = single;
                FadeSource(_active, 1f, fadeIn, null);
                return;
            }

            int previous = _active;
            if (_sources[previous].isPlaying)
                FadeSource(previous, 0f, _config.FadeOutDuration, () => _sources[previous].Stop());
            else
                _sources[previous].Stop();

            if (clip == null)
                return;

            _active = 1 - _active;
            AudioSource next = Active;

            _fades[_active]?.Kill();
            next.Stop();
            next.clip = clip;
            next.loop = single;
            next.volume = 0f;
            next.Play();
            _clipStartedAt = Time.unscaledTime;

            FadeSource(_active, 1f, fadeIn, null);
        }

        private void FadeSource(int index, float target, float fullDuration, Action onComplete)
        {
            AudioSource source = _sources[index];
            _fades[index]?.Kill();

            // Затухание с середины короче полного — скорость одна и та же.
            float duration = fullDuration * Mathf.Clamp01(Mathf.Abs(source.volume - target));
            if (duration <= 0f)
            {
                source.volume = target;
                onComplete?.Invoke();
                return;
            }

            Tween tween = Tweens.Float(source.volume, target, duration, value => source.volume = value)
                .SetEase(Ease.Linear)
                .SetIgnoreTimeScale()
                .SetLink(source);

            if (onComplete != null)
                tween.OnComplete(onComplete);

            _fades[index] = tween;
        }

        private bool IsFading(int index) => _fades[index] != null && _fades[index].IsActive;
    }
}
