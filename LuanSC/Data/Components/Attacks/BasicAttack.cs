using LuanSC.Data.Animations;
using LuanSC.Data.Components.AI;
using LuanSC.Objects;
using LuanSC.Objects.Weapons;
using LuanSC.Scenes;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;

namespace LuanSC.Data.Components.Attacks
{
    public class BasicAttack : IAbility
    {
        public string Name => "Slashing Attack";
        public string Description => "A basic slashing attack that deals damage to a single target. Type configurable.";
        public int Damage { get; private set; }
        public DamageType Type { get; set; } = DamageType.PHYSICAL;
        public Element Element { get; init; } = Element.None;

        public BasicAttack(int damage)
        {
            Damage = damage;
        }

        public void Execute(GameObject owner, IReadOnlyList<GameObject> targets, ICombatContext context)
        {
            // attack first target in targets
            if (targets.Count == 0)
            {
                // if there are no targets, just publish a message (mocking the player) and return
                GameEvents.Publish(new CombatEvent.GenericMessage($"{owner} tagged the air for {Damage} damage"));
                return;
            }

            GameObject target = targets[0];
            HPComponent healthy = target.GetComponent<HPComponent>();

            // if the target doesn't have a health component, just publish a message (mocking the player) and return
            if (healthy is null)
            {
                GameEvents.Publish(new CombatEvent.GenericMessage($"{owner} tagged the wall for {Damage} damage"));
                return;
            }

            // send a damage packet to the targeted health component. The owner's damage buffs are applied in TakeDamage.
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

            // origin is the target's arena cell, so the slash crosses right on whoever got hit. Length 3 keeps it to them and their neighbours
            context.PlayAnimation(AnimationRegistry.Slash(target.Position, 3, Color.White));

            // pUBLISH A DAMAGE DEALT EVENT
            var damageDealtEvent = new CombatEvent.DamageDealt
            (
                owner,
                target,
                dealt,
                Type,
                pain.Element
            );
            GameEvents.Publish(damageDealtEvent);
        }
    }
}
