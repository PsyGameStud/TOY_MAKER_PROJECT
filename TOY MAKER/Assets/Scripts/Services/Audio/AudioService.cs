using Core.DI.Dependency;
using Core.Services.Configurations.Audio;
using Core.Services.SceneLoader;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Core.Services.Audio
{
    /// <summary>
    /// Весь звук игры, управляемый данными из AudioConfig. Новый звук — запись в конфиге, а не новый код.
    /// <list type="bullet">
    /// <item>Музыка и эмбиент сцены включаются сами при смене активной сцены (AudioConfig.Scenes).</item>
    /// <item>Игровые моменты — <c>PlayCue(MusicCue.Victory)</c>; <c>PlayCue(MusicCue.Scene)</c> возвращает музыку сцены.</item>
    /// <item>Короткие звуки — <c>PlaySfx(SfxId.UI_Click)</c>, <c>PlaySfxAt(id, pos)</c>, <c>PlaySfxAttached(id, transform)</c>.</item>
    /// <item>Громкость — <c>Volume.Set(VolumeChannel.Music, 0.5f)</c>, сохраняется между запусками.</item>
    /// </list>
    /// Для особых случаев открыты сами плееры: <see cref="Music"/>, <see cref="Ambient"/>, <see cref="Sfx"/>.
    ///
    /// AudioListener сервис не навязывает: запасной слушатель включается, только если в сцене нет своего.
    /// </summary>
    public class AudioService : MonoBehaviour, IDependency, IInitializable
    {
        [Inject] private AudioConfig _config;

        private AudioListener _fallbackListener;
        private MusicPlaylist _scenePlaylist;
        private bool _sceneMusicPending;

        public MusicPlayer Music { get; private set; }
        public AmbientPlayer Ambient { get; private set; }
        public SfxPlayer Sfx { get; private set; }
        public VolumeSettings Volume { get; private set; }

        /// <summary>Музыка сцены ждёт <see cref="StartSceneMusic"/> (галочка WaitForStartRequest).</summary>
        public bool IsSceneMusicPending => _sceneMusicPending;

        public void Initialize()
        {
            Music = new MusicPlayer(_config, transform);
            Ambient = new AmbientPlayer(_config, transform);
            Sfx = new SfxPlayer(_config, transform);
            Volume = new VolumeSettings(_config);
            Volume.ApplyAll();

            _fallbackListener = gameObject.AddComponent<AudioListener>();
            UpdateFallbackListener();

            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            ApplySceneAudio(SceneManager.GetActiveScene());
        }

        // Значения, заданные микшеру до его первого кадра, он сбрасывает к снимку, поэтому громкость ставится ещё раз.
        private void Start() => Volume?.ApplyAll();

        private void Update() => Music?.Tick();

        private void LateUpdate() => Sfx?.Tick();

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            Music?.Dispose();
            Ambient?.Dispose();
            Sfx?.Dispose();
            Volume?.Save();
        }

        // ------------------------------ music ------------------------------

        /// <summary>Музыка игрового момента. Кью без записи в AudioConfig.CueMusic возвращает музыку сцены.</summary>
        public void PlayCue(MusicCue cue)
        {
            if (cue != MusicCue.Scene && _config.CueMusic.TryGetValue(cue, out MusicPlaylist playlist)
                                      && playlist != null && !playlist.IsEmpty)
            {
                Music.Play(playlist);
                return;
            }

            if (!_sceneMusicPending)
                Music.Play(_scenePlaylist);
        }

        /// <summary>Запустить музыку сцены, у которой стоит WaitForStartRequest (например, после нажатия «Играть»).</summary>
        public void StartSceneMusic()
        {
            if (!_sceneMusicPending)
                return;

            _sceneMusicPending = false;
            Music.Play(_scenePlaylist);
        }

        // ------------------------------ sfx ------------------------------

        public SfxHandle PlaySfx(SfxId id) => Sfx.Play(id);
        public SfxHandle PlaySfxAt(SfxId id, Vector3 position) => Sfx.PlayAt(id, position);
        public SfxHandle PlaySfxAttached(SfxId id, Transform target) => Sfx.PlayAttached(id, target);
        public void StopSfx(SfxHandle handle, bool immediate = false) => Sfx.Stop(handle, immediate);

        // ------------------------------ scenes ------------------------------

        private void OnActiveSceneChanged(Scene from, Scene to)
        {
            // Звуки, запущенные в кадре перехода (клик кнопки «Играть»), и интерфейс доигрывают.
            Sfx.StopAll(includeUi: false, keepStartedThisFrame: true);
            ApplySceneAudio(to);
        }

        private void ApplySceneAudio(Scene scene)
        {
            SceneAudio sceneAudio = scene.buildIndex >= 0
                                    && _config.Scenes.TryGetValue((SceneName)scene.buildIndex, out SceneAudio entry)
                ? entry
                : null;

            Ambient.Play(sceneAudio?.Ambient);
            _scenePlaylist = sceneAudio?.Music;

            if (sceneAudio != null && sceneAudio.WaitForStartRequest)
            {
                _sceneMusicPending = true;
                Music.Stop();
                return;
            }

            _sceneMusicPending = false;
            Music.Play(_scenePlaylist);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => UpdateFallbackListener();

        private void UpdateFallbackListener()
        {
            _fallbackListener.enabled = false;

            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                if (listener != _fallbackListener && listener.isActiveAndEnabled)
                    return;
            }

            _fallbackListener.enabled = true;
        }

        // ------------------------------ helpers for players ------------------------------

        internal static AudioSource CreateLoopSource(string sourceName, Transform parent, AudioMixerGroup group)
        {
            var source = new GameObject(sourceName).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.outputAudioMixerGroup = group;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.priority = 0;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
