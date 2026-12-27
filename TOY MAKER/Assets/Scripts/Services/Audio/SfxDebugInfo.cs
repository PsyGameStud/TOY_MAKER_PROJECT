using Core.Services.Configurations.Audio;
using UnityEngine;

namespace Core.Services.Audio
{
    public enum SfxOrigin : byte
    {
        Local = 0,
        Sent = 1,
        Received = 2
    }

    public enum SfxTriggerResult : byte
    {
        Played = 0,
        Missing = 1,
        Throttled = 2,
        OutOfRange = 3,
        NoVoice = 4
    }

    public readonly struct SfxTriggerRecord
    {
        public readonly float Time;
        public readonly int Frame;
        public readonly SfxId Id;
        public readonly SfxOrigin Origin;
        public readonly SfxTriggerResult Result;
        public readonly bool Positioned;
        public readonly Vector3 Position;
        public readonly SfxId EvictedId;

        public SfxTriggerRecord(float time, int frame, SfxId id, SfxOrigin origin, SfxTriggerResult result,
            bool positioned, Vector3 position, SfxId evictedId)
        {
            Time = time;
            Frame = frame;
            Id = id;
            Origin = origin;
            Result = result;
            Positioned = positioned;
            Position = position;
            EvictedId = evictedId;
        }
    }

    public readonly struct SfxVoiceInfo
    {
        public readonly SfxHandle Handle;
        public readonly SfxId Id;
        public readonly SfxDefinition Definition;
        public readonly AudioClip Clip;
        public readonly bool Spatial;
        public readonly Vector3 Position;
        public readonly float StartedAt;
        public readonly float PlaybackTime;
        public readonly bool Scheduled;
        public readonly bool Fading;
        public readonly bool Following;
        public readonly float Volume;
        public readonly float Pitch;

        public SfxVoiceInfo(SfxHandle handle, SfxId id, SfxDefinition definition, AudioClip clip, bool spatial,
            Vector3 position, float startedAt, float playbackTime, bool scheduled, bool fading, bool following,
            float volume, float pitch)
        {
            Handle = handle;
            Id = id;
            Definition = definition;
            Clip = clip;
            Spatial = spatial;
            Position = position;
            StartedAt = startedAt;
            PlaybackTime = playbackTime;
            Scheduled = scheduled;
            Fading = fading;
            Following = following;
            Volume = volume;
            Pitch = pitch;
        }
    }
}
