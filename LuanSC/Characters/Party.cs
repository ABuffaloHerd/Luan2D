using System.Text.Json.Serialization;

namespace LuanSC.Characters;

/// <summary>
/// The player's side of the game between fights: everyone they've recruited, who of them is in the party, and the shared stash.
/// Only data and the rules for changing it, nothing about scenes or fights, so this is what a save file will hold.
/// The running game's one is GameSession.Party.
/// </summary>
/// <remarks>
/// Characters are told apart by Id, never by name or place in the list. Two can share a name.
/// The methods that return a string return why it didn't work, or null if it did, same as Character.
/// </remarks>
public class Party
{
    /// <summary>
    /// How many can be in the party at once. Recruits have no limit.
    /// </summary>
    public const int MAX_MEMBERS = 6;

    public Stash Stash { get; init; } = new();

    /// <summary>
    /// Everyone recruited, in the party or not. Use Recruit to add one.
    /// </summary>
    public List<Character> Characters { get; init; } = new();

    /// <summary>
    /// The IDs of who's in the party, in party order. Use Join and Leave to change it.
    /// </summary>
    public List<string> MemberIds { get; init; } = new();

    /// <summary>
    /// Who's in the party, in party order.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<Character> Members => MemberIds.Select(Find).Where(c => c is not null);

    /// <summary>
    /// Recruited but not in the party. They keep what they have equipped.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<Character> Reserve => Characters.Where(c => !IsMember(c.Id));

    [JsonIgnore]
    public bool IsFull => MemberIds.Count >= MAX_MEMBERS;

    /// <returns>null if nobody recruited has this ID</returns>
    public Character Find(string id) => Characters.FirstOrDefault(c => SameId(c.Id, id));

    public bool IsMember(string id) => MemberIds.Any(member => SameId(member, id));

    /// <summary>
    /// Adds a new character. They start in the reserve, Join puts them in the party.
    /// </summary>
    public string Recruit(Character character)
    {
        if (string.IsNullOrWhiteSpace(character.Id))
            throw new ArgumentException($"{character.Name} has no Id. Make them with IdDictionary.Character, or give a custom one its own.");

        if (Find(character.Id) is not null) return $"{character.Name} is already recruited.";

        Characters.Add(character);
        return null;
    }

    public string Join(string id)
    {
        Character character = Find(id);
        if (character is null) return $"Nobody called {id} is recruited.";
        if (IsMember(id)) return $"{character.Name} is already in the party.";
        if (IsFull) return $"The party is full ({MAX_MEMBERS}).";

        MemberIds.Add(character.Id);
        return null;
    }

    /// <summary>
    /// Back to the reserve. The party can end up empty, whatever starts a fight has to check that.
    /// </summary>
    public void Leave(string id) => MemberIds.RemoveAll(member => SameId(member, id));

    private static bool SameId(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
