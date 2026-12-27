using UnityEngine;

namespace Core.Services.Configurations.Audio
{
    public enum SfxChannel
    {
        World = 0,
        /// <summary>Интерфейс: слышен и на паузе.</summary>
        UI = 1,
        Ambient = 2
    }

    /// <summary>
    /// Один звук игры: клипы, громкость, высота, 3D, лимиты. Пока записанных клипов нет, играет заглушка из кода (<see cref="Procedural"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "Create Config / Audio / Sfx Definition", fileName = "SFX_")]
    public class SfxDefinition : ScriptableObject
    {
        [Tooltip("Случайный клип на каждое воспроизведение.")]
        public AudioClip[] Clips;
        [Tooltip("Звук из кода, пока Clips пуст.")]
        public ProceduralClip Procedural;
        public bool AvoidRepeat = true;
        public SfxChannel Channel = SfxChannel.World;

        [Space(10)]
        public Vector2 VolumeRange = new(1f, 1f);
        public Vector2 PitchRange = new(1f, 1f);
        public bool Loop;
        [Tooltip("Затухание при остановке по хэндлу.")]
        public float StopFadeDuration = 0.1f;

        [Space(10)]
        [Tooltip("3D-звук в мире. PlaySfx без позиции всегда играет в 2D.")]
        public bool Spatial = true;
        [Tooltip("Насколько 3D (1 — целиком в мире, меньше — слышно и вдали, но с направлением).")]
        [Range(0f, 1f)] public float SpatialBlend = 1f;
        public float MinDistance = 2f;
        public float MaxDistance = 40f;
        public AudioRolloffMode Rolloff = AudioRolloffMode.Logarithmic;

        [Space(10)]
        [Tooltip("Сколько копий звука может звучать одновременно. 0 — без лимита. Сверх лимита вытесняется самая старая.")]
        public int MaxInstances = 4;
        [Tooltip("Минимальная пауза между запусками, сек. Запуски чаще отбрасываются.")]
        public float MinInterval = 0.03f;
        [Tooltip("Как у AudioSource: 0 — важнее всего, 256 — наименее важно.")]
        [Range(0, 256)] public int Priority = 128;

        [Space(10)]
        [Tooltip("Момент удара внутри клипа, сек. Используется в PlaySfxAligned.")]
        public float ImpactTime;

        [Space(10)]
        [Tooltip("Звук можно переслать товарищам по сети (PlaySfx…Networked). Без галочки чужие такие сообщения отбрасываются.")]
        public bool AllowRelay;

        public bool HasRecordedClips
        {
            get
            {
                if (Clips == null)
                    return false;
                foreach (AudioClip clip in Clips)
                    if (clip != null)
                        return true;
                return false;
            }
        }

        /// <summary>Есть что играть: записанный клип или заглушка из кода.</summary>
        public bool HasClips => HasRecordedClips || Procedural != ProceduralClip.None;
    }
}
