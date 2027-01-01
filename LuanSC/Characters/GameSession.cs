namespace LuanSC.Characters;

/// <summary>
/// The playthrough that's running. Scenes read the party from here every time and don't keep their own copy.
/// </summary>
// TODO: saving. Load a Party from a file and hand it to Load, the rest of the game doesn't have to know
public static class GameSession
{
    public static Party Party { get; private set; } = NewGame.Create();

    public static void Load(Party party) => Party = party ?? throw new ArgumentNullException(nameof(party));

    public static void StartNew() => Load(NewGame.Create());
}
