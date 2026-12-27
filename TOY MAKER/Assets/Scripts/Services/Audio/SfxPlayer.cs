using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Core.Foundation.Tweening;
using UnityEngine;
using UnityEngine.Audio;

namespace Core.Services.Audio
{
    /// <summary>
    /// Пул голосов для звуков <see cref="SfxId"/>: лимит копий, пауза между запусками, приоритеты, затухание при остановке,
    /// звуки за пределами слышимости не запускаются. Журнал запусков — для окна отладки (Core Engine/Audio/Audio Debugger).
    /// Пока у звука нет записанных клипов, играет заглушка из кода.
    /// </summary>
    public class SfxPlayer
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public SfxDefinition Definition;
            public SfxId Id;
            public bool Spatial;
            public double StartDspTime;
            public Transform Follow;
            public bool HasFollow;
            public bool Active;
            public int Generation;
            public float StartedAt;
            public int StartFrame;
            public double EndDspTime;
            public Tween FadeTween;
            public float BaseVolume;
            public float BasePitch;

            public bool IsFading => FadeTween != null && FadeTween.IsActive;
        }

        private readonly AudioConfig _config;
        private readonly Transform _root;
        private readonly System.Func<Transform> _listener;
        private readonly List<Voice> _voices = new();
        private readonly Dictionary<SfxChannel, AudioMixerGroup> _groups = new();
        private readonly Dictionary<SfxDefinition, float> _lastPlayTime = new();
        private readonly Dictionary<SfxDefinition, int> _lastClipIndex = new();
        private readonly HashSet<SfxId> _reportedMissing = new();
        private readonly SfxTriggerRecord[] _log = new SfxTriggerRecord[256];

        private const int ReservedRealVoices = 4;
        private const float LeadInSilenceThreshold = 0.02f;
        private const float MaxLeadInTrim = 0.12f;
        private const float LeadInBackoff = 0.005f;
        private const float EvictFadeDuration = 0.05f;

        private static float[] _leadInBuffer;

        private readonly Dictionary<AudioClip, float> _leadIns = new();

        private int _nextGeneration = 1;
        private int _maxPoolSize;
        private int _logHead;
        private int _logCount;

        public int PoolSize => _voices.Count;
        public int MaxPoolSize => _maxPoolSize;
        public Transform Listener => _listener();
        public int TriggerVersion { get; private set; }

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

        public SfxPlayer(AudioConfig config, Transform root, System.Func<Transform> listener)
        {
            _config = config;
            _root = root;
            _listener = listener;

            AudioMixerGroup fallback = FindGroup(AudioMixerNames.SfxGroup);
            _groups[SfxChannel.World] = fallback;
            _groups[SfxChannel.UI] = FindGroup(AudioMixerNames.UiGroup) ?? fallback;
            _groups[SfxChannel.Ambient] = FindGroup(AudioMixerNames.AmbientGroup) ?? fallback;

            int realVoices = AudioSettings.GetConfiguration().numRealVoices;
            _maxPoolSize = Mathf.Max(1, Mathf.Min(config.SfxMaxPoolSize, realVoices - ReservedRealVoices));

            for (int i = 0; i < Mathf.Clamp(config.SfxPoolSize, 1, _maxPoolSize); i++)
                CreateVoice();
        }

        public SfxHandle Play(SfxId id, bool positioned, Vector3 position, Transform follow, float secondsUntilImpact = -1f,
            SfxOrigin origin = SfxOrigin.Local, float distanceScale = 1f, float volumeScale = 1f, float pitchScale = 1f)
        {
            Vector3 startPosition = follow != null ? follow.position : position;

            if (!TryGetDefinition(id, out SfxDefinition definition))
            {
                if (id != SfxId.None)
                    Record(id, origin, SfxTriggerResult.Missing, positioned, startPosition, SfxId.None);

                return SfxHandle.Invalid;
            }

            float now = Time.unscaledTime;
            if (_lastPlayTime.TryGetValue(definition, out float lastTime) && now - lastTime < definition.MinInterval)
            {
                Record(id, origin, SfxTriggerResult.Throttled, positioned, startPosition, SfxId.None);
                return SfxHandle.Invalid;
            }

            // Чужой звук (пришёл по сети) всегда звучит в мире — там, где товарищ.
            bool spatial = positioned && (definition.Spatial || origin == SfxOrigin.Received);

            distanceScale = Mathf.Clamp(distanceScale, 0.05f, 1f);

            if (spatial && !definition.Loop && IsOutOfRange(definition, startPosition, distanceScale))
            {
                Record(id, origin, SfxTriggerResult.OutOfRange, positioned, startPosition, SfxId.None);
                return SfxHandle.Invalid;
            }

            Voice voice = AcquireVoice(definition, out SfxId evicted);
            if (voice == null)
            {
                Record(id, origin, SfxTriggerResult.NoVoice, positioned, startPosition, SfxId.None);
                return SfxHandle.Invalid;
            }

            _lastPlayTime[definition] = now;
            StartVoice(voice, id, definition, spatial, startPosition, follow, secondsUntilImpact, distanceScale, volumeScale, pitchScale);
            Record(id, origin, SfxTriggerResult.Played, positioned, startPosition, evicted);

            return new SfxHandle(_voices.IndexOf(voice), voice.Generation);
        }

        public int CopyRecentTriggers(List<SfxTriggerRecord> into)
        {
            into.Clear();

            for (int i = 0; i < _logCount; i++)
            {
                int index = (_logHead - 1 - i + _log.Length) % _log.Length;
                into.Add(_log[index]);
            }

            return into.Count;
        }

        public void ClearTriggers()
        {
            _logHead = 0;
            _logCount = 0;
            TriggerVersion++;
        }

        public void CopyActiveVoices(List<SfxVoiceInfo> into)
        {
            into.Clear();
            double dspTime = AudioSettings.dspTime;

            for (int i = 0; i < _voices.Count; i++)
            {
                Voice voice = _voices[i];
                if (!voice.Active)
                    continue;

                AudioSource source = voice.Source;
                into.Add(new SfxVoiceInfo(
                    new SfxHandle(i, voice.Generation),
                    voice.Id,
                    voice.Definition,
                    source.clip,
                    voice.Spatial,
                    source.transform.position,
                    voice.StartedAt,
                    source.time,
                    dspTime < voice.StartDspTime,
                    voice.IsFading,
                    voice.HasFollow,
                    source.volume,
                    source.pitch));
            }
        }

        private void Record(SfxId id, SfxOrigin origin, SfxTriggerResult result, bool positioned, Vector3 position, SfxId evicted)
        {
            _log[_logHead] = new SfxTriggerRecord(Time.unscaledTime, Time.frameCount, id, origin, result, positioned, position, evicted);
            _logHead = (_logHead + 1) % _log.Length;
            _logCount = Mathf.Min(_logCount + 1, _log.Length);
            TriggerVersion++;
        }

        public bool IsPlaying(SfxHandle handle) => TryGetVoice(handle, out _);

        public void SetModulation(SfxHandle handle, float volumeScale, float pitchScale)
        {
            if (!TryGetVoice(handle, out Voice voice) || voice.IsFading)
                return;

            voice.Source.volume = voice.BaseVolume * Mathf.Max(0f, volumeScale);
            voice.Source.pitch = Mathf.Max(0.01f, voice.BasePitch * pitchScale);
        }

        public void Stop(SfxHandle handle, bool immediate = false)
        {
            if (!TryGetVoice(handle, out Voice voice))
                return;

            StopVoice(voice, immediate);
        }

        public void StopAll(bool includeUi, bool keepStartedThisFrame = false)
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

        public void Tick()
        {
            double dspTime = AudioSettings.dspTime;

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

                if (!voice.Source.loop && dspTime >= voice.EndDspTime && !voice.Source.isPlaying)
                    Release(voice);
            }
        }

        public void Dispose()
        {
            foreach (Voice voice in _voices)
                voice.FadeTween?.Kill();
        }

        private bool TryGetDefinition(SfxId id, out SfxDefinition definition)
        {
            definition = null;

            if (id == SfxId.None)
                return false;

            if (_config.Sfx != null && _config.Sfx.TryGetValue(id, out definition) && definition != null && definition.HasClips)
                return true;

            if (_reportedMissing.Add(id))
                Debug.LogWarning($"[SfxPlayer] Sfx '{id}' has no definition or clips in AudioConfig.");

            return false;
        }

        private bool IsOutOfRange(SfxDefinition definition, Vector3 position, float distanceScale)
        {
            Transform listener = _listener();
            if (listener == null)
                return false;

            float maxDistance = definition.MaxDistance * distanceScale * 1.1f;
            return (position - listener.position).sqrMagnitude > maxDistance * maxDistance;
        }

        private Voice AcquireVoice(SfxDefinition definition, out SfxId evicted)
        {
            evicted = SfxId.None;

            if (definition.MaxInstances > 0 && CountInstances(definition, out Voice oldestSame) >= definition.MaxInstances)
            {
                evicted = oldestSame.Id;
                Voice spare = FindFreeVoice();
                if (spare == null)
                    return Recycle(oldestSame);

                FadeOutVoice(oldestSame, EvictFadeDuration);
                return spare;
            }

            Voice free = FindFreeVoice();
            if (free != null)
                return free;

            Voice victim = FindVictim(definition.Priority);
            if (victim == null)
                return null;

            evicted = victim.Id;
            return Recycle(victim);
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

        private void StartVoice(Voice voice, SfxId id, SfxDefinition definition, bool spatial, Vector3 position, Transform follow,
            float secondsUntilImpact, float distanceScale, float volumeScale, float pitchScale)
        {
            AudioSource source = voice.Source;
            AudioClip clip = PickClip(definition);
            // База — из определения: SetModulation дальше меняет доли от неё.
            float baseVolume = Random.Range(definition.VolumeRange.x, definition.VolumeRange.y);
            float basePitch = Random.Range(definition.PitchRange.x, definition.PitchRange.y);
            float pitch = basePitch * pitchScale;

            source.clip = clip;
            source.outputAudioMixerGroup = _groups[definition.Channel];
            source.ignoreListenerPause = definition.Channel == SfxChannel.UI;
            source.volume = baseVolume * Mathf.Max(0f, volumeScale);
            source.pitch = Mathf.Max(0.01f, pitch);
            source.loop = definition.Loop;
            source.priority = definition.Priority;
            source.spatialBlend = spatial ? (definition.Spatial ? definition.SpatialBlend : 1f) : 0f;
            source.minDistance = definition.MinDistance * distanceScale;
            source.maxDistance = definition.MaxDistance * distanceScale;
            source.rolloffMode = definition.Rolloff;
            source.dopplerLevel = 0f;
            source.transform.position = spatial ? position : _root.position;

            voice.BaseVolume = baseVolume;
            voice.BasePitch = basePitch;
            voice.Definition = definition;
            voice.Id = id;
            voice.Spatial = spatial;
            voice.Follow = spatial ? follow : null;
            voice.HasFollow = voice.Follow != null;
            voice.Active = true;
            voice.Generation = _nextGeneration++;
            voice.StartedAt = Time.unscaledTime;
            voice.StartFrame = Time.frameCount;

            double dspTime = AudioSettings.dspTime;
            float offset = 0f;
            float delay = 0f;

            if (secondsUntilImpact >= 0f)
            {
                float clipOffset = definition.ImpactTime - secondsUntilImpact * source.pitch;
                if (clipOffset >= 0f)
                    offset = Mathf.Min(clipOffset, Mathf.Max(0f, clip.length - 0.01f));
                else
                    delay = -clipOffset / source.pitch;
            }
            else if (!definition.Loop)
            {
                offset = LeadInOf(clip);
            }

            if (delay > 0f)
            {
                source.PlayScheduled(dspTime + delay);
            }
            else
            {
                source.Play();
                source.time = offset;
            }

            voice.StartDspTime = dspTime + delay;
            voice.EndDspTime = definition.Loop
                ? double.MaxValue
                : dspTime + delay + (clip.length - offset) / source.pitch;
        }

        private float LeadInOf(AudioClip clip)
        {
            if (_leadIns.TryGetValue(clip, out float leadIn))
                return leadIn;

            leadIn = MeasureLeadIn(clip);
            _leadIns[clip] = leadIn;
            return leadIn;
        }

        private static float MeasureLeadIn(AudioClip clip)
        {
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad || clip.frequency <= 0 || clip.channels <= 0)
                return 0f;

            if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData())
                return 0f;

            int frames = Mathf.Min(clip.samples, Mathf.CeilToInt(MaxLeadInTrim * clip.frequency));
            int length = frames * clip.channels;
            if (length <= 0)
                return 0f;

            if (_leadInBuffer == null || _leadInBuffer.Length < length)
                _leadInBuffer = new float[length];

            if (!clip.GetData(new System.Span<float>(_leadInBuffer, 0, length), 0))
                return 0f;

            for (int i = 0; i < length; i++)
            {
                if (Mathf.Abs(_leadInBuffer[i]) >= LeadInSilenceThreshold)
                    return Mathf.Max(0f, (float)(i / clip.channels) / clip.frequency - LeadInBackoff);
            }

            return MaxLeadInTrim;
        }

        private AudioClip PickClip(SfxDefinition definition)
        {
            if (!definition.HasRecordedClips)
                return ProceduralSfx.Get(definition.Procedural);

            int count = definition.Clips.Length;
            int index = Random.Range(0, count);

            if (definition.AvoidRepeat && count > 1 && _lastClipIndex.TryGetValue(definition, out int last) && index == last)
                index = (index + 1 + Random.Range(0, count - 1)) % count;

            _lastClipIndex[definition] = index;
            return definition.Clips[index] != null ? definition.Clips[index] : FirstValidClip(definition);
        }

        private static AudioClip FirstValidClip(SfxDefinition definition)
        {
            foreach (AudioClip clip in definition.Clips)
            {
                if (clip != null)
                    return clip;
            }

            return null;
        }

        private void StopVoice(Voice voice, bool immediate)
        {
            float fade = voice.Definition != null ? voice.Definition.StopFadeDuration : 0f;
            FadeOutVoice(voice, immediate ? 0f : fade);
        }

        private void FadeOutVoice(Voice voice, float fade)
        {
            if (fade <= 0f || !voice.Source.isPlaying)
            {
                Release(voice);
                return;
            }

            if (voice.IsFading)
                return;

            int generation = voice.Generation;
            AudioSource source = voice.Source;

            voice.FadeTween = Tweens.Float(source.volume, 0f, fade, value => source.volume = value)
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
            voice.FadeTween?.Kill();
            voice.FadeTween = null;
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
            source.transform.SetParent(_root);
            source.playOnAwake = false;

            var voice = new Voice { Source = source };
            _voices.Add(voice);
            return voice;
        }

        private AudioMixerGroup FindGroup(string groupName)
        {
            if (_config.AudioMixer == null || string.IsNullOrEmpty(groupName))
                return null;

            foreach (AudioMixerGroup group in _config.AudioMixer.FindMatchingGroups(string.Empty))
            {
                if (group.name == groupName)
                    return group;
            }

            return null;
        }
    }
}
