using System;

namespace LuanSC.Data.Definitions;

/// <summary>
/// Puts a registry factory in IdDictionary so levels can use it by ID. Without it, levels can't see the factory.
/// The ID is the method name, so a level can write nameof(WeaponRegistry.Katana). Give an ID to use a different one.
/// Every parameter needs a default. Summons are the exception: the first parameter is the owner.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RegisterAttribute(string id = null) : Attribute
{
    public string Id { get; } = id;
}
