using Count.CountCode.Blood;
using Count.CountCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Count.CountCode.Powers;

/// <summary>Simple stacking buff with helpers.</summary>
public abstract class SimpleCountPower : CountPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected bool Mine(Player player) => player == Owner.Player;
    protected bool MyTurnSide(CombatSide side) => side == Owner.Side;
}

// ================= Core =================

/// <summary>Lifesteal X: whenever your attack deals unblocked damage, heal X per hit (capped; the rest becomes Blood).</summary>
public sealed class LifestealPower : SimpleCountPower
{
    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        CountCmd.RecordStartHp(Owner, overwrite: false);
        return Task.CompletedTask;
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || target == Owner || target.Side == Owner.Side) return;
        if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered)) return;
        if (result.UnblockedDamage <= 0) return;
        await CountCmd.Drain(ctx, Owner, Amount);
    }
}

/// <summary>Blood: what Lifesteal couldn't heal. Spent by cards. Max 20 (more with Blood Reserve / Elder Blood). Gone after combat.</summary>
public sealed class BloodPower : SimpleCountPower;

/// <summary>Debuff. At the start of the enemies' turn: take X damage, the applier's Lifesteal triggers once, then X goes down by 1.</summary>
public sealed class BleedPower : CountPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext ctx, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != Owner.Side || Owner.IsDead || Amount <= 0) return;
        Flash();
        var dealer = Applier is { IsAlive: true } a ? a : null;
        var results = await CreatureCmd.Damage(ctx, Owner, Amount, ValueProp.Unblockable | ValueProp.Unpowered, dealer, null);
        var (dealt, hits) = CountCmd.Unblocked(results);
        if (dealer != null && hits > 0)
        {
            await CountCmd.LifestealHits(ctx, dealer, 1);
            foreach (var p in dealer.Powers.OfType<ICountListener>().ToList()) await p.AfterBleedTick(ctx, Owner, dealt);
        }
        if (Owner.IsDead) return;
        if (dealer?.HasPower<NightEternalPower>() == true) return;
        if (Amount <= 1) await PowerCmd.Remove(this);
        else await PowerCmd.ModifyAmount(ctx, this, -1, null, null, silent: true);
    }
}

/// <summary>This turn, Lifesteal heals double (Bloodlust). Removed at the end of your turn.</summary>
public sealed class BloodlustPower : CountPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == Owner.Side) await PowerCmd.Remove(this);
    }
}

/// <summary>Enemy debuff from Enthrall: X Strength was taken this turn; it comes back at the start of your next turn.</summary>
public sealed class EnthralledPower : CountPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext ctx, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == Owner.Side || Owner.IsDead) return;
        var amount = Amount;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<StrengthPower>(ctx, Owner, amount, Owner, null, silent: true);
    }
}

// ================= Uncommon powers =================

/// <summary>Thirst: card gives Lifesteal directly; no own power needed.</summary>

/// <summary>At the end of your turn, gain Block equal to half your Blood (X = how many times; stacking copies add up).</summary>
public sealed class SanguineArmorPower : SimpleCountPower
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!MyTurnSide(side)) return;
        var block = CountCmd.Blood(Owner) / 2 * Amount;
        if (block <= 0) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
    }
}

/// <summary>Whenever you apply Bleed, apply X more (read in CountCmd.Bleed).</summary>
public sealed class BloodhoundPower : SimpleCountPower;

/// <summary>At the start of your turn, if Wounded, draw X cards.</summary>
public sealed class NightHunterPower : SimpleCountPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!Mine(player) || !CountCmd.Wounded(Owner)) return;
        Flash();
        await CardPileCmd.Draw(ctx, Amount, player);
    }
}

/// <summary>Whenever your Lifesteal heals, the ally with the lowest HP heals X. Solo: gain X Blood instead.</summary>
public sealed class SharedHungerPower : SimpleCountPower, ICountListener
{
    public async Task AfterDrain(PlayerChoiceContext ctx, int amount)
    {
        var allies = (CombatState?.PlayerCreatures ?? []).Where(c => c != Owner && c.IsAlive && c.CurrentHp < c.MaxHp).ToList();
        if (allies.Count == 0)
        {
            if (CombatState?.Players.Count > 1) return;
            await CountCmd.GainBlood(ctx, Owner, Amount);
            return;
        }
        var low = allies.OrderBy(c => c.CurrentHp).First();
        Flash();
        await CreatureCmd.Heal(low, Amount);
    }
}

/// <summary>Max Blood +10. At the start of your turn, gain X Blood.</summary>
public sealed class BloodReservePower : SimpleCountPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!Mine(player)) return;
        Flash();
        await CountCmd.GainBlood(ctx, Owner, Amount);
    }
}

/// <summary>Whenever your Bleed deals damage, gain X Blood.</summary>
public sealed class BloodScentPower : SimpleCountPower, ICountListener
{
    public async Task AfterBleedTick(PlayerChoiceContext ctx, Creature enemy, int damage)
    {
        Flash();
        await CountCmd.GainBlood(ctx, Owner, Amount);
    }
}

/// <summary>Whenever you lose HP from one of your own cards, gain X Strength.</summary>
public sealed class PainFeedsPower : SimpleCountPower
{
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer != Owner || cardSource == null || result.UnblockedDamage <= 0) return;
        Flash();
        await CountCmd.GainStrength(ctx, Owner, Amount);
    }
}

/// <summary>At the start of your turn, add X Bats to your hand.</summary>
public sealed class FamiliarPower : SimpleCountPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!Mine(player)) return;
        Flash();
        await CardPileCmd.AddToCombatAndPreview<Bat>(Owner, PileType.Hand, Amount, player);
    }
}

/// <summary>At the end of your turn, deal X damage to ALL enemies. Each hit that gets through triggers Lifesteal.</summary>
public sealed class BloodMoonPower : SimpleCountPower
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!MyTurnSide(side)) return;
        Flash();
        await CountCmd.DrainingDamage(ctx, Owner, CombatState?.HittableEnemies ?? [], Amount);
    }
}

// ================= Rare powers =================

/// <summary>While Wounded, Lifesteal heals double (read in CountCmd.Drain).</summary>
public sealed class CrimsonHungerPower : CountPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>The first time Lifesteal heals you each turn, gain X Strength.</summary>
public sealed class FeastPower : SimpleCountPower, ICountListener
{
    private int _lastRound = -1;
    public async Task AfterDrain(PlayerChoiceContext ctx, int amount)
    {
        var round = CombatState?.RoundNumber ?? 0;
        if (round == _lastRound) return;
        _lastRound = round;
        Flash();
        await CountCmd.GainStrength(ctx, Owner, Amount);
    }
}

/// <summary>Whenever any player loses HP, gain that much Blood (X = copies).</summary>
public sealed class BloodBondPower : SimpleCountPower
{
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!target.IsPlayer || result.UnblockedDamage <= 0 || Owner.IsDead) return;
        Flash();
        await CountCmd.GainBlood(ctx, Owner, result.UnblockedDamage * Amount);
    }
}

/// <summary>Max Blood +10 (read in CountCmd.BloodCap). The Lifesteal comes from the card.</summary>
public sealed class ElderBloodPower : CountPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>Bleed you apply no longer goes down (read in BleedPower).</summary>
public sealed class NightEternalPower : CountPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>Whenever you spend Blood, draw X cards (at most 3 times per turn).</summary>
public sealed class BloodEnginePower : SimpleCountPower, ICountListener
{
    private int _round = -1, _times;
    public async Task AfterBloodSpent(PlayerChoiceContext ctx, int spent)
    {
        var round = CombatState?.RoundNumber ?? 0;
        if (round != _round) { _round = round; _times = 0; }
        if (_times >= 3 || Owner.Player == null) return;
        _times++;
        Flash();
        await CardPileCmd.Draw(ctx, Amount, Owner.Player);
    }
}

/// <summary>Whenever you lose HP from one of your own cards, gain X Blood.</summary>
public sealed class ExquisitePainPower : SimpleCountPower
{
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer != Owner || cardSource == null || result.UnblockedDamage <= 0) return;
        Flash();
        await CountCmd.GainBlood(ctx, Owner, Amount);
    }
}

/// <summary>Bats deal X more damage. At the start of your turn, add a Bat to your hand.</summary>
public sealed class SwarmLordPower : SimpleCountPower
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource) =>
        dealer == Owner && cardSource is Bat ? Amount : 0;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!Mine(player)) return;
        Flash();
        await CardPileCmd.AddToCombatAndPreview<Bat>(Owner, PileType.Hand, 1, player);
    }
}

/// <summary>Whenever Lifesteal heals you, deal X damage to a random enemy (this doesn't trigger Lifesteal).</summary>
public sealed class BloodstormPower : SimpleCountPower, ICountListener
{
    public async Task AfterDrain(PlayerChoiceContext ctx, int amount)
    {
        var enemies = CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? [];
        if (enemies.Count == 0 || Owner.Player == null) return;
        var target = enemies[Owner.Player.RunState.Rng.CombatTargets.NextInt(0, enemies.Count)];
        Flash();
        await CreatureCmd.Damage(ctx, target, Amount, ValueProp.Unpowered, Owner, null);
    }
}
