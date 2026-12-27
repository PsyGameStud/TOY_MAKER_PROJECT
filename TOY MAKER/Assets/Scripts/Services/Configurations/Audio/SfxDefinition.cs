using UnityEngine;

namespace Core.Services.Configurations.Audio
{
    public enum SfxChannel
    {
        /// <summary>Звуки мира — группа SFX.</summary>
        World = 0,

        /// <summary>Интерфейс — группа UI (если её нет в микшере — SFX). Не глушится при смене сцены.</summary>
        UI = 1,

        /// <summary>Точечный фон (ручей, костёр) — группа Ambient.</summary>
        Ambient = 2
    }

    /// <summary>
    /// Как звучит один SFX. Ассет назначается id в AudioConfig.Sfx; один ассет можно назначить
    /// нескольким id — так делаются псевдонимы.
    /// </summary>
    [CreateAssetMenu(menuName = "Create Config / Audio / Sfx Definition", fileName = "SFX_")]
    public class SfxDefinition : ScriptableObject
    {
        [Tooltip("Случайный клип на каждое воспроизведение.")]
        public AudioClip[] Clips;
        [Tooltip("Не повторять один клип два раза подряд.")]
        public bool AvoidRepeat = true;
        public SfxChannel Channel = SfxChannel.World;

        [Space(10)]
        [Tooltip("Случайная громкость в пределах (x…y).")]
        public Vector2 VolumeRange = new(1f, 1f);
        [Tooltip("Случайная высота тона в пределах (x…y).")]
        public Vector2 PitchRange = new(1f, 1f);
        [Tooltip("Зациклен: звучит, пока его не остановят по хэндлу.")]
        public bool Loop;
        [Tooltip("Затухание при остановке по хэндлу, сек.")]
        public float StopFadeDuration = 0.1f;

        [Space(10)]
        [Tooltip("3D-звук в мире. PlaySfx без позиции всегда играет в 2D.")]
        public bool Spatial = true;
        public float MinDistance = 2f;
        public float MaxDistance = 40f;
        public AudioRolloffMode Rolloff = AudioRolloffMode.Linear;

        [Space(10)]
        [Tooltip("Сколько копий звука может звучать одновременно. 0 — без лимита. Сверх лимита вытесняется самая старая.")]
        public int MaxInstances = 4;
        [Tooltip("Минимальная пауза между запусками, сек. Запуски чаще отбрасываются.")]
        public float MinInterval = 0.03f;
        [Tooltip("Как у AudioSource: 0 — важнее всего, 256 — наименее важно. Когда голоса кончились, звук вытесняет менее важный.")]
        [Range(0, 256)] public int Priority = 128;

        public bool HasClips
        {
            get
            {
                if (Clips == null)
                    return false;

                foreach (AudioClip clip in Clips)
                {
                    if (clip != null)
                        return true;
                }

                return false;
            }
        }
    }
}
