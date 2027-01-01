using LuanSC.Data;
using LuanSC.Data.Definitions;
using LuanSC.Data.Components;
using LuanSC.Data.Components.Attacks;
using LuanSC.Data.Components.Effects;
using LuanSC.Data.Spells;

namespace LuanSC.Objects.Items;

/// <summary>
/// Item factories. Tag each with [Register] so levels can hand them out or leave them on the floor.
///
/// Use takes any spell. Set its CastMessage, the default reads "{caster} casts {spell}!" with the spell's name, not the item's.
/// </summary>
public static class ItemRegistry
{
    [Register]
    public static Item Potion(int amount = 30)
    {
        return new Item("Potion", $"Heals {amount} HP.", '!')
        {
            Colour = Color.Red,
            Use = new Heal(amount, 0) { Targeting = Targeting.SELF, CastMessage = "{caster} drinks a potion." },
            Manufacturer = "Wixie Breweries Ltd"
        };
    }

    [Register]
    public static Item Grenade(int damage = 40, int radius = 2, int range = 4)
    {
        return new Item("Grenade", $"{damage} dmg, radius {radius}.", (char)7)
        {
            Colour = Color.Green,
            Use = new ExplosionSpell("Grenade", "", ActionType.ITEM, range, new ExplosionAttack(damage, radius))
            {
                CastMessage = "{caster} throws a grenade!"
            },
            Manufacturer = "Boom! Supplies.Inc"
        };
    }

    [Register]
    public static Item WaterBottle(int damage = 1, int radius = 1, int range = 4, int wetTurns = 3)
    {
        return new Item("Tongariro Natural Spring Water", $"{damage} water dmg, radius {radius}. Bursts where it lands, everything hit is wet for {wetTurns} turns.", (char)173)
        {
            Colour = Color.DeepSkyBlue,
            Use = new ExplosionSpell("Water Bottle", "", ActionType.ITEM, range,
                new ExplosionAttack(damage, radius) { Element = Element.Water, Colour = Color.DeepSkyBlue, OnHit = () => new WetEffect(wetTurns) })
            {
                CastMessage = "{caster} throws a water bottle!"
            },
            Manufacturer = "Tongariro Water Limited"
        };
    }

    [Register]
    public static Item Flare(int range = 3)
    {
        return new Item("Flare", "Lights up and stays where it lands.", 'i')
        {
            Colour = Color.Orange,
            Use = new PlaceItem("Flare", "", LitFlare, range) { CastMessage = "{caster} lights a flare." },
            Manufacturer = "Boom! Supplies.Inc"
        };
    }

    // what a Flare turns into. Stays on the floor, nobody can pick it up. Doesn't do anything yet
    [Register]
    public static Item LitFlare()
    {
        return new Item("Lit Flare", "Too hot to pick up.", '*')
        {
            Colour = Color.OrangeRed,
            CanPickUp = false
        };
    }

    // passive, each one held adds its own armour
    [Register]
    public static Item ArmourCharm(int amount = 5)
    {
        return new Item("Armour Charm", $"+{amount} DEF while held.", (char)4)
        {
            Colour = Color.Gold,
            Held = () => new ArmourEffect(-1, amount),
            Manufacturer = "Found lying by the side of the road"
        };
    }

    // passive, each one held adds its own Focus
    [Register]
    public static Item LuckyCharm(float chance = 0.2f, float damage = 1f)
    {
        return new Item("Lucky Charm", $"+{chance * 100:0.##}% crit chance and +{damage * 100:0.##}% crit damage while held.", (char)5)
        {
            Colour = Color.LimeGreen,
            Held = () => new FocusEffect(-1, chance, damage),
            Manufacturer = "Found lying by the side of the road"
        };
    }

    [Register]
    public static Item Catalogue()
    {
        return new Item("Boom! Supplies Catalogue", "You know, they jack up their prices before big sale seasons then drop them again.", (char)6)
        {
            Colour = Color.Cyan,
            Use = null,
            Manufacturer = "Boom! Supplies.Inc"
        };
    }
}
