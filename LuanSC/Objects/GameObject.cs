using LuanSC.Data;
using LuanSC.Data.Components;
using SadConsole.Effects;
using SadConsole.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using Direction = LuanSC.Data.Direction;

namespace LuanSC.Objects
{
    public abstract class GameObject : Entity
    {
        public Direction Direction = Direction.RIGHT;
        public HashSet<IComponent> Components { get; } = new HashSet<IComponent>();

        /// <summary>
        /// What the unit is: human, undead, mechanical... Flags, so a unit can be several. UNKNOWN until something says otherwise.
        /// </summary>
        public UnitType UnitType { get; set; } = UnitType.UNKNOWN;

        /// <summary>
        /// The class it plays as, which decides the weapons and spells it can have. NONE has no restrictions. See UnitClassRules.
        /// </summary>
        public UnitClass UnitClass { get; set; } = UnitClass.NONE;

        /// <summary>
        /// Copy of the glyph this object was created with. Effects like Blink overwrite the live appearance, so read colours from here.
        /// Null for animated objects.
        /// </summary>
        public ColoredGlyphBase BaseAppearance { get; }

        public GameObject(Animated appearance, int zIndex) : base(appearance, zIndex)
        {

        }

        public GameObject(ColoredGlyphBase coloredGlyphBase, int zIndex) : base(coloredGlyphBase, zIndex)
        {
            BaseAppearance = coloredGlyphBase.Clone();
        }

        public void AddComponent<T>(T component) where T : IComponent
        {
            component.SetOwner(this);
            Components.Add(component);
        }

        public T GetComponent<T>() where T : IComponent => Components.OfType<T>().FirstOrDefault();

        public void RemoveComponent<T>() where T : IComponent => Components.RemoveWhere(c => c is T);

        public ResourceComponent GetResource(ResourceType type)
            => Components.OfType<ResourceComponent>().FirstOrDefault(r => r.Type == type);

        private const int BlinkCount = 5;
        private static readonly TimeSpan BlinkSpeed = TimeSpan.FromMilliseconds(50);

        /// <summary>
        /// How long Blink runs for. Each blink is an off and an on, each lasting BlinkSpeed.
        /// </summary>
        public static readonly TimeSpan BlinkDuration = BlinkSpeed * BlinkCount * 2;

        public void Blink()
        {
            Blinker b = new()
            {
                BlinkCount = BlinkCount,
                BlinkSpeed = BlinkSpeed,
                RestoreCellOnRemoved = true,
                RemoveOnFinished = true
            };

            if (IsSingleCell && BaseAppearance is not null)
                b.BlinkOutBackgroundColor = BaseAppearance.Foreground;

            AppearanceSingle?.Effect = b;
        }
    }
}
