using LuanSC.Data.Components.AI;
using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Components;

public enum ResourceType
{
    MP,
    METAL,
    SP,
    OD,
    GB,
    AMMO
    // add more here, then a factory in ResourceRegistry
}

/// <summary>
/// An amount of some resource that abilities can cost. Look one up with GameObject.GetResource.
/// </summary>
public sealed record ResourceCost(ResourceType Type, int Amount);

/// <summary>
/// A spendable pool like MP or metal. One component per resource type.
/// </summary>
public class ResourceComponent : StatComponent, IHudDisplay, IOnTurnStartListener
{
    public override string Name => $"{DisplayName} Component";

    public ResourceType Type { get; }
    public string DisplayName { get; set; }  // used in the fight feed, e.g. "Metal"
    public string Label { get; set; }        // used in the HUD, 3 characters max, e.g. "MT"

    public Color BarColor { get; set; }
    public Color LabelColor { get; set; }
    public Color? TextColor { get; set; }
    public int HudOrder { get; set; } = 40;

    // the empty part of the HUD bar, see HudBar. Null looks like every other bar
    public int? TrackGlyph { get; set; }
    public Color? TrackColor { get; set; }
    public Color? TrackBackground { get; set; }

    /// <summary>
    /// Gives the bar HudBar.DimTrack from its BarColor. Call after setting BarColor.
    /// </summary>
    public void UseDimTrack()
    {
        (int glyph, Color color, Color background) = HudBar.DimTrack(BarColor);
        TrackGlyph = glyph;
        TrackColor = color;
        TrackBackground = background;
    }

    /// <summary>
    /// Added at the start of the owner's turn. Can be negative for things that drain.
    /// </summary>
    public int RegenPerTurn { get; set; }

    public ResourceComponent(ResourceType type, string displayName, string label, Color color, int max)
    {
        Type = type;
        DisplayName = displayName;
        Label = label;
        BarColor = color;
        LabelColor = color;

        Max = max;
        Current = max;
    }

    public virtual bool CanSpend(int amount) => Current >= amount;

    /// <returns>false if there isn't enough. Nothing is spent in this case.</returns>
    public virtual bool TrySpend(int amount)
    {
        if (!CanSpend(amount)) return false;

        Current -= amount;
        return true;
    }

    public void OnTurnStart(ICombatContext context)
    {
        if (RegenPerTurn != 0)
            Current += RegenPerTurn; // clamped
    }

    /// <summary>
    /// Drawn over the HUD bar. Override for things like percentages.
    /// </summary>
    protected virtual string HudText => $"{Current} / {Max}";

    public IEnumerable<HudBar> GetHudBars()
    {
        yield return new HudBar(HudOrder, $"{Label,-3}:", LabelColor, BarColor, HudBar.Ratio(Current, Max), HudText, TextColor,
            TrackGlyph, TrackColor, TrackBackground);
    }
}
