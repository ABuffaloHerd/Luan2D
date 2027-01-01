namespace LuanSC.Characters;

/// <summary>
/// What a character takes into a fight, all by ID. Only data: the limits are on Character, and so are the methods that
/// move things between this and the Stash.
/// </summary>
public class Loadout
{
    /// <summary>
    /// Null fights bare-handed.
    /// </summary>
    public string Weapon { get; set; }

    public List<string> Armour { get; init; } = new();
    public List<string> Accessories { get; init; } = new();

    /// <summary>
    /// Spells picked from the ones the character has learned. Skills aren't picked, they always come along.
    /// </summary>
    public List<string> Spells { get; init; } = new();

    public Pile Items { get; init; } = new();
}
