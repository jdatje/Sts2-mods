using Count.CountCode.Powers;
using Count.CountCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Count.CountCode.Blood;

/// <summary>Something that reacts to the Count's healing, Blood or Bleed (powers and relics).</summary>
public interface ICountListener
{
    /// <summary>After Lifesteal (or another Drain) healed and/or gave Blood. <paramref name="amount"/> = total drained.</summary>
    Task AfterDrain(PlayerChoiceContext ctx, int amount) => Task.CompletedTask;
    /// <summary>After Blood was spent.</summary>
    Task AfterBloodSpent(PlayerChoiceContext ctx, int spent) => Task.CompletedTask;
    /// <summary>After Bleed you applied dealt damage at the start of the enemies' turn.</summary>
    Task AfterBleedTick(PlayerChoiceContext ctx, Creature enemy, int damage) => Task.CompletedTask;
}

/// <summary>
/// The Count's rules in one place.
/// <list type="bullet">
/// <item><b>Lifesteal X</b>: each attack hit that deals unblocked damage heals X (LifestealPower).</item>
/// <item><b>Healing cap</b>: a Drain can't take you above the HP you started the combat with; the rest becomes Blood.</item>
/// <item><b>Blood</b>: a resource for this combat only, max 20 (BloodPower).</item>
/// <item><b>Bleed</b>: enemy debuff; at the start of the enemies' turn it deals its amount, triggers your Lifesteal once, then goes down by 1.</item>
/// <item><b>Wounded</b>: at or below half your Max HP.</item>
/// </list>
/// All of this only reads and changes game state through the normal commands, so it stays in sync in co-op.
/// </summary>
public static class CountCmd
{
    public const int BaseBloodCap = 20;

    /// <summary>HP at the start of the current combat, per creature, with the combat it belongs to.</summary>
    private static readonly Dictionary<Creature, (object combat, int hp)> StartHp = [];

    public static void RecordStartHp(Creature c, bool overwrite)
    {
        var combat = (object?)c.CombatState ?? c;
        if (!overwrite && StartHp.TryGetValue(c, out var s) && ReferenceEquals(s.combat, combat)) return;
        StartHp[c] = (combat, c.CurrentHp);
    }

    /// <summary>Highest HP a Drain can heal you to this combat.</summary>
    public static int HealCap(Creature c)
    {
        RecordStartHp(c, overwrite: false);
        return Math.Min(c.MaxHp, StartHp[c].hp);
    }

    public static bool Wounded(Creature c) => c.CurrentHp * 2 <= c.MaxHp;

    public static int Lifesteal(Creature c) => c.GetPowerAmount<LifestealPower>();
    public static int Blood(Creature c) => c.GetPowerAmount<BloodPower>();

    public static int BloodCap(Creature c) =>
        BaseBloodCap
        + (c.HasPower<BloodReservePower>() ? 10 : 0)
        + (c.HasPower<ElderBloodPower>() ? 10 : 0);

    private static IEnumerable<ICountListener> Listeners(Creature c)
    {
        foreach (var p in c.Powers.OfType<ICountListener>().ToList()) yield return p;
        if (c.Player != null)
            foreach (var r in c.Player.Relics.OfType<ICountListener>().ToList()) yield return r;
    }

    /// <summary>
    /// Heal <paramref name="amount"/> up to the healing cap; what doesn't fit becomes Blood.
    /// Crimson Hunger (while Wounded) and Bloodlust double it.
    /// </summary>
    public static async Task Drain(PlayerChoiceContext ctx, Creature c, int amount)
    {
        if (amount <= 0 || c.IsDead) return;
        if (c.HasPower<CrimsonHungerPower>() && Wounded(c)) amount *= 2;
        if (c.HasPower<BloodlustPower>()) amount *= 2;

        var room = Math.Max(0, HealCap(c) - c.CurrentHp);
        var heal = Math.Min(amount, room);
        var over = amount - heal;
        if (heal > 0) await CreatureCmd.Heal(c, heal);
        if (over > 0) await GainBlood(ctx, c, over);
        foreach (var l in Listeners(c)) await l.AfterDrain(ctx, amount);
    }

    /// <summary>Drain once per hit that dealt unblocked damage, X = Lifesteal. Used for damage that isn't a normal attack.</summary>
    public static async Task LifestealHits(PlayerChoiceContext ctx, Creature c, int hits)
    {
        var ls = Lifesteal(c);
        for (var i = 0; i < hits && ls > 0; i++) await Drain(ctx, c, ls);
    }

    public static async Task GainBlood(PlayerChoiceContext ctx, Creature c, int amount)
    {
        if (amount <= 0 || c.IsDead) return;
        var add = Math.Min(amount, BloodCap(c) - Blood(c));
        if (add > 0) await PowerCmd.Apply<BloodPower>(ctx, c, add, c, null);
    }

    /// <summary>Spend up to <paramref name="max"/> Blood (all of it if null). Returns how much was spent.</summary>
    public static async Task<int> SpendBlood(PlayerChoiceContext ctx, Creature c, int? max = null)
    {
        var have = Blood(c);
        var spend = Math.Min(have, max ?? have);
        if (spend <= 0) return 0;
        var p = c.GetPower<BloodPower>()!;
        if (spend >= have) await PowerCmd.Remove(p);
        else await PowerCmd.ModifyAmount(ctx, p, -spend, c, null, silent: true);
        foreach (var l in Listeners(c)) await l.AfterBloodSpent(ctx, spend);
        return spend;
    }

    /// <summary>Apply Bleed, plus Bloodhound and Count's Signet.</summary>
    public static async Task Bleed(PlayerChoiceContext ctx, Creature target, int amount, Creature applier, CardModel? source)
    {
        if (amount <= 0 || target.IsDead) return;
        amount += applier.GetPowerAmount<BloodhoundPower>();
        if (applier.Player?.Relics.OfType<CountsSignet>().Any() == true) amount += CountsSignet.Extra;
        await PowerCmd.Apply<BleedPower>(ctx, target, amount, applier, source);
    }

    /// <summary>The Count hurts himself (Blood Price, Hunger...): unblockable, unpowered HP loss.</summary>
    /// <remarks>Same call as the other mods' (Golem, Card Sharp) LoseHp: the card overload with DamageProps.cardHpLoss.
    /// Passing the Count as the dealer of damage to himself made the card hang (Blood Price stuck on screen).</remarks>
    public static Task LoseHp(PlayerChoiceContext ctx, Creature c, int amount, CardModel? source)
    {
        if (amount <= 0) return Task.CompletedTask;
        return source != null
            ? CreatureCmd.Damage(ctx, c, amount, DamageProps.cardHpLoss, source)
            : CreatureCmd.Damage(ctx, c, amount, ValueProp.Unblockable | ValueProp.Unpowered, (Creature?)null, null);
    }

    /// <summary>Count damage results: (unblocked total, hits that got through).</summary>
    public static (int total, int hits) Unblocked(IEnumerable<DamageResult> results)
    {
        int total = 0, hits = 0;
        foreach (var r in results)
        {
            if (r.UnblockedDamage <= 0) continue;
            total += r.UnblockedDamage;
            hits++;
        }
        return (total, hits);
    }

    /// <summary>Unpowered damage to all enemies that still triggers Lifesteal once per hit that gets through (Blood Moon, Bloodstorm).</summary>
    public static async Task DrainingDamage(PlayerChoiceContext ctx, Creature dealer, IEnumerable<Creature> targets, int amount)
    {
        var list = targets.Where(t => t.IsAlive).ToList();
        if (list.Count == 0 || amount <= 0) return;
        var results = await CreatureCmd.Damage(ctx, list, amount, ValueProp.Unpowered, dealer, null);
        await LifestealHits(ctx, dealer, Unblocked(results).hits);
    }

    public static async Task GainStrength(PlayerChoiceContext ctx, Creature c, int amount)
    {
        if (amount != 0) await PowerCmd.Apply<StrengthPower>(ctx, c, amount, c, null);
    }
}
