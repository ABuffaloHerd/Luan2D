using LuanSC.Data;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using LuanSC.Data.Combat;

namespace LuanSC.Scenes;

public partial class CombatScene
{
    private readonly Action<CombatEvent> combatEventHandler;
    private void Subscribe()
    {
        GameEvents.OnCombatEvent += combatEventHandler;
    }
    protected override void OnDispose()
    {
        GameEvents.OnCombatEvent -= combatEventHandler;
        DisposeClosedWindows();
    }

    private void HandleCombatEvent(CombatEvent e)
    {
        switch (e)
        {
            case CombatEvent.DamageDealt damageDealt:
                // "MAGIC Fire", "PHYSICAL Fire/Electric", or just "MAGIC"
                string kind = damageDealt.Element == Element.None
                    ? $"{damageDealt.Type}"
                    : $"{damageDealt.Type} {damageDealt.Element.ToString().Replace(", ", "/")}";

                if (damageDealt.Attacker is null) // it's probably from an effect but c# doesn't have unions. the one time those are actually useful
                {
                    fightFeed.AddLine($"{damageDealt.Target.Name} took {damageDealt.Amount} {kind} damage.");
                    break;
                }
                fightFeed.AddLine($"{damageDealt.Attacker.Name} dealt {damageDealt.Amount} {kind} damage to {damageDealt.Target.Name}.", Color.Red);
                break;

            case CombatEvent.DamageBlocked damageBlocked:
                fightFeed.AddLine($"{damageBlocked.Owner?.Name ?? "An unknown source"}'s {damageBlocked.EffectName} blocked {damageBlocked.Blocked} damage.", Color.LightBlue);
                break;
            case CombatEvent.ElementTrait trait:
            {
                string change = trait.Change > 0 ? $"+{trait.Change}" : trait.Change.ToString();
                string label = trait.Percent >= 0 ? "weakness" : "resistance";
                fightFeed.AddLine($"{trait.Target?.Name}'s {trait.Element} {label}: {change} damage.");
                break;
            }
            case CombatEvent.CriticalHit crit:
                fightFeed.AddLine($"Critical hit! {crit.Attacker.Name} hits {crit.Target.Name} for {crit.Multiplier * 100:0.##}% damage.", Color.Yellow);
                break;
            case CombatEvent.HealingDealt healingRecord:
                fightFeed.AddLine($"{healingRecord.Healer.Name} healed {healingRecord.Target.Name} for {healingRecord.Amount} HP.", Color.Green);
                break;
            case CombatEvent.GenericMessage genericMessage:
                fightFeed.AddLine(genericMessage.Message);
                break;

            case CombatEvent.EffectExpired effectExpired:
                fightFeed.AddLine($"{effectExpired.Target.Name}'s {effectExpired.EffectName} expired.", Color.Gray);
                break;

            case CombatEvent.EntityDied entityDied:
                fightFeed.AddLine(DeathMessage(entityDied));
                break;

            case CombatEvent.Summoned summoned:
                // default only. Per summon: CastMessage on the spell in SpellRegistry, or SummonerBehavior.Message for AI
                fightFeed.AddLine(summoned.Message ?? $"{summoned.Owner.Name} summoned {summoned.Summon.Name}.", Color.Blue);
                break;

            case CombatEvent.FightEnded fightEnded:
                bool victory = fightEnded.Outcome == CombatOutcome.VICTORY;
                fightFeed.AddLine($"{(victory ? "Victory!" : "Defeat!")} ({fightEnded.Reason})", victory ? Color.Green : Color.Red);
                break;
        }
    }

    /// <summary>
    /// Picked at random for every death. {target} is who died, {killer} who or what killed them, {source} what they were killed with.
    /// TODO: These will be read from a file later.
    /// </summary>
    private static readonly string[] deathMessages =
    [
        "{target} was killed by {killer}.",
        "{target} was eviscerated by {killer}'s {source}.",
        "{target} was annihilated by {killer}.",
        "{target} was obliterated by {killer}'s {source}.",
        "{target} is no longer among us.",
        "{target} was not the imposter.",
        "The funeral wake for {target} is next week, {killer} is invited.",
        "Call an ambulance! But not for {killer}.",
        "{target} was iced by {killer}.",
        "{target} got murked.",
        "{target} had their home remodeled.",
        "Good shot, {killer}.",
        "{killer} got the best of {target}.",
        "Nice move by {killer}. This match is just about over.",
        "Here lies {target}.",
    ];

    /// <summary>
    /// Same as deathMessages, but used when the killing blow was a critical hit.
    /// </summary>
    private static readonly string[] critDeathMessages =
    [
        "Random crits and fair and balanced.",
        "An Unplanned Perilous Strike! {target} was obliterated by {killer}'s {source}.",
        "Holy shit!",
        "Excellent!",
        "{target} experienced Rapid Unplanned Disassembly.",
        "CRITICAL SHIT!!",
    ];

    private static string DeathMessage(CombatEvent.EntityDied died)
    {
        DamageRecord blow = died.KillingBlow;

        // poison and the like have no attacker, so the effect gets the credit
        string killer = blow?.Attacker?.Name ?? blow?.Source ?? "something";
        string source = blow?.Source ?? "something";

        // crit kills get their own lines
        string[] messages = blow?.Critical == true ? critDeathMessages : deathMessages;

        return messages[Random.Shared.Next(messages.Length)]
            .Replace("{target}", died.Target.Name)
            .Replace("{killer}", killer)
            .Replace("{source}", source);
    }
}
