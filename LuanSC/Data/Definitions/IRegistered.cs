namespace LuanSC.Data.Definitions;

/// <summary>
/// Something made by a [Register] factory: items, weapons, gear, spells and characters. Save files and the stash refer to them by Id.
/// </summary>
public interface IRegistered
{
    /// <summary>
    /// The ID it has in IdDictionary, which fills this in. Don't set it in a registry.
    /// Null if it was made by calling the factory directly, so go through IdDictionary if the ID matters.
    /// </summary>
    /// <remarks>
    /// It's the factory's method name. To rename a factory without breaking saves, keep the old name: [Register("OldName")].
    /// </remarks>
    string Id { get; set; }
}
