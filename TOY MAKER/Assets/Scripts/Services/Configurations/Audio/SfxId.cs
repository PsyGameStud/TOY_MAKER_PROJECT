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
        UI_Coins = 105,
        UI_Door = 106,

        // Мастерская — 200
        Craft_Grab = 200,
        Craft_Drop = 201,
        Craft_Cut = 202,
        Craft_CutDone = 203,
        Craft_Punch = 204,
        Craft_Stitch = 205,
        Craft_ThreadPull = 206,
        Craft_SeamClosed = 207,
        Craft_Unpick = 208,
        Craft_Attach = 209,
        Craft_Dye = 210,
        Craft_Accessory = 211,
        Craft_Stamp = 212,
        Craft_Finished = 213,

        // Фон — 300
        Ambient_Fire = 300,
    }
}
