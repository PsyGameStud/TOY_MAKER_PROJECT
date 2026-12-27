using Core.DI;
using Core.Foundation.Collections;
using Core.Services.SceneLoader;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

namespace Core.Services.Configurations.Audio
{
    /// <summary>
    /// Весь звук проекта в одном месте:
    /// <list type="bullet">
    /// <item><b>Scenes</b> — музыка и эмбиент каждой сцены, включаются сами;</item>
    /// <item><b>CueMusic</b> — музыка игровых моментов (победа, пауза) поверх музыки сцены;</item>
    /// <item><b>Sfx</b> — короткие звуки по id: <c>_audio.PlaySfx(SfxId.UI_Click)</c>.</item>
    /// </list>
    /// Новый звук не требует нового кода: строка в enum (SfxId / MusicCue) и запись здесь.
    /// </summary>
    [CreateAssetMenu(menuName = "Create Config / Audio Config", fileName = "AudioConfig")]
    public class AudioConfig : Config
    {
        [Header("Mixer")]
        [SerializeField, FormerlySerializedAs("AudioMixer")] private AudioMixer _mixer;
        [SerializeField] private AudioMixerGroup _musicGroup;
        [SerializeField] private AudioMixerGroup _ambientGroup;
        [SerializeField] private AudioMixerGroup _sfxGroup;
        [Tooltip("Группа звуков интерфейса. Пусто — интерфейс идёт в группу SFX.")]
        [SerializeField] private AudioMixerGroup _uiGroup;

        [Tooltip("Имена выставленных (Exposed) параметров громкости в микшере.")]
        [SerializeField] private string _masterVolumeParameter = "mixerMasterVolume";
        [SerializeField] private string _musicVolumeParameter = "audioMusicVolume";
        [SerializeField] private string _ambientVolumeParameter = "audioAmbientVolume";
        [SerializeField] private string _sfxVolumeParameter = "audioSFXVolume";
        [Tooltip("Насколько музыка тише эффектов, дБ. Применяется поверх ползунка громкости музыки.")]
        [SerializeField, Range(-20f, 0f)] private float _musicMixOffsetDb = -4f;

        [Header("Music & Ambient")]
        [Tooltip("Музыка, «ждать старта» и эмбиент по сценам. Сцена без записи — музыка и эмбиент затухают.")]
        [SerializeField] private SerializableDictionary<SceneName, SceneAudio> _scenes = new();
        [Tooltip("Плейлист игрового момента. Кью без записи возвращает музыку сцены.")]
        [SerializeField] private SerializableDictionary<MusicCue, MusicPlaylist> _cueMusic = new();

        [Tooltip("Затухание старого трека или эмбиента при смене, сек.")]
        [SerializeField, Min(0f)] private float _fadeOutDuration = 1.5f;
        [Tooltip("Нарастание нового трека или эмбиента, сек.")]
        [SerializeField, Min(0f)] private float _fadeInDuration = 2f;
        [Tooltip("Нарастание следующего трека плейлиста, когда предыдущий доиграл сам, сек.")]
        [SerializeField, Min(0f)] private float _playlistNextTrackFadeIn = 0.25f;

        [Header("SFX")]
        [Tooltip("Один SfxDefinition можно назначить нескольким id — так делаются псевдонимы.")]
        [SerializeField] private SerializableDictionary<SfxId, SfxDefinition> _sfx = new();
        [Tooltip("Сколько источников SFX создаётся сразу.")]
        [SerializeField, Min(1)] private int _sfxPoolSize = 16;
        [Tooltip("Потолок пула. Реально не больше числа голосов Unity минус 4: музыке и эмбиенту голос нужен всегда.")]
        [SerializeField, Min(1)] private int _sfxMaxPoolSize = 28;

        public AudioMixer Mixer => _mixer;
        public AudioMixerGroup MusicGroup => _musicGroup;
        public AudioMixerGroup AmbientGroup => _ambientGroup;
        public AudioMixerGroup SfxGroup => _sfxGroup;
        public AudioMixerGroup UiGroup => _uiGroup != null ? _uiGroup : _sfxGroup;

        public string MasterVolumeParameter => _masterVolumeParameter;
        public string MusicVolumeParameter => _musicVolumeParameter;
        public string AmbientVolumeParameter => _ambientVolumeParameter;
        public string SfxVolumeParameter => _sfxVolumeParameter;
        public float MusicMixOffsetDb => _musicMixOffsetDb;

        public SerializableDictionary<SceneName, SceneAudio> Scenes => _scenes;
        public SerializableDictionary<MusicCue, MusicPlaylist> CueMusic => _cueMusic;
        public float FadeOutDuration => _fadeOutDuration;
        public float FadeInDuration => _fadeInDuration;
        public float PlaylistNextTrackFadeIn => _playlistNextTrackFadeIn;

        public SerializableDictionary<SfxId, SfxDefinition> Sfx => _sfx;
        public int SfxPoolSize => _sfxPoolSize;
        public int SfxMaxPoolSize => _sfxMaxPoolSize;

        public AudioMixerGroup GroupFor(SfxChannel channel) => channel switch
        {
            SfxChannel.UI => UiGroup,
            SfxChannel.Ambient => _ambientGroup,
            _ => _sfxGroup
        };
    }
}
