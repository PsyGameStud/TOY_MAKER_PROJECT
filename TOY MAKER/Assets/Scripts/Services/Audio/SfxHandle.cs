namespace Core.Services.Audio
{
    /// <summary>
    /// Ссылка на запущенный SFX: остановить, проверить, звучит ли, менять громкость и тон.
    /// Голос, отданный другому звуку, старый хэндл уже не трогает — это безопасно.
    /// </summary>
    public readonly struct SfxHandle
    {
        public static readonly SfxHandle Invalid = default;

        internal SfxHandle(int voiceIndex, int generation)
        {
            VoiceIndex = voiceIndex;
            Generation = generation;
        }

        internal int VoiceIndex { get; }
        internal int Generation { get; }

        public bool IsValid => Generation > 0;
    }
}
