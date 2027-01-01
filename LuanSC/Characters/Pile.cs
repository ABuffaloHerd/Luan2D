namespace LuanSC.Characters;

/// <summary>
/// How many there are of each thing, by its ID in IdDictionary. IDs ignore case. Nothing at 0 stays in it.
/// </summary>
public class Pile
{
    /// <summary>
    /// For lists and save files. Use Add and Take to change it.
    /// </summary>
    public Dictionary<string, int> Counts
    {
        get;
        init => field = new(value, StringComparer.OrdinalIgnoreCase); // a loaded one comes in case sensitive
    } = new(StringComparer.OrdinalIgnoreCase);

    public int Count(string id) => Counts.GetValueOrDefault(id);

    public void Add(string id, int count = 1)
    {
        if (count <= 0) return;
        Counts[id] = Count(id) + count;
    }

    /// <returns>false if there aren't that many. Nothing is taken in this case.</returns>
    public bool Take(string id, int count = 1)
    {
        if (count <= 0 || Count(id) < count) return false;

        Counts[id] -= count;
        if (Counts[id] == 0) Counts.Remove(id);
        return true;
    }
}
