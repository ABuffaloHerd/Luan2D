using LuanSC.Data.Components.AI;
using LuanSC.Data.Components.Effects;
using LuanSC.Objects;
using LuanSC.Objects.Equipment;

namespace LuanSC.Data.Components;

/// <summary>
/// The armour and accessories the owner wears, and the effects they give. Gear can't change during a fight.
/// </summary>
public class GearComponent : IComponent, IOnTurnStartListener
{
    private sealed class Worn(Func<IEffect> make)
    {
        public readonly Func<IEffect> Make = make;
        public IEffect Effect; // the one on the owner, null before the first Refresh
    }

    private readonly List<Worn> worn;

    public string Name => "Gear Component";
    public GameObject Owner { get; private set; }
    public IReadOnlyList<Gear> Gear { get; }

    public GearComponent(IEnumerable<Gear> gear)
    {
        Gear = gear.ToList();
        worn = Gear.SelectMany(g => g.Effects).Select(make => new Worn(make)).ToList();
    }

    /// <summary>
    /// Puts back every gear effect that isn't on the owner. Safe to call any time.
    /// Call it once the owner is set, and after anything that wipes effects (FormComponent.Enter and Revert).
    /// </summary>
    public void Refresh(ICombatContext context)
    {
        EffectComponent effects = Owner?.GetComponent<EffectComponent>();
        if (effects is null) return;

        foreach (Worn piece in worn)
        {
            if (piece.Effect is not null && effects.Effects.Contains(piece.Effect)) continue;

            piece.Effect = piece.Make();
            effects.Apply(piece.Effect, context);
        }
    }

    // catches anything that stripped an effect during the round, same as InventoryComponent
    public void OnTurnStart(ICombatContext context) => Refresh(context);

    public void SetOwner(GameObject owner)
    {
        Owner = owner;
    }
}
