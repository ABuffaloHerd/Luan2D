using LuanSC.Data.Components.AI;
using LuanSC.Data.Components.Effects;
using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using LuanSC.Data.Combat;

namespace LuanSC.Data.Components;

public class EffectComponent : IComponent, IDamageDealtListener, IDamageListener, IHealingListener, IHealingGivenListener, IDeathListener
{
    public string Name => "Effect Component";
    public GameObject Owner { get; private set; }

    private List<IEffect> effects = new();

    /// <summary>
    /// Puts effect on the owner and runs its OnApply. Then the effects already there that listen
    /// (IEffectAppliedListener) are told, oldest first. One of them can remove the new effect again.
    /// If effect isn't Stackable and the owner already has an active one with the same type and Name, that one
    /// is refreshed instead (IEffect.Refresh, no OnApply) and the listeners are told about it, not the copy.
    /// </summary>
    public void Apply(IEffect effect, ICombatContext context)
    {
        List<IEffect> already = effects.ToList();

        IEffect landed = effect.Stackable ? null : FindSame(effect);
        if (landed is not null)
        {
            landed.Refresh(effect, context);
            string duration = landed.Duration < 0 ? "permanent" : $"{landed.Duration} turn{(landed.Duration == 1 ? "" : "s")}";
            GameEvents.Publish(new CombatEvent.GenericMessage($"{Owner.Name}'s {landed.Name} is refreshed ({duration})."));
        }
        else
        {
            landed = effect;
            effects.Add(effect);
            effect.SetOwner(Owner);
            effect.OnApply(context);
        }

        foreach (IEffectAppliedListener listener in already.Where(e => !e.IsExpired && e != landed).OfType<IEffectAppliedListener>())
        {
            if (!effects.Contains(landed)) break; // refused by an earlier listener, nothing more to react to
            listener.OnEffectApplied(landed, context);
        }
    }

    // the active effect a non-stacking copy refreshes. Type and Name both, so Fire Weakness and Water Weakness stay apart
    private IEffect FindSame(IEffect copy) => Effects.FirstOrDefault(e => e.GetType() == copy.GetType() && e.Name == copy.Name);

    // QUERIES. Expired effects are skipped, they're only waiting for the next tick to be removed.

    /// <summary>
    /// Every active effect, oldest first.
    /// </summary>
    public IEnumerable<IEffect> Effects => effects.Where(e => !e.IsExpired);

    /// <summary>
    /// The oldest active effect of type T, or null. Works for any effect class, including ones private to a weapon.
    /// </summary>
    public T Get<T>() where T : IEffect => Effects.OfType<T>().FirstOrDefault();

    /// <summary>
    /// Every active effect of type T, for stacks like two Poisons.
    /// </summary>
    public IEnumerable<T> GetAll<T>() where T : IEffect => Effects.OfType<T>();

    /// <summary>
    /// DEF added by active stat modifiers, e.g. Armour.
    /// </summary>
    public int BonusDEF => Effects.OfType<IStatModifier>().Sum(m => m.DEF);

    /// <summary>
    /// RES added by active stat modifiers.
    /// </summary>
    public int BonusRES => Effects.OfType<IStatModifier>().Sum(m => m.RES);

    /// <summary>
    /// Crit chance (0 to 1) added by active crit modifiers, e.g. Focus.
    /// </summary>
    public float BonusCritChance => Effects.OfType<ICritModifier>().Sum(m => m.CritChance);

    /// <summary>
    /// Added to the crit multiplier by active crit modifiers.
    /// </summary>
    public float BonusCritDamage => Effects.OfType<ICritModifier>().Sum(m => m.CritDamage);

    /// <summary>
    /// Extra actions of this type per turn from active action modifiers.
    /// </summary>
    public int BonusActions(ActionType type) => Effects.OfType<IActionModifier>().Sum(m => m.Bonus(type));

    public bool Has<T>() where T : IEffect => Effects.OfType<T>().Any();

    /// <summary>
    /// Active effects with all of the given tags, e.g. WithTag(EffectTag.Debuff | EffectTag.DoT).
    /// </summary>
    public IEnumerable<IEffect> WithTag(EffectTag tags) => Effects.Where(e => tags != EffectTag.None && e.Tags.HasFlag(tags));

    public bool HasTag(EffectTag tags) => WithTag(tags).Any();

    /// <summary>
    /// Active effects with all of the given elements, same rules as WithTag.
    /// </summary>
    public IEnumerable<IEffect> WithElement(Element element) => Effects.Where(e => element != Element.None && e.Element.HasFlag(element));

    public bool HasElement(Element element) => WithElement(element).Any();

    public void Remove(IEffect effect, ICombatContext context)
    {
        if (effects.Remove(effect))
        {
            effect.OnRemove(context);
        }
    }

    /// <summary>
    /// Removes every effect. Each one still gets its OnRemove.
    /// </summary>
    public void Clear(ICombatContext context)
    {
        foreach (var effect in effects.ToList())
        {
            Remove(effect, context);
        }
    }

    // The listener loops below work on a copy: a listener can explode, kill or apply effects, and change the list.

    public void OnDamageDealt(DamageRecord damage, ICombatContext context)
    {
        foreach (var effect in effects.OfType<IDamageDealtListener>().ToList())
        {
            effect.OnDamageDealt(damage, context);
        }
    }

    public void OnDamageTaken(DamageRecord damage, ICombatContext context)
    {
        foreach (var effect in effects.OfType<IDamageListener>().ToList())
        {
            effect.OnDamageTaken(damage, context);
        }
    }

    public void OnHealingReceived(HealingRecord healing, ICombatContext context)
    {
        foreach (var effect in effects.OfType<IHealingListener>().ToList())
        {
            effect.OnHealingReceived(healing, context);
        }
    }

    public void OnHealingGiven(HealingRecord healing, ICombatContext context)
    {
        foreach (var effect in effects.OfType<IHealingGivenListener>().ToList())
        {
            effect.OnHealingGiven(healing, context);
        }
    }

    // active effects only, a bomb that ran out but hasn't been removed yet stays quiet
    public void OnDeath(ICombatContext context)
    {
        foreach (var effect in Effects.OfType<IDeathListener>().ToList())
        {
            effect.OnDeath(context);
        }
    }

    public void SetOwner(GameObject owner)
    {
        Owner = owner;
    }

    public DamageRecord ProcessOutgoingDamage(DamageRecord damage)
    {
        DamageRecord modifiedDamage = damage;
        foreach (var effect in effects)
        {
            modifiedDamage = effect.OnOutgoingDamage(modifiedDamage);
        }
        return modifiedDamage;
    }

    public DamageRecord ProcessIncomingDamage(DamageRecord damage, Action<string> report = null)
    {
        DamageRecord modifiedDamage = damage;
        foreach (var effect in effects)
        {
            modifiedDamage = effect.OnIncomingDamage(modifiedDamage);
        }
        return modifiedDamage;
    }

    public HealingRecord ProcessOutgoingHealing(HealingRecord healing)
    {
        HealingRecord modifiedHealing = healing;
        foreach (var effect in effects)
        {
            modifiedHealing = effect.OnOutgoingHealing(modifiedHealing);
        }
        return modifiedHealing;
    }

    public HealingRecord ProcessIncomingHealing(HealingRecord healthy)
    {
        HealingRecord modifiedHealing = healthy;
        foreach (var effect in effects)
        {
            modifiedHealing = effect.OnIncomingHealing(modifiedHealing);
        }
        return modifiedHealing;
    }

    /// <summary>
    /// Runs on turn start, ticks down durations, and removes expired effects. This should be called by the scene or some other external system that manages turns.
    /// </summary>
    public void Tick(ICombatContext context)
    {
        foreach(var effect in effects.ToList())
        {
#if DEBUG
            Debug.Print("Ticking effect: " + effect.Name + " with duration " + effect.Duration);
#endif

            if (effect.IsExpired)
            {
                Remove(effect, context);
            }
            else
            {
                effect.OnTurnStart(context);
            }
        }
    }

    public void TickEnd(ICombatContext context, Action<string> report = null)
    {
        foreach (var effect in effects.ToList())
        {
            effect.OnTurnEnd(context);

            // only count down live timed effects. One already at 0 (a broken barrier, a finished building) would hit -1,
            // which means permanent. Permanent ones stay negative either way.
            if (effect.Duration > 0)
                effect.Duration--;
        }
    }
}
