namespace Core.Services.Configurations.Audio
{
    /// <summary>
    /// Идентификаторы коротких звуков. Это список проекта: новый звук — новая строка здесь
    /// и запись «id → SfxDefinition» в AudioConfig.Sfx. Больше ничего менять не нужно.
    ///
    /// Значения явные и сгруппированы сотнями: они хранятся в ассетах, поэтому
    /// переставлять строки можно, а менять числа у существующих — нельзя.
    /// </summary>
    public enum SfxId : ushort
    {
        None = 0,

        // UI — 100
        UI_Click = 100,
        UI_Select = 101,
        UI_Window_Open = 102,
        UI_Window_Close = 103,
        UI_Error = 104,

        // Gameplay — 200+ (добавляйте свои группы)
    }
}
