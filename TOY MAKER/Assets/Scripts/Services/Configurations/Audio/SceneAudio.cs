using System;
using UnityEngine;

namespace Core.Services.Configurations.Audio
{
    /// <summary>Музыка и эмбиент сцены: включаются сами, когда сцена становится активной.</summary>
    [Serializable]
    public class SceneAudio
    {
        [Tooltip("Плейлист сцены. Пусто — музыка затухает. Трек, который уже играет и есть в плейлисте, не перезапускается.")]
        public MusicPlaylist Music = new();

        [Tooltip("Музыка не стартует сама, а ждёт AudioService.StartSceneMusic(). До этого — тишина.")]
        public bool WaitForStartRequest;

        [Tooltip("Эмбиент сцены. Пусто — эмбиент затухает.")]
        public AudioClip Ambient;
    }
}
