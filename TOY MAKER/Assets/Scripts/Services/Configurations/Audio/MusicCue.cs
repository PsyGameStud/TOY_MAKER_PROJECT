namespace Core.Services.Configurations.Audio
{
    /// <summary>
    /// Моменты игры со своей музыкой поверх музыки сцены: AudioService.PlayCue(MusicCue.Victory).
    /// Список проекта — дополняйте. Кью без записи в AudioConfig.CueMusic возвращает музыку сцены.
    /// Значения хранятся в ассетах: числа у существующих не меняйте.
    /// </summary>
    public enum MusicCue
    {
        Scene = 0,
        Pause = 1,
        Victory = 2,
        Defeat = 3,
    }
}
