using LuanSC.Data;
using LuanSC.Data.Components.Effects;
using LuanSC.Data.Definitions;

namespace LuanSC.Objects.Equipment;

public enum GearSlot
{
    ARMOUR,
    ACCESSORY
}

/// <summary>
/// Something a character wears: armour or an accessory. Its effects are on the wearer for the whole fight.
/// Unlike an Item it takes a slot, can't be used, and can be limited to classes. Build them in GearRegistry.
/// </summary>
public class Gear : IRegistered
{
    public string Id { get; set; }
    public string Name { get; init; }
    public string Description { get; init; }
    public string Manufacturer { get; init; } = "Found lying by the side of the road";
    public GearSlot Slot { get; init; }

    public char Glyph { get; init; } = (char)0;

    /// <summary>
    /// The classes that can wear it. NONE is everyone. See UnitClassRules.
    /// </summary>
    public UnitClass UsableBy { get; init; } = UnitClass.NONE;

    /// <summary>
    /// Makes the effects the wearer gets. Same rules as Item.Held: use a duration of -1, and they must be Stackable.
    /// </summary>
    public List<Func<IEffect>> Effects { get; init; } = new();

    public Gear(string name, string description, GearSlot slot)
    {
        Name = name;
        Description = description;
        Slot = slot;
    }
}
