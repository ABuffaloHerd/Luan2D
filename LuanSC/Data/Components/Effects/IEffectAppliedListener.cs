using LuanSC.Data.Components.AI;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// For effects that react when another effect lands on the same owner, e.g. a toaster that blows up when it gets wet.
/// EffectComponent.Apply calls it on the effects already there, after the new one's OnApply. The new effect is not told about itself.
/// Check added.Element or added.Tags to decide. Remove the added effect with EffectComponent.Remove to refuse it.
/// </summary>
public interface IEffectAppliedListener
{
    void OnEffectApplied(IEffect added, ICombatContext context);
}
