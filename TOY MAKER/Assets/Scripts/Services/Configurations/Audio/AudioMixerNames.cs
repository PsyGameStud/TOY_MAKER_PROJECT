namespace Core.Services.Configurations.Audio
{
    /// <summary>Имена групп и открытых параметров громкости в микшере (<c>Data/Audio/Mixer</c>).</summary>
    public static class AudioMixerNames
    {
        public const string MasterVolume = "mixerMasterVolume";
        public const string MusicVolume = "audioMusicVolume";
        public const string AmbientVolume = "audioAmbientVolume";
        public const string SfxVolume = "audioSFXVolume";

        public const string MusicGroup = "Music";
        public const string AmbientGroup = "Ambient";
        public const string SfxGroup = "SFX";
        public const string UiGroup = "UI";

        public const float MutedVolumeDb = -80f;

        public static string GroupFor(SfxChannel channel) => channel switch
        {
            SfxChannel.UI => UiGroup,
            SfxChannel.Ambient => AmbientGroup,
            _ => SfxGroup
        };
    }
}
