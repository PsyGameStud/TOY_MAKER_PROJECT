namespace Core.Services.Audio
{
    /// <summary>Ссылка на звучащий звук пула: остановить, поменять громкость и высоту. Устаревает, когда голос занят другим звуком.</summary>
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
