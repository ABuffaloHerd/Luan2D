using LuanSC.Data.Definitions;
using LuanSC.Data.Spells;
using LuanSC.Objects.Equipment;
using LuanSC.Objects.Items;
using LuanSC.Objects.Weapons;

namespace LuanSC.Characters;

/// <summary>
/// What a new game starts with: who's recruited, who's in the party and what's in the stash.
/// </summary>
public static class NewGame
{
    public static Party Create()
    {
        Party party = new();

        string[] recruits =
        [
            nameof(CharacterRegistry.Hirina),
            nameof(CharacterRegistry.Minako),
            nameof(CharacterRegistry.Luna),
            nameof(CharacterRegistry.YinLing),
            nameof(CharacterRegistry.Mariah),
            nameof(CharacterRegistry.Lianna),
            nameof(CharacterRegistry.Saki),
            nameof(CharacterRegistry.Elaine),
        ];

        foreach (string id in recruits)
        {
            party.Recruit(IdDictionary.Character(id));
            party.Join(id); // refused once the party is full, the rest start in the reserve
        }

        Stash stash = party.Stash;

        stash.Items.Add(nameof(ItemRegistry.Potion), 5);
        stash.Items.Add(nameof(ItemRegistry.Grenade), 3);
        stash.Items.Add(nameof(ItemRegistry.WaterBottle), 2);
        stash.Items.Add(nameof(ItemRegistry.ArmourCharm));

        stash.Weapons.Add(nameof(WeaponRegistry.Gun));
        stash.Weapons.Add(nameof(WeaponRegistry.Shotgun));
        stash.Weapons.Add(nameof(WeaponRegistry.WaterStaff));

        stash.Gear.Add(nameof(GearRegistry.KevlarVest), 2);
        stash.Gear.Add(nameof(GearRegistry.BombSuit));
        stash.Gear.Add(nameof(GearRegistry.WardedCloak));
        stash.Gear.Add(nameof(GearRegistry.LuckyRing), 2);

        return party;
    }
}
