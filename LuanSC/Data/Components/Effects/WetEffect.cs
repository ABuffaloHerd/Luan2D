using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;
using LuanSC.Objects;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// The owner is wet. Does nothing by itself, it's a marker for other effects to react to:
///   - it has Element.Water, so EffectComponent.HasElement(Element.Water) finds it
///   - an IEffectAppliedListener already on the owner sees it land, e.g. ToasterEffect shorts out
/// Untagged, it's not a buff or a debuff until something reacts to it.
/// </summary>
public class WetEffect(int duration) : IEffect
{
    public string Name => "Wet";
    public string Description => "Is water wet?";
    public GameObject Owner { get; private set; }
    public Element Element => Element.Water;
    public bool Stackable => false; // wet twice is just wet, a second one refreshes the duration

    public int Duration { get; set; } = duration;

    public void SetOwner(GameObject owner)
    {
        Owner = owner;
    }

    public void OnApply(ICombatContext context)
    {
        GameEvents.Publish(new CombatEvent.GenericMessage($"{Owner.Name} is wet."));
    }

    public void OnRemove(ICombatContext context)
    {
        GameEvents.Publish(new CombatEvent.GenericMessage($"{Owner.Name} dries off."));
    }

    public void OnTurnStart(ICombatContext context) { }
    public void OnTurnEnd(ICombatContext context) { }
}
