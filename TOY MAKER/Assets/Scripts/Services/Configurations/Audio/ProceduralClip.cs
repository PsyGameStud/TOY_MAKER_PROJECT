namespace Core.Services.Configurations.Audio
{
    /// <summary>
    /// Звук-заглушка из кода (<see cref="ProceduralSfx"/>): играет, пока у <see cref="SfxDefinition"/> нет записанных клипов.
    /// </summary>
    public enum ProceduralClip
    {
        None = 0,
        Rustle,
        Scratch,
        Motor,
        Pick,
        Place,
        Crinkle,
        Crunch,
        Tap,
        BinThud,
        Bell,
        Ratchet,
        Whoosh,
        DoorCreak,
        PhoneRing,
        Pencil,
        ShredTear,
        FireCrackle,
        MotorCough,
        MetalThump,
        MotorStall,
        Stamp,
        AcceptClick,
        RadioStatic,
    }
}
