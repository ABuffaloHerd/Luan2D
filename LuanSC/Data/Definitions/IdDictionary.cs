using LuanSC.Characters;
using LuanSC.Data.Components;
using LuanSC.Data.Components.AI;
using LuanSC.Data.Components.Effects;
using LuanSC.Data.Spells;
using LuanSC.Objects;
using LuanSC.Objects.Equipment;
using LuanSC.Objects.Items;
using LuanSC.Objects.Summons;
using LuanSC.Objects.Weapons;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace LuanSC.Data.Definitions;

/// <summary>
/// Maps the IDs used in specs to the registries. Add a line here when you add something to a registry,
/// or levels won't be able to use it. IDs ignore case.
/// </summary>
public static class IdDictionary
{
    // built from the [Register] tags on each registry
    private static readonly Dictionary<string, Func<Weapon>> weapons = Scan<Weapon>(typeof(WeaponRegistry));
    private static readonly Dictionary<string, Func<ISpell>> spells = Scan<ISpell>(typeof(SpellRegistry));
    private static readonly Dictionary<string, Func<GameObject, SummonedGameObject>> summons = ScanSummons(typeof(SummonRegistry));

    private static readonly Dictionary<string, Func<EffectDefinition, IEffect>> effects = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Poison"]      = e => new PoisonEffect(e.Duration, e.Value),
        ["Empower"]     = e => new EmpowerEffect(e.Duration, e.Value),
        ["Weaken"]      = e => new WeakenEffect(e.Duration, e.Value),
        ["Vulnerable"]  = e => new VulnerableEffect(e.Duration, e.Value),
        ["Armour"]      = e => new ArmourEffect(e.Duration, e.Value),
        ["MagicArmour"] = e => new MagicArmourEffect(e.Duration, e.Value),
        ["Barrier"]     = e => new BarrierEffect { Duration = e.Duration },
        // presets, Value is ignored. Each level doubles the damage and radius
        ["Volatile1"]   = e => new VolatileEffect(e.Duration, damage: 40, radius: 2),
        ["Volatile2"]   = e => new VolatileEffect(e.Duration, damage: 80, radius: 4),
        ["Volatile3"]   = e => new VolatileEffect(e.Duration, damage: 160, radius: 8),
        ["Elemental"]   = e => new ElementalModifierEffect(e.Duration, e.Element, e.Value),
        ["Toaster"]     = e => new ToasterEffect(e.Duration, damage: e.Value), // Value is the blast damage
        ["Wet"]         = e => new WetEffect(e.Duration),
        ["Focus"]       = e => new FocusEffect(e.Duration, e.Value / 100f), // Value is crit chance in whole percent, 20 is +20%
    };

    private static readonly Dictionary<string, Func<Item>> items = Scan<Item>(typeof(ItemRegistry));
    private static readonly Dictionary<string, Func<Gear>> gear = Scan<Gear>(typeof(GearRegistry));

    private static readonly Dictionary<string, Func<Character>> characters = Scan<Character>(typeof(CharacterRegistry));

    // resources a unit doesn't have by default, e.g. Metal on an engineer
    private static readonly Dictionary<ResourceType, Func<ResourceComponent>> resources = new()
    {
        [ResourceType.MP]       = () => new MPComponent(),
        [ResourceType.SP]       = () => new SPComponent(),
        [ResourceType.OD]       = () => new ODComponent(),
        [ResourceType.GB]       = () => new GBComponent(),
        [ResourceType.METAL]    = () => ResourceRegistry.Metal(),
        [ResourceType.AMMO]     = () => ResourceRegistry.Ammo(),
    };

    public static Weapon Weapon(string id) => Find(weapons, id, "weapon")();
    public static ISpell Spell(string id) => Find(spells, id, "spell")();
    public static Func<GameObject, SummonedGameObject> Summon(string id) => Find(summons, id, "summon");
    public static IEffect Effect(EffectDefinition spec) => Find(effects, spec.Id, "effect")(spec);
    public static Item Item(string id) => Find(items, id, "item")();
    public static Gear Gear(string id) => Find(gear, id, "gear")();

    /// <summary>
    /// A premade character as they are when recruited. For the one the player has, see Party.Find.
    /// </summary>
    public static Character Character(string id) => Find(characters, id, "character")();

    // every registered ID, e.g. for the item index. Each call to Weapon(id) and the like makes a new one
    public static IEnumerable<string> WeaponIds => weapons.Keys;
    public static IEnumerable<string> SpellIds => spells.Keys;
    public static IEnumerable<string> ItemIds => items.Keys;
    public static IEnumerable<string> GearIds => gear.Keys;
    public static IEnumerable<string> CharacterIds => characters.Keys;

    /// <summary>
    /// A new resource of this type. Types without a factory get a plain pool, the spec fills in the rest.
    /// </summary>
    public static ResourceComponent Resource(ResourceType type)
        => resources.TryGetValue(type, out var make) ? make() : new ResourceComponent(type, type.ToString(), type.ToString(), Color.White, 100);

    public static IAIBehavior Ai(AiDefinition spec)
    {
        if (spec is null) return null; // no AI, no turns. Use "Idle" for a unit that takes turns and does nothing

        return spec.Behavior.ToLowerInvariant() switch
        {
            "idle" => new IdleBehavior(),
            "zombie" => new ZombieBehavior(),
            "summoner" => new SummonerBehavior(Summon(spec.Minion ?? throw new ArgumentException("Summoner AI needs a Minion."))),
            "spawner" => new SpawnerBehavior(spec.Spawns.Select(Summon).ToList(), spec.Interval, spec.InitialDelay, spec.Count),
            _ => throw new ArgumentException($"Unknown AI '{spec.Behavior}'. Did you forget to add it to IdDictionary.Ai?")
        };
    }

    private static T Find<T>(Dictionary<string, T> table, string id, string what)
    {
        if (id is not null && table.TryGetValue(id, out T found)) return found;
        throw new ArgumentException($"Unknown {what} '{id}'. Known: {string.Join(", ", table.Keys)}.\nDid you forget [Register] on its factory, or a line in IdDictionary?");
    }

    /// <summary>
    /// Every [Register] method on the registry that returns T. Each call uses the parameter defaults and stamps the ID on the result.
    /// </summary>
    private static Dictionary<string, Func<T>> Scan<T>(Type registry) where T : IRegistered
    {
        var table = new Dictionary<string, Func<T>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, method) in Tagged(registry, typeof(T)))
        {
            object[] args = Defaults(method, method.GetParameters());
            table.Add(id, () =>
            {
                T made = (T)method.Invoke(null, args);
                made.Id = id;
                return made;
            });
        }
        return table;
    }

    /// <summary>
    /// Summons take the owner first, the rest use their defaults.
    /// </summary>
    private static Dictionary<string, Func<GameObject, SummonedGameObject>> ScanSummons(Type registry)
    {
        var table = new Dictionary<string, Func<GameObject, SummonedGameObject>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, method) in Tagged(registry, typeof(SummonedGameObject)))
        {
            ParameterInfo[] ps = method.GetParameters();
            if (ps.Length == 0 || !ps[0].ParameterType.IsAssignableFrom(typeof(GameObject)))
                throw new InvalidOperationException($"{registry.Name}.{method.Name} needs the owner (GameObject) as its first parameter.");

            object[] rest = Defaults(method, ps[1..]);
            table.Add(id, owner => (SummonedGameObject)method.Invoke(null, [owner, .. rest]));
        }
        return table;
    }

    private static IEnumerable<(string Id, MethodInfo Method)> Tagged(Type registry, Type returns)
    {
        foreach (MethodInfo method in registry.GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (method.GetCustomAttribute<RegisterAttribute>() is not { } tag) continue;
            if (!returns.IsAssignableFrom(method.ReturnType))
                throw new InvalidOperationException($"{registry.Name}.{method.Name} has [Register] but does not return {returns.Name}.");
            yield return (tag.Id ?? method.Name, method);
        }
    }

    private static object[] Defaults(MethodInfo method, ParameterInfo[] ps)
    {
        foreach (ParameterInfo p in ps)
        {
            if (!p.HasDefaultValue)
                throw new InvalidOperationException($"{method.DeclaringType.Name}.{method.Name} has [Register], so '{p.Name}' needs a default.");
        }
        return ps.Select(p => p.DefaultValue).ToArray();
    }
}
