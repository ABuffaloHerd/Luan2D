using LuanSC.Objects;
using System;

namespace LuanSC.Data.Components;

/// <summary>
/// Marks the owner as a boss, so CombatScene shows them in the boss bar over the arena.
/// Only display. The boss still has one HP pool, Bars is how many stacked bars it's drawn as.
/// </summary>
public class BossComponent : IComponent
{
    public string Name => "Boss Component";
    public GameObject Owner { get; private set; }

    /// <summary>
    /// Shown over the bar. Null uses the owner's name.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// How many bars the HP is split into, at least 1.
    /// </summary>
    public int Bars { get; }

    /// <summary>
    /// False hides the HP numbers from the player, on the boss bar and in the inspect window.
    /// </summary>
    public bool ShowValue { get; }

    public BossComponent(int bars = 1, string title = null, bool showValue = true)
    {
        Bars = Math.Max(bars, 1);
        Title = title;
        ShowValue = showValue;
    }

    public void SetOwner(GameObject owner)
    {
        Owner = owner;
    }
}
