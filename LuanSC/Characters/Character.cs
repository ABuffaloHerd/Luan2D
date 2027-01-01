using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Data.Definitions;
using LuanSC.Objects.Equipment;
using LuanSC.Objects.Weapons;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Characters;

/// <summary>
/// Defines a character and their class: who they are, their limits and what they've learned.
/// What they take into a fight is their Loadout.
/// </summary>
public partial class Character : IRegistered // must be serializable for save/load and custom characters. Color needs a converter, see TODO.txt
{
    /// <summary>
    /// Tells characters apart, see Party. IdDictionary fills it in for premade ones, a custom one needs its own.
    /// </summary>
    public string Id { get; set; }

    public string Name { get; init; } // maybe not init. 
    public UnitClass Class { get; init; }
    public UnitType UnitType { get; init; } = UnitType.HUMAN;
    public int Level { get; init; } = 1; // TODO: level system

    public char Glyph { get; init; } = '@';
    public Color Colour { get; init; } = Color.White;

    /// Stats at level 1
    public int BaseHp { get; init; } = 100;
    public int BaseMp { get; init; } = 100;
    public int BaseSp { get; init; } = 50;
    public int Def { get; init; }
    public int Res { get; init; }
    public int Speed { get; init; } = 100;

    /// Max HP, MP, SP based on level. TODO: level system, the formulas go here
    /// OD and GB fixed at 100
    public int MaxHp => BaseHp;
    public int MaxMp => BaseMp;
    public int MaxSp => BaseSp;

    /// <summary>
    /// Anything besides MP and SP, e.g. new(ResourceType.METAL) for an engineer. AMMO comes from the weapon.
    /// </summary>
    public List<ResourceDefinition> Resources { get; init; } = new();

    /// <summary>
    /// Per-turn limits on top of the defaults, e.g. [ActionType.SPELL] = 2 for two spells a turn.
    /// </summary>
    public Dictionary<ActionType, int> ActionLimits { get; init; } = new();

    /// Item equipment - varies between character definitions
    public int ArmourSlots { get; init; } = 1;
    public int AccessorySlots { get; init; } = 2;

    /// Spells - Variable spellbook size picked from a learned pool
    public int SpellSlots { get; init; } = 3; // not to be confused with dnd spell slots

    /// <summary>
    /// IDs of every skill, special and spell they know. Skills and specials are always available,
    /// spells have to be picked for the loadout.
    /// </summary>
    public List<string> Learned { get; init; } = new();

    public Loadout Loadout { get; init; } = new();

    public CharacterStats Stats { get; init; } = new(); // Cosmetic flavour stats

    /// <summary>
    /// Returns a unit definition for the level constructor. It has no position, the level adds it:
    ///   character.GetUnitDefinition() with { Position = new(5, 5) }
    /// </summary>
    /// <exception cref="ArgumentException">the loadout breaks a limit, e.g. a hand-written one with too much armour</exception>
    public UnitDefinition GetUnitDefinition()
    {
        CheckLoadout();

        return new UnitDefinition
        {
            Kind = UnitKind.PLAYER,
            UnitType = UnitType,
            UnitClass = Class,
            Name = Name,
            Glyph = Glyph,
            Colour = Colour,
            Hp = MaxHp,
            Def = Def,
            Res = Res,
            Speed = Speed,
            Resources = [new(ResourceType.MP) { Max = MaxMp }, new(ResourceType.SP) { Max = MaxSp }, .. Resources],
            ActionLimits = new(ActionLimits),
            Weapon = Loadout.Weapon ?? nameof(WeaponRegistry.Hands), // null would be the player default, a katana
            Gear = [.. Loadout.Armour, .. Loadout.Accessories],
            Spells = [.. Learned.Where(id => !NeedsSlot(IdDictionary.Spell(id))), .. Loadout.Spells],
            Items = Loadout.Items.Counts.Select(item => new ItemDefinition(item.Key, item.Value)).ToList(),
        };
    }

    // the methods in Character_Equipment.cs can't break these, a hand-written or edited loadout can.
    // classes are checked when the fight builds the unit
    private void CheckLoadout()
    {
        foreach (GearSlot slot in Enum.GetValues<GearSlot>())
        {
            (List<string> worn, int slots) = SlotsFor(slot);
            if (worn.Count > slots)
                throw new ArgumentException($"{Name} wears {worn.Count} {slot}, the limit is {slots}.");

            foreach (string id in worn)
            {
                if (IdDictionary.Gear(id).Slot != slot)
                    throw new ArgumentException($"{Name} has {id} in the wrong slot, {slot}.");
            }
        }

        if (Loadout.Spells.Count > SpellSlots)
            throw new ArgumentException($"{Name} has {Loadout.Spells.Count} spells, the limit is {SpellSlots}.");

        foreach (string id in Loadout.Spells)
        {
            if (!HasId(Learned, id)) throw new ArgumentException($"{Name} hasn't learned {id}.");
            if (!NeedsSlot(IdDictionary.Spell(id))) throw new ArgumentException($"{id} doesn't need a spell slot, take it out of {Name}'s spells.");
        }
    }
}
