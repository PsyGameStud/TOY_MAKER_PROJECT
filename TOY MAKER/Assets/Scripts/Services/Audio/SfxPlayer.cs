using System.Collections.Generic;
using Core.Foundation.Tweening;
using Core.Services.Configurations.Audio;
using UnityEngine;

namespace Core.Services.Audio
{
    /// <summary>
    /// Короткие звуки по SfxId: пул голосов (растёт до потолка), 2D / 3D / привязка к объекту,
    /// зацикленные звуки с остановкой по хэндлу.
    ///
    /// Правила вытеснения:
    /// - у звука есть лимит копий (MaxInstances) — сверх него быстро затихает самая старая копия;
    /// - запуск чаще MinInterval отбрасывается (десять одинаковых ударов в кадре = один);
    /// - голоса кончились — вытесняется самый неважный (Priority) и самый старый звук; важнее нового нет — новый не играет.
    /// </summary>
    public sealed class SfxPlayer
    {
        private const int RESERVED_REAL_VOICES = 4;
        private const float EVICT_FADE_DURATION = 0.05f;

        private sealed class Voice
        {
            public AudioSource Source;
            public SfxDefinition Definition;
            public SfxId Id;
            public Transform Follow;
            public bool HasFollow;
            public bool Active;
            public int Generation;
            public float StartedAt;
            public int StartFrame;
            public Tween Fade;
            public float BaseVolume;
            public float BasePitch;

            public bool IsFading => Fade != null && Fade.IsActive;
        }

        private readonly AudioConfig _config;
        private readonly Transform _root;
        private readonly List<Voice> _voices = new();
        private readonly Dictionary<SfxDefinition, float> _lastPlayTime = new();
        private readonly Dictionary<SfxDefinition, int> _lastClipIndex = new();
        private readonly HashSet<SfxId> _reportedMissing = new();
        private readonly int _maxPoolSize;
        private int _nextGeneration = 1;

        internal SfxPlayer(AudioConfig config, Transform root)
        {
            _config = config;
            _root = root;

            int realVoices = AudioSettings.GetConfiguration().numRealVoices;
            _maxPoolSize = Mathf.Max(1, Mathf.Min(config.SfxMaxPoolSize, realVoices - RESERVED_REAL_VOICES));

            for (int i = 0; i < Mathf.Clamp(config.SfxPoolSize, 1, _maxPoolSize); i++)
                CreateVoice();
        }

        public int PoolSize => _voices.Count;
        public int MaxPoolSize => _maxPoolSize;

        public int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (Voice voice in _voices)
                {
                    if (voice.Active)
                        count++;
                }

                return count;
            }
        }

        /// <summary>2D-звук (интерфейс, «в голове»).</summary>
        public SfxHandle Play(SfxId id) => Play(id, false, Vector3.zero, null);

        /// <summary>Звук в точке мира (если у звука выключен Spatial — всё равно 2D).</summary>
        public SfxHandle PlayAt(SfxId id, Vector3 position) => Play(id, true, position, null);

        /// <summary>Звук, который едет за объектом и замолкает, когда объект выключен или уничтожен.</summary>
        public SfxHandle PlayAttached(SfxId id, Transform target)
        {
            if (target == null)
                return SfxHandle.Invalid;

            return Play(id, true, target.position, target);
        }

        public bool IsPlaying(SfxHandle handle) => TryGetVoice(handle, out _);

        /// <summary>Множители громкости и тона поверх выпавших при запуске (двигатель, ветер).</summary>
        public void SetModulation(SfxHandle handle, float volumeScale, float pitchScale)
        {
            if (!TryGetVoice(handle, out Voice voice) || voice.IsFading)
                return;

            voice.Source.volume = voice.BaseVolume * Mathf.Max(0f, volumeScale);
            voice.Source.pitch = Mathf.Max(0.01f, voice.BasePitch * pitchScale);
        }

        public void Stop(SfxHandle handle, bool immediate = false)
        {
            if (TryGetVoice(handle, out Voice voice))
                StopVoice(voice, immediate);
        }

        /// <param name="includeUi">Глушить ли и звуки интерфейса.</param>
        /// <param name="keepStartedThisFrame">Не трогать звуки, запущенные в этом кадре (смена сцены по клику).</param>
        public void StopAll(bool includeUi = true, bool keepStartedThisFrame = false)
        {
            int frame = Time.frameCount;

            foreach (Voice voice in _voices)
            {
                if (!voice.Active)
                    continue;

                if (!includeUi && voice.Definition.Channel == SfxChannel.UI)
                    continue;

                if (keepStartedThisFrame && voice.StartFrame == frame)
                    continue;

                StopVoice(voice, false);
            }
        }

        internal void Tick()
        {
            foreach (Voice voice in _voices)
            {
                if (!voice.Active)
                    continue;

                if (voice.HasFollow)
                {
                    if (voice.Follow == null || !voice.Follow.gameObject.activeInHierarchy)
                    {
                        StopVoice(voice, false);
                        continue;
                    }

                    voice.Source.transform.position = voice.Follow.position;
                }

                if (!voice.Source.loop && !voice.Source.isPlaying && !voice.IsFading)
                    Release(voice);
            }
        }

        internal void Dispose()
        {
            foreach (Voice voice in _voices)
                voice.Fade?.Kill();
        }

        // ------------------------------ play ------------------------------

        private SfxHandle Play(SfxId id, bool positioned, Vector3 position, Transform follow)
        {
            if (!TryGetDefinition(id, out SfxDefinition definition))
                return SfxHandle.Invalid;

            float now = Time.unscaledTime;
            if (_lastPlayTime.TryGetValue(definition, out float lastTime) && now - lastTime < definition.MinInterval)
                return SfxHandle.Invalid;

            Voice voice = AcquireVoice(definition);
            if (voice == null)
                return SfxHandle.Invalid;

            _lastPlayTime[definition] = now;
            StartVoice(voice, id, definition, positioned && definition.Spatial, position, follow);
            return new SfxHandle(_voices.IndexOf(voice), voice.Generation);
        }

        private bool TryGetDefinition(SfxId id, out SfxDefinition definition)
        {
            definition = null;

            if (id == SfxId.None)
                return false;

            if (_config.Sfx.TryGetValue(id, out definition) && definition != null && definition.HasClips)
                return true;

            // Один раз на id — чтобы частый звук без записи не засыпал консоль.
            if (_reportedMissing.Add(id))
                Debug.LogWarning($"[SfxPlayer] Sfx '{id}' has no definition or clips in AudioConfig.Sfx.");

            return false;
        }

        private Voice AcquireVoice(SfxDefinition definition)
        {
            if (definition.MaxInstances > 0 && CountInstances(definition, out Voice oldestSame) >= definition.MaxInstances)
            {
                Voice spare = FindFreeVoice();
                if (spare == null)
                    return Recycle(oldestSame);

                FadeOutVoice(oldestSame, EVICT_FADE_DURATION);
                return spare;
            }

            Voice free = FindFreeVoice();
            if (free != null)
                return free;

            Voice victim = FindVictim(definition.Priority);
            return victim != null ? Recycle(victim) : null;
        }

        private int CountInstances(SfxDefinition definition, out Voice oldest)
        {
            int count = 0;
            oldest = null;

            foreach (Voice voice in _voices)
            {
                if (!voice.Active || voice.Definition != definition || voice.IsFading)
                    continue;

                count++;
                if (oldest == null || voice.StartedAt < oldest.StartedAt)
                    oldest = voice;
            }

            return count;
        }

        private Voice FindFreeVoice()
        {
            foreach (Voice voice in _voices)
            {
                if (!voice.Active)
                    return voice;
            }

            return _voices.Count < _maxPoolSize ? CreateVoice() : null;
        }

        private Voice FindVictim(int priority)
        {
            Voice victim = null;

            foreach (Voice voice in _voices)
            {
                // Меньшее число — важнее: более важный звук не вытесняем.
                if (!voice.Active || voice.Definition.Priority < priority)
                    continue;

                if (victim == null
                    || voice.Definition.Priority > victim.Definition.Priority
                    || (voice.Definition.Priority == victim.Definition.Priority && voice.StartedAt < victim.StartedAt))
                    victim = voice;
            }

            return victim;
        }

        private Voice Recycle(Voice voice)
        {
            Release(voice);
            return voice;
        }

        private void StartVoice(Voice voice, SfxId id, SfxDefinition definition, bool spatial, Vector3 position, Transform follow)
        {
            AudioSource source = voice.Source;

            source.clip = PickClip(definition);
            source.outputAudioMixerGroup = _config.GroupFor(definition.Channel);
            source.volume = Random.Range(definition.VolumeRange.x, definition.VolumeRange.y);
            source.pitch = Mathf.Max(0.01f, Random.Range(definition.PitchRange.x, definition.PitchRange.y));
            source.loop = definition.Loop;
            source.priority = definition.Priority;
            source.spatialBlend = spatial ? 1f : 0f;
            source.minDistance = definition.MinDistance;
            source.maxDistance = definition.MaxDistance;
            source.rolloffMode = definition.Rolloff;
            source.dopplerLevel = 0f;
            source.transform.position = spatial ? (follow != null ? follow.position : position) : _root.position;

            voice.BaseVolume = source.volume;
            voice.BasePitch = source.pitch;
            voice.Definition = definition;
            voice.Id = id;
            voice.Follow = spatial ? follow : null;
            voice.HasFollow = voice.Follow != null;
            voice.Active = true;
            voice.Generation = _nextGeneration++;
            voice.StartedAt = Time.unscaledTime;
            voice.StartFrame = Time.frameCount;

            source.Play();
        }

        private AudioClip PickClip(SfxDefinition definition)
        {
            int count = definition.Clips.Length;
            int index = Random.Range(0, count);

            if (definition.AvoidRepeat && count > 1 && _lastClipIndex.TryGetValue(definition, out int last) && index == last)
                index = (index + 1 + Random.Range(0, count - 1)) % count;

            _lastClipIndex[definition] = index;

            if (definition.Clips[index] != null)
                return definition.Clips[index];

            foreach (AudioClip clip in definition.Clips)
            {
                if (clip != null)
                    return clip;
            }

            return null;
        }

        // ------------------------------ stop ------------------------------

        private void StopVoice(Voice voice, bool immediate)
        {
            float fade = voice.Definition != null ? voice.Definition.StopFadeDuration : 0f;
            FadeOutVoice(voice, immediate ? 0f : fade);
        }

        private void FadeOutVoice(Voice voice, float duration)
        {
            if (duration <= 0f || !voice.Source.isPlaying)
            {
                Release(voice);
                return;
            }

            if (voice.IsFading)
                return;

            int generation = voice.Generation;
            AudioSource source = voice.Source;

            voice.Fade = Tweens.Float(source.volume, 0f, duration, value => source.volume = value)
                .SetEase(Ease.Linear)
                .SetIgnoreTimeScale()
                .SetLink(source)
                .OnComplete(() =>
                {
                    if (voice.Generation == generation)
                        Release(voice);
                });
        }

        private void Release(Voice voice)
        {
            voice.Fade?.Kill();
            voice.Fade = null;
            voice.Source.Stop();
            voice.Source.clip = null;
            voice.Follow = null;
            voice.HasFollow = false;
            voice.Active = false;
            voice.Definition = null;
            voice.Id = SfxId.None;
        }

        private bool TryGetVoice(SfxHandle handle, out Voice voice)
        {
            voice = null;

            if (!handle.IsValid || handle.VoiceIndex < 0 || handle.VoiceIndex >= _voices.Count)
                return false;

            Voice candidate = _voices[handle.VoiceIndex];
            if (!candidate.Active || candidate.Generation != handle.Generation)
                return false;

            voice = candidate;
            return true;
        }

        private Voice CreateVoice()
        {
            var source = new GameObject($"SfxVoice_{_voices.Count}").AddComponent<AudioSource>();
            source.transform.SetParent(_root, false);
            source.playOnAwake = false;

            var voice = new Voice { Source = source };
            _voices.Add(voice);
            return voice;
        }
    }
}
