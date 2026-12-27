using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Services.Configurations.Audio
{
    public enum MusicOrder
    {
        Sequential = 0,
        Shuffle = 1
    }

    /// <summary>
    /// Треки, которые сменяют друг друга. Один трек — играет по кругу.
    /// Shuffle — каждый трек раз за круг, новый круг не начинается с только что сыгранного.
    /// </summary>
    [Serializable]
    public class MusicPlaylist
    {
        public List<AudioClip> Clips = new();
        public MusicOrder Order = MusicOrder.Sequential;

        public bool IsEmpty
        {
            get
            {
                if (Clips == null)
                    return true;

                foreach (AudioClip clip in Clips)
                {
                    if (clip != null)
                        return false;
                }

                return true;
            }
        }
    }
}
