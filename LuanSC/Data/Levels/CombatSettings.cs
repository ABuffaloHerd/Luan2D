using LuanSC.Characters;
using LuanSC.Data.Components;
using LuanSC.Data.Components.AI;
using LuanSC.Data.Definitions;
using LuanSC.Data.Spells;
using LuanSC.Objects;
using LuanSC.Objects.Equipment;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Levels
{
    /// <summary>
    /// Describes a combat scenario. Only data, so the same settings can start any number of fights.
    /// BuildObjects makes the actual units. Levels live in LevelRegistry.
    /// </summary>
    // TODO: Background tiles.
    public sealed record CombatSettings
    {
        public List<UnitDefinition> Units { get; init; } = new();

        /// <summary>
        /// Where the player's own party starts, one cell for each character, in party order. This is also the most that can come along.
        /// Empty means the party is fixed: only the PLAYER units in Units. A level can have both, then those are guests.
        /// </summary>
        public List<Point> PartySpawns { get; init; } = new();

        /// <summary>
        /// True if the player brings their own party, false if the level decides who fights and with what.
        /// </summary>
        public bool IsPartyCustomizable => PartySpawns.Count > 0;

        /// <summary>
        /// Applied to every unit that can have effects, after their own. Each unit gets its own copy, e.g. a weather effect.
        /// </summary>
        public List<EffectDefinition> StartEffects { get; init; } = new();

        /// <summary>
        /// Items lying on the arena floor at the start. Each one needs a Position.
        /// </summary>
        public List<ItemDefinition> Items { get; init; } = new();

        /// <summary>
        /// Extra ways for the fight to end. All friends dead or all enemies dead always applies, so don't list those.
        /// </summary>
        public List<ConditionDefinition> Conditions { get; init; } = new();

        // default arena size, fills the view exactly. Bigger scrolls, smaller leaves a gap
        public int Width { get; init; } = GameSettings.ARENA_VIEW_SIZE;
        public int Height { get; init; } = GameSettings.ARENA_VIEW_SIZE;

        public float FontScale { get; init; } = 1;

        /// <summary>
        /// How bright everything on the arena overlay shows: weapon range X's and targeting highlights.
        /// 0 is invisible, 1 draws them at their own colours, 0.5 is half as bright as 1.
        /// </summary>
        public float OverlayOpacity { get; init; } = 1;

        public string Description { get; init; } = string.Empty;

        /// <summary>
        /// ID of the track for this fight, see MusicRegistry. Null keeps whatever was playing before it.
        /// </summary>
        public string Music { get; init; }

        /// <summary>
        /// Who from the party would fight here: the first ones in party order, as many as there are spawns. Nobody on a fixed level.
        /// </summary>
        public IEnumerable<Character> Fighters(Party party) => party.Members.Take(PartySpawns.Count);

        /// <summary>
        /// The same level with the party standing on its spawns, as they're equipped right now. Fixed levels come back unchanged.
        /// </summary>
        /// <exception cref="ArgumentException">the level needs a party and there's nobody in it</exception>
        public CombatSettings WithParty(Party party)
        {
            if (!IsPartyCustomizable) return this;

            List<UnitDefinition> fighters = Fighters(party)
                .Zip(PartySpawns, (character, spawn) => character.GetUnitDefinition() with { Position = spawn })
                .ToList();

            if (fighters.Count == 0) throw new ArgumentException("This level needs a party, and there's nobody in it.");

            return this with { Units = [.. fighters, .. Units], PartySpawns = [] }; // spawns are used up, so this can't add them twice
        }

        /// <summary>
        /// New game objects for every unit. Call once per fight, the objects keep their state.
        /// </summary>
        /// <remarks>
        /// A field that needs a component the unit's Kind doesn't come with:
        ///   - adds it: Effects (EffectComponent), Items (InventoryComponent), Spells (SpellbookComponent), Resources (the resource's component),
        ///     a Weapon with a ClipSize (AMMO, and a SpellbookComponent with Reload)
        ///   - skips it, no error: Hp, Def, Res, Speed, ActionLimits, Weapon, Gear, ElementModifiers. Change the Kind's class to give it those.
        /// StartEffects only go on units that have an EffectComponent after that, so plain furniture and walls don't get them.
        /// </remarks>
        /// <param name="context">the fight they're built for. Start effects and held items get it in OnApply.</param>
        public List<GameObject> BuildObjects(ICombatContext context)
        {
            if (IsPartyCustomizable) throw new InvalidOperationException("Call WithParty first, this level has spawns but no party on them.");

            List<GameObject> objects = new();

            foreach (UnitDefinition unit in Units)
            {
                GameObject obj = BuildUnit(unit, context);

                // units that list their own effects get somewhere to put them, e.g. furniture that's a toaster. See remarks above.
                EffectComponent effects = obj.GetComponent<EffectComponent>();
                if (effects is null && unit.Effects.Count > 0)
                {
                    effects = new EffectComponent();
                    obj.AddComponent(effects);
                }

                if (effects is not null)
                {
                    foreach (EffectDefinition effect in unit.Effects.Concat(StartEffects))
                        effects.Apply(IdDictionary.Effect(effect), context); // a new effect every time, they count down their own duration
                }

                objects.Add(obj);
            }

            foreach (ItemDefinition item in Items)
                objects.Add(new ItemGameObject(IdDictionary.Item(item.Id), item.Count) { Position = item.Position });

            return objects;
        }

        private static GameObject BuildUnit(UnitDefinition unit, ICombatContext context)
        {
            ColoredGlyph glyph = new(unit.Colour, Color.Transparent, unit.Glyph);

            GameObject obj = unit.Kind switch
            {
                UnitKind.PLAYER => new PlayerGameObject(glyph, MagicNumbers.GAMEOBJECT_INDEX),
                UnitKind.ENEMY => new EnemyGameObject(glyph, MagicNumbers.GAMEOBJECT_INDEX, IdDictionary.Ai(unit.Ai)),
                UnitKind.WALL => Wall.GenerateWall(unit.Colour),
                UnitKind.FURNITURE => new Furniture(glyph, MagicNumbers.GAMEOBJECT_INDEX),
                _ => throw new ArgumentException($"Unknown unit kind {unit.Kind}")
            };

            obj.Position = unit.Position;
            if (unit.UnitType != UnitType.UNKNOWN) obj.UnitType = unit.UnitType; // walls tag themselves
            obj.UnitClass = unit.UnitClass;
            if (unit.Name is not null) obj.Name = unit.Name;
            if (unit.Boss is BossDefinition boss) obj.AddComponent(new BossComponent(boss.Bars, boss.Title, boss.ShowValue));

            // start at full health
            if (unit.Hp is int hp && obj.GetComponent<HPComponent>() is HPComponent health)
            {
                health.Max = hp;
                health.Current = hp;
            }

            if (obj.GetComponent<HPComponent>() is HPComponent hpComponent)
            {
                if (unit.Def is int def) hpComponent.DEF = def;
                if (unit.Res is int res) hpComponent.RES = res;

                foreach ((Element element, int percent) in unit.ElementModifiers)
                    hpComponent.ElementModifiers[element] = percent;
            }

            if (unit.Speed is int speed && obj.GetComponent<SpeedComponent>() is SpeedComponent speedComponent)
                speedComponent.Speed = speed;

            ActionComponent actions = obj.GetComponent<ActionComponent>();
            foreach ((ActionType type, int max) in unit.ActionLimits)
                actions?.Configure(type, max);

            int? clipSize = null;
            if (unit.Weapon is not null && obj.GetComponent<WeaponComponent>() is WeaponComponent weapon)
            {
                weapon.Weapon = IdDictionary.Weapon(unit.Weapon);
                CheckClass(unit, weapon.Weapon.Name, weapon.Weapon.UsableBy);
                clipSize = weapon.Weapon.ClipSize;
            }

            // the weapon's clip first, so the level's own resources can change it
            if (clipSize is int clip)
                ApplyResource(obj, new ResourceDefinition(ResourceType.AMMO) { Max = clip });

            foreach (ResourceDefinition spec in unit.Resources)
                ApplyResource(obj, spec);

            List<ISpell> spells = unit.Spells.Select(IdDictionary.Spell).ToList();
            foreach (ISpell spell in spells)
                CheckClass(unit, spell.Name, spell.UsableBy);

            // nobody gets a gun they can't reload
            if (clipSize is not null && !spells.Any(spell => spell is Reload))
                spells.Add(IdDictionary.Spell(nameof(SpellRegistry.Reload)));

            if (spells.Count > 0)
                obj.AddComponent(new SpellbookComponent(spells.ToArray()));

            if (unit.Gear.Count > 0 && obj.GetComponent<EffectComponent>() is not null)
            {
                List<Gear> gear = unit.Gear.Select(IdDictionary.Gear).ToList();
                foreach (Gear piece in gear)
                    CheckClass(unit, piece.Name, piece.UsableBy);

                GearComponent worn = new(gear);
                obj.AddComponent(worn);
                worn.Refresh(context);
            }

            if (unit.Items.Count > 0)
            {
                // players already have an empty one
                InventoryComponent bag = obj.GetComponent<InventoryComponent>();
                if (bag is null)
                {
                    bag = new InventoryComponent();
                    obj.AddComponent(bag);
                }

                foreach (ItemDefinition item in unit.Items)
                    bag.Add(IdDictionary.Item(item.Id), context, item.Count);
            }

            return obj;
        }

        // a mistake in the level, same as an unknown ID
        private static void CheckClass(UnitDefinition unit, string thing, UnitClass usableBy)
        {
            if (!unit.UnitClass.CanUse(usableBy))
                throw new ArgumentException($"{unit.Name} ({unit.UnitClass}) can't use {thing}, it's for {usableBy}.");
        }

        private static void ApplyResource(GameObject obj, ResourceDefinition spec)
        {
            ResourceComponent resource = obj.GetResource(spec.Type);
            if (resource is null)
            {
                resource = IdDictionary.Resource(spec.Type);
                obj.AddComponent(resource);
            }

            if (spec.DisplayName is not null) resource.DisplayName = spec.DisplayName;
            if (spec.Label is not null) resource.Label = spec.Label;
            if (spec.Colour is Color colour)
            {
                resource.BarColor = colour;
                resource.LabelColor = colour;
            }
            if (spec.TextColour is Color text) resource.TextColor = text;
            if (spec.HudOrder is int order) resource.HudOrder = order;
            if (spec.Regen is int regen) resource.RegenPerTurn = regen;

            if (spec.Max is int max)
            {
                resource.Max = max;
                resource.Current = max; // start full unless told otherwise
            }

            if (spec.Current is int current) resource.Current = current;
        }
    }
}
