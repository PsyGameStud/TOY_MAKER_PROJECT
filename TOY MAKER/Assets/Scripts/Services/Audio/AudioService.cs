using System;
using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Core.DI.Dependency;
using Cysharp.Threading.Tasks;
using Core.Foundation.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Services.Audio
{
    /// <summary>
    /// Звук игры. Эффекты — по <see cref="SfxId"/> через пул голосов (<see cref="SfxPlayer"/>): настройки каждого звука —
    /// <see cref="SfxDefinition"/> в <see cref="AudioConfig.Sfx"/>. Длинные петли (моторы, скрежет) — <see cref="SfxLoop"/>.
    /// По сети: <c>…Networked</c> играет у себя и просит переслать товарищам (<see cref="RelayRequested"/>, подписывается сетевой код);
    /// пришедшее — <see cref="PlayReceived"/>, звучит у фигуры товарища и ближе (<see cref="AudioConfig.RemotePlayerDistanceScale"/>).
    /// Музыка и эмбиент — по имени из списков конфига, с плавной сменой. Громкость — в децибелах по параметрам микшера.
    /// Если в сцене нет своего AudioListener, включается запасной на самом сервисе — иначе звука не было бы совсем.
    /// </summary>
    public class AudioService : MonoBehaviour, IDependency, IInitializable, IDisposable
    {
        private const float CROSSFADE_DURATION = 2f;

        [Inject] private AudioConfig _config;

        private AudioSource _musicSource;
        private AudioSource _ambientSource;
        private SfxPlayer _sfx;
        private Transform _listener;
        private AudioListener _fallbackListener;
        private readonly Dictionary<string, float> _volumes = new();

        public SfxPlayer Sfx => _sfx;
        public AudioSource MusicSource => _musicSource;
        public AudioSource AmbientSource => _ambientSource;
        public float RemotePlayerDistanceScale => _config.RemotePlayerDistanceScale;

        /// <summary>
        /// Звук нужно переслать товарищам: id, привязан ли к игроку (иначе — точка в мире), точка, громкость и высота.
        /// Подписывается сетевой код сцены.
        /// </summary>
        public event Action<SfxId, bool, Vector3, float, float> RelayRequested;

        public void Initialize()
        {
            _musicSource = CreateLoopSource("MusicSource", AudioMixerNames.MusicGroup);
            _ambientSource = CreateLoopSource("AmbientSource", AudioMixerNames.AmbientGroup);
            _sfx = new SfxPlayer(_config, transform, FindListener);
            _fallbackListener = gameObject.AddComponent<AudioListener>();
            UpdateFallbackListener();
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        public void Dispose()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            _sfx?.Dispose();
        }

        private void Start()
        {
            foreach (KeyValuePair<string, float> volume in _volumes)
                ApplyVolume(volume.Key, volume.Value);
        }

        private void LateUpdate() => _sfx?.Tick();

        /// <summary>Сцена сменилась: звуки мира прошлой сцены обрываются (интерфейс доигрывает).</summary>
        private void OnActiveSceneChanged(Scene from, Scene to)
        {
            _listener = null;
            _sfx.StopAll(includeUi: false, keepStartedThisFrame: true);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => UpdateFallbackListener();

        /// <summary>Запасной слушатель работает, только пока в загруженных сценах нет своего.</summary>
        private void UpdateFallbackListener()
        {
            _listener = null;
            _fallbackListener.enabled = false;
            _fallbackListener.enabled = FindListener() == null;
            _listener = null;
        }

        /// <summary>Слушатель (обычно у камеры сцены): по нему отбрасываются звуки, которых всё равно не слышно.</summary>
        private Transform FindListener()
        {
            if (_listener != null && _listener.gameObject.activeInHierarchy)
                return _listener;

            _listener = null;
            foreach (AudioListener listener in FindObjectsByType<AudioListener>())
            {
                if (!listener.isActiveAndEnabled)
                    continue;

                _listener = listener.transform;
                break;
            }

            return _listener;
        }

        private AudioSource CreateLoopSource(string sourceName, string mixerGroup)
        {
            AudioSource source = new GameObject(sourceName).AddComponent<AudioSource>();
            source.transform.SetParent(transform);
            AudioMixerGroupOrNull(mixerGroup, source);
            source.loop = true;
            source.playOnAwake = false;
            source.priority = 0;
            source.spatialBlend = 0f;
            return source;
        }

        /// <summary>Источник музыки в мире (радио): объёмный, в группе музыки — громкость ведёт её ползунок.</summary>
        public AudioSource CreateMusicSource(Transform parent)
        {
            AudioSource source = CreateLoopSource("WorldMusicSource", AudioMixerNames.MusicGroup);
            source.transform.SetParent(parent, false);
            source.loop = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            return source;
        }

        private void AudioMixerGroupOrNull(string groupName, AudioSource source)
        {
            if (_config.AudioMixer == null)
                return;
            UnityEngine.Audio.AudioMixerGroup[] groups = _config.AudioMixer.FindMatchingGroups(groupName);
            if (groups.Length > 0)
                source.outputAudioMixerGroup = groups[0];
        }

        // --------------------------------------------------------------------
        #region Sfx

        /// <summary>Звук «у себя в голове» (2D): интерфейс, свои руки, записки.</summary>
        public SfxHandle PlaySfx(SfxId id, float volumeScale = 1f, float pitchScale = 1f)
            => _sfx.Play(id, false, Vector3.zero, null, volumeScale: volumeScale, pitchScale: pitchScale);

        /// <summary>Звук в точке мира.</summary>
        public SfxHandle PlaySfxAt(SfxId id, Vector3 position, float volumeScale = 1f, float pitchScale = 1f, float distanceScale = 1f)
            => _sfx.Play(id, true, position, null, distanceScale: distanceScale, volumeScale: volumeScale, pitchScale: pitchScale);

        /// <summary>Звук, который едет за предметом (люлька, шредер, товарищ).</summary>
        public SfxHandle PlaySfxAttached(SfxId id, Transform target, float volumeScale = 1f, float pitchScale = 1f, float distanceScale = 1f)
        {
            if (target == null)
                return SfxHandle.Invalid;
            return _sfx.Play(id, true, target.position, target, distanceScale: distanceScale, volumeScale: volumeScale, pitchScale: pitchScale);
        }

        /// <summary>Звук с ударом, который должен совпасть с событием через <paramref name="secondsUntilImpact"/> с.</summary>
        public SfxHandle PlaySfxAligned(SfxId id, Vector3 position, float secondsUntilImpact)
            => _sfx.Play(id, true, position, null, Mathf.Max(0f, secondsUntilImpact));

        /// <summary>Свой звук (2D у себя), который товарищи услышат у моей фигуры.</summary>
        public SfxHandle PlaySfxNetworked(SfxId id, float volumeScale = 1f, float pitchScale = 1f)
        {
            Relay(id, true, Vector3.zero, volumeScale, pitchScale);
            return _sfx.Play(id, false, Vector3.zero, null, origin: SfxOrigin.Sent, volumeScale: volumeScale, pitchScale: pitchScale);
        }

        /// <summary>Звук в точке мира — у себя и у товарищей.</summary>
        public SfxHandle PlaySfxAtNetworked(SfxId id, Vector3 position, float volumeScale = 1f, float pitchScale = 1f)
        {
            Relay(id, false, position, volumeScale, pitchScale);
            return _sfx.Play(id, true, position, null, origin: SfxOrigin.Sent, volumeScale: volumeScale, pitchScale: pitchScale);
        }

        private void Relay(SfxId id, bool attached, Vector3 position, float volumeScale, float pitchScale)
        {
            if (RelayRequested != null && AllowsRelay(id))
                RelayRequested.Invoke(id, attached, position, volumeScale, pitchScale);
        }

        /// <summary>Звук разрешено пересылать по сети (<see cref="SfxDefinition.AllowRelay"/>).</summary>
        public bool AllowsRelay(SfxId id) =>
            _config.Sfx != null && _config.Sfx.TryGetValue(id, out SfxDefinition definition) && definition != null && definition.AllowRelay;

        /// <summary>Звук товарища, пришедший по сети: у его фигуры (<paramref name="mate"/>) или в точке. Неразрешённые отбрасываются.</summary>
        public SfxHandle PlayReceived(SfxId id, Transform mate, Vector3 position, float volumeScale = 1f, float pitchScale = 1f)
        {
            if (!AllowsRelay(id))
                return SfxHandle.Invalid;
            float scale = _config.RemotePlayerDistanceScale;
            return mate != null
                ? _sfx.Play(id, true, mate.position, mate, origin: SfxOrigin.Received, distanceScale: scale, volumeScale: volumeScale, pitchScale: pitchScale)
                : _sfx.Play(id, true, position, null, origin: SfxOrigin.Received, distanceScale: scale, volumeScale: volumeScale, pitchScale: pitchScale);
        }

        public bool IsSfxPlaying(SfxHandle handle) => _sfx.IsPlaying(handle);

        /// <summary>Громкость и высота звучащего звука — доли от тех, с которыми он начался.</summary>
        public void SetSfxModulation(SfxHandle handle, float volumeScale, float pitchScale)
            => _sfx.SetModulation(handle, volumeScale, pitchScale);

        public void StopSfx(SfxHandle handle, bool immediate = false) => _sfx.Stop(handle, immediate);

        public void StopAllSfx(bool includeUi = true) => _sfx.StopAll(includeUi);

        #endregion

        // --------------------------------------------------------------------
        #region Music and ambient

        public async UniTask PlayMusic(string musicName) => await Crossfade(_musicSource, _config.MusicSounds, musicName);

        public async UniTask PlayAmbient(string ambientName) => await Crossfade(_ambientSource, _config.AmbientSounds, ambientName);

        private async UniTask Crossfade(AudioSource source, List<Sound> sounds, string soundName)
        {
            if (source.isPlaying)
                await Fade(source, 0f);

            // Сервис могли уничтожить во время затухания (выход из игры).
            if (this == null)
                return;

            source.Stop();

            Sound sound = sounds != null ? sounds.Find(x => x.NameSound == soundName) : default;
            if (sound.Clip == null)
            {
                Debug.LogWarning($"[AudioService] No clip named '{soundName}'.");
                return;
            }
            source.clip = sound.Clip;
            source.volume = 0f;
            source.Play();
            await Fade(source, 1f);
        }

        private static UniTask Fade(AudioSource source, float target) =>
            Tweens.Float(source.volume, target, CROSSFADE_DURATION, value => source.volume = value)
                .SetIgnoreTimeScale()
                .SetLink(source)
                .AsUniTask();

        #endregion

        // --------------------------------------------------------------------
        #region Volume

        public void MainVolume(float volume) => ChangeVolume(AudioMixerNames.MasterVolume, volume);
        public void MusicVolume(float volume) => ChangeVolume(AudioMixerNames.MusicVolume, volume);
        public void AmbientVolume(float volume) => ChangeVolume(AudioMixerNames.AmbientVolume, volume);
        public void SfxVolume(float volume) => ChangeVolume(AudioMixerNames.SfxVolume, volume);

        private void ChangeVolume(string parameter, float volume)
        {
            _volumes[parameter] = volume;
            ApplyVolume(parameter, volume);
        }

        /// <summary>Ползунок 0..1 → децибелы (громкость на слух линейна по логарифму); музыка — на <see cref="AudioConfig.MusicMixOffsetDb"/> тише.</summary>
        private void ApplyVolume(string parameter, float volume)
        {
            if (_config.AudioMixer == null)
                return;
            float offset = parameter == AudioMixerNames.MusicVolume ? _config.MusicMixOffsetDb : 0f;
            float decibels = volume > 0.0001f
                ? Mathf.Max(AudioMixerNames.MutedVolumeDb, 20f * Mathf.Log10(volume) + offset)
                : AudioMixerNames.MutedVolumeDb;
            if (!_config.AudioMixer.SetFloat(parameter, decibels))
                Debug.LogWarning($"[AudioService] AudioMixer has no exposed parameter '{parameter}'.");
        }

        #endregion
    }
}
