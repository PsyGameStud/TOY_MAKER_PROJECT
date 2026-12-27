using System;
using System.Collections.Generic;
using Core.Foundation.Collections;
using Core.DI;
using UnityEngine;
using UnityEngine.Audio;

namespace Core.Services.Configurations.Audio
{
    [CreateAssetMenu(menuName = "Create Config / Audio Config", fileName = "AudioConfig")]
    public class AudioConfig : Config
    {
        [Tooltip("Группы Master, Music, SFX, Ambient (и UI, если есть) и открытые параметры громкости — имена в AudioMixerNames.")]
        public AudioMixer AudioMixer;
        [Tooltip("Насколько музыка тише эффектов, дБ. Применяется поверх ползунка громкости музыки.")]
        [Range(-20f, 0f)] public float MusicMixOffsetDb = -4f;

        [Space(10)]
        public List<Sound> MusicSounds = new();
        public List<Sound> AmbientSounds = new();

        [Space(10)]
        [Tooltip("Все звуки игры по SfxId. Один SfxDefinition можно назначить нескольким ID — так делаются псевдонимы.")]
        public SerializableDictionary<SfxId, SfxDefinition> Sfx = new();
        public int SfxPoolSize = 16;
        [Tooltip("Потолок пула. Реально не больше числа голосов Unity минус 4: музыке и эмбиенту голос нужен всегда.")]
        public int SfxMaxPoolSize = 28;
        [Tooltip("Множитель дальности для звуков товарищей по сети: их слышно ближе, чем свои.")]
        [Range(0.1f, 1f)] public float RemotePlayerDistanceScale = 0.6f;
    }

    [Serializable]
    public struct Sound
    {
        public string NameSound;
        public AudioClip Clip;
    }
}
