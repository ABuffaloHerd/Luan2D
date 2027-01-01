namespace LuanSC.Characters;

/// <summary>
/// Everything the party owns that nobody has equipped or packed. Shared by all characters, no size limit.
/// Equipping moves a thing out of here and into a Loadout, see Character. Spells aren't in here, characters learn those.
/// </summary>
public class Stash
{
    public Pile Items { get; init; } = new();
    public Pile Weapons { get; init; } = new();
    public Pile Gear { get; init; } = new();
}
