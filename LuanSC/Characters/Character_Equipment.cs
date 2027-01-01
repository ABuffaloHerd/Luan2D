using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Data.Definitions;
using LuanSC.Data.Spells;
using LuanSC.Objects.Equipment;
using LuanSC.Objects.Weapons;

namespace LuanSC.Characters;

/// <summary>
/// Changing the loadout. Things come out of the stash and go back into it, so nothing is in two places.
/// The methods that return a string return why it didn't work, or null if it did. Nothing changes when it didn't.
/// </summary>
public partial class Character
{
    /// <summary>
    /// The weapon they had goes back in the stash.
    /// </summary>
    public string EquipWeapon(string id, Stash stash)
    {
        Weapon weapon = IdDictionary.Weapon(id);
        if (!Class.CanUse(weapon.UsableBy)) return WrongClass(weapon.Name, weapon.UsableBy);
        if (!stash.Weapons.Take(weapon.Id)) return NoneLeft(weapon.Name);

        UnequipWeapon(stash);
        Loadout.Weapon = weapon.Id;
        return null;
    }

    public void UnequipWeapon(Stash stash)
    {
        if (Loadout.Weapon is null) return;

        stash.Weapons.Add(Loadout.Weapon);
        Loadout.Weapon = null;
    }

    /// <summary>
    /// Needs a free slot of the right kind, it doesn't swap.
    /// </summary>
    public string EquipGear(string id, Stash stash)
    {
        Gear gear = IdDictionary.Gear(id);
        if (!Class.CanUse(gear.UsableBy)) return WrongClass(gear.Name, gear.UsableBy);

        (List<string> worn, int slots) = SlotsFor(gear.Slot);
        if (worn.Count >= slots) return $"{Name} has no free {gear.Slot} slot.";
        if (!stash.Gear.Take(gear.Id)) return NoneLeft(gear.Name);

        worn.Add(gear.Id);
        return null;
    }

    public void UnequipGear(string id, Stash stash)
    {
        Gear gear = IdDictionary.Gear(id);
        if (RemoveId(SlotsFor(gear.Slot).Worn, gear.Id))
            stash.Gear.Add(gear.Id);
    }

    /// <summary>
    /// Puts items in the bag. There's no limit.
    /// </summary>
    public string PackItem(string id, Stash stash, int count = 1)
    {
        if (!stash.Items.Take(id, count)) return NoneLeft(IdDictionary.Item(id).Name);

        Loadout.Items.Add(id, count);
        return null;
    }

    /// <returns>false if they don't have that many. Nothing moves in this case.</returns>
    public bool UnpackItem(string id, Stash stash, int count = 1)
    {
        if (!Loadout.Items.Take(id, count)) return false;

        stash.Items.Add(id, count);
        return true;
    }

    /// <summary>
    /// Puts a learned spell in one of the spell slots.
    /// </summary>
    public string PickSpell(string id)
    {
        ISpell spell = IdDictionary.Spell(id);
        if (!NeedsSlot(spell)) return $"{spell.Name} is always available.";
        if (!HasId(Learned, spell.Id)) return $"{Name} hasn't learned {spell.Name}.";
        if (HasId(Loadout.Spells, spell.Id)) return $"{spell.Name} is already picked.";
        if (Loadout.Spells.Count >= SpellSlots) return $"{Name} has no free spell slot.";

        Loadout.Spells.Add(spell.Id);
        return null;
    }

    public void DropSpell(string id) => RemoveId(Loadout.Spells, id);

    /// <summary>
    /// Adds a skill, special or spell to the learned pool.
    /// </summary>
    public string Learn(string id)
    {
        ISpell spell = IdDictionary.Spell(id);
        if (!Class.CanUse(spell.UsableBy)) return WrongClass(spell.Name, spell.UsableBy);
        if (HasId(Learned, spell.Id)) return $"{Name} already knows {spell.Name}.";

        Learned.Add(spell.Id);
        return null;
    }

    // skills and specials are always available
    private static bool NeedsSlot(ISpell spell) => spell.Type == ActionType.SPELL;

    private (List<string> Worn, int Slots) SlotsFor(GearSlot slot) => slot switch
    {
        GearSlot.ARMOUR => (Loadout.Armour, ArmourSlots),
        GearSlot.ACCESSORY => (Loadout.Accessories, AccessorySlots),
        _ => throw new ArgumentException($"Unknown gear slot {slot}")
    };

    private string WrongClass(string thing, UnitClass usableBy) => $"{Name} ({Class}) can't use {thing}, it's for {usableBy}.";
    private static string NoneLeft(string thing) => $"Not enough in the stash: {thing}.";

    // IDs ignore case
    private static bool HasId(List<string> ids, string id) => ids.Contains(id, StringComparer.OrdinalIgnoreCase);

    private static bool RemoveId(List<string> ids, string id)
    {
        int index = ids.FindIndex(other => string.Equals(other, id, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return false;

        ids.RemoveAt(index);
        return true;
    }
}
