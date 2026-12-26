using LuanSC.Data.Animations;
using LuanSC.Data.Components.AI;
using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;

namespace LuanSC.Data.Components.Attacks;

/// <summary>
/// Fires a projectile at the nearest target in range. Single target like BasicAttack, but anything closer blocks the shot,
/// walls included. The hit lands straight away, the projectile is just for show.
/// With Shots it's a burst: every shot picks the nearest target still standing, so the rest carry on to the next one after a kill.
/// Preconfigured to use the projectile animation
/// </summary>
public class RangedAttack : IAbility
{
    public string Name => "Ranged Attack";
    public string Description => Shots > 1
        ? $"Fires a burst of {Shots}, each shot hits the nearest target in range."
        : "Fires a projectile that hits the nearest target in range.";
    public int Damage { get; private set; }

    // CONFIGURABLE: set any of these where the attack is created, e.g.
    //   new RangedAttack(damage) { Type = DamageType.MAGIC, ProjectileColor = Color.Cyan, ProjectileFrameTime = TimeSpan.FromMilliseconds(15) }

    /// <summary>
    /// Damage type of the hit.
    /// </summary>
    public DamageType Type { get; init; } = DamageType.PHYSICAL;
    public Element Element { get; init; } = Element.None;

    /// <summary>
    /// Colour of the projectile.
    /// </summary>
    public Color ProjectileColor { get; init; } = Color.White;

    /// <summary>
    /// How long the projectile is held on each cell. Lower is faster.
    /// </summary>
    public TimeSpan ProjectileFrameTime { get; init; } = TimeSpan.FromMilliseconds(30);

    /// <summary>
    /// Shots per attack. Each one is its own hit for Damage, so DEF, spread and crits apply to every shot.
    /// The weapon's Costs are still paid once per attack, so put the ammo for the whole burst there.
    /// </summary>
    public int Shots { get; init; } = 1;

    // projectile frames between two shots of a burst, enough to see them apart
    private const int FRAMES_BETWEEN_SHOTS = 2;

    private Random rand;

    public RangedAttack(int damage)
    {
        rand = new Random();
        Damage = damage;
    }

    public void Execute(GameObject owner, IReadOnlyList<GameObject> targets, ICombatContext context)
    {
        if (targets.Count == 0)
        {
            List<CombatEvent.GenericMessage> messages = new()
            {
                new CombatEvent.GenericMessage($"{owner.Name} tagged the air for {Damage} damage."),
                new CombatEvent.GenericMessage($"{owner.Name} missed."),
                new CombatEvent.GenericMessage($"Bro where you aiming at??"),
                new CombatEvent.GenericMessage($"{owner.Name} wasted precious ammunition."),
                new CombatEvent.GenericMessage($"Holding your weapon sideways will not help you."),
            };
            GameEvents.Publish(messages[rand.Next(messages.Count)]);
            return;
        }

        bool hitWall = false;

        for (int shot = 0; shot < Shots; shot++)
        {
            // targets come in no particular order, and a shot shouldn't pass through what's in front.
            // Units killed earlier in this attack are still in the list. Walls have no HP but do stop the shot
            GameObject target = targets
                .Where(t => t.GetComponent<HPComponent>() is not { IsAlive: false })
                .MinBy(t => DistanceSquared(owner.Position, t.Position));

            if (target is null) return; // everything in range is dead, the rest of the burst has nothing to hit

            // one line for the wall is enough
            if (!Fire(owner, target, shot, context) && !hitWall)
            {
                hitWall = true;
                GameEvents.Publish(new CombatEvent.GenericMessage($"{owner.Name} shot the wall for {Damage} damage"));
            }
        }
    }

    /// <summary>
    /// One shot at target.
    /// </summary>
    /// <param name="shot">Which shot of the burst, from 0. Later ones start flying later.</param>
    /// <returns>false if the target has no HP, e.g. a wall.</returns>
    private bool Fire(GameObject owner, GameObject target, int shot, ICombatContext context)
    {
        // starts at the shooter's arena cell and lands on the target's
        context.PlayAnimation(AnimationRegistry.Projectile(owner.Position, target.Position, ProjectileColor, ProjectileFrameTime, shot * FRAMES_BETWEEN_SHOTS));

        HPComponent healthy = target.GetComponent<HPComponent>();
        if (healthy is null) return false;

        // the owner's damage buffs are applied in TakeDamage
        DamageRecord pain = new()
        {
            Attacker = owner,
            Target = target,
            Amount = Damage,
            Type = Type,
            Element = Element,
            Source = Name
        };

        pain = pain.WithWeapon(this); // the weapon's spread and crit chance, rolled in TakeDamage
        int dealt = healthy.TakeDamage(pain, context);

        GameEvents.Publish(new CombatEvent.DamageDealt(owner, target, dealt, Type, pain.Element));
        return true;
    }

    private static int DistanceSquared(Point a, Point b)
    {
        int dx = a.X - b.X;
        int dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }
}
