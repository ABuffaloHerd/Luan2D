using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;
using LuanSC.Data.Components.Attacks;
using LuanSC.Objects;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// The owner is a toaster. Water on it, by a hit or by an effect, shorts it out: an electric explosion on its own cell.
/// The blast hits the toaster too, so a weak one is gone after. Goes off once, the effect removes itself first so nothing can set it off twice.
/// Not tagged Debuff, a cleanse doesn't unplug it.
/// </summary>
public class ToasterEffect : IEffect, IDamageListener, IEffectAppliedListener
{
    public string Name => "Toaster";
    public string Description => $"Keep away from water!";
    public GameObject Owner { get; private set; }
    public Element Element => Element.Electric;
    public bool Stackable => false; // one toaster, one explosion

    public int Duration { get; set; }
    public int Damage { get; }
    public int Radius { get; }

    public ToasterEffect(int duration, int damage, int radius = 2)
    {
        Duration = duration;
        Damage = damage;
        Radius = radius;
    }

    public void SetOwner(GameObject owner)
    {
        Owner = owner;
    }

    public void OnApply(ICombatContext context) { }
    public void OnRemove(ICombatContext context) { }
    public void OnTurnStart(ICombatContext context) { }
    public void OnTurnEnd(ICombatContext context) { }

    // any water hit counts, even one that did no damage
    public void OnDamageTaken(DamageRecord damage, ICombatContext context)
    {
        if (damage.Element.HasFlag(Element.Water)) Short(context);
    }

    public void OnEffectApplied(IEffect added, ICombatContext context)
    {
        if (added.Element.HasFlag(Element.Water)) Short(context);
    }

    private void Short(ICombatContext context)
    {
        if (Duration == 0 || Owner is null) return;

        // off first, the blast hits the owner and must not set this off again
        Duration = 0;
        Owner.GetComponent<EffectComponent>()?.Remove(this, context);

        GameEvents.Publish(new CombatEvent.GenericMessage($"The {Owner.Name} shorts out!"));
        new ExplosionAttack(Damage, Radius) { Type = DamageType.MAGIC, Element = Element.Electric, Colour = Color.Yellow }
            .Explode(Owner, Owner.Position, context);
    }
}
