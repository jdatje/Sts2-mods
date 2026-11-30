using BaseLib.Utils;
using Count.CountCode.Blood;
using Count.CountCode.Character;
using Count.CountCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace Count.CountCode.Relics;

/// <summary>
/// The Count's starter relics (Fangs and its Ancient version Elder Fangs). At the start of each combat they
/// remember your HP (the healing cap) and on the first turn give Lifesteal.
/// </summary>
public abstract class FangsRelic : Visuals.AnimatedStarterRelic
{
    protected abstract int LifestealAmount { get; }
    protected virtual int StartBlood => 0;

    public override Task BeforeCombatStart()
    {
        CountCmd.RecordStartHp(Owner.Creature, overwrite: true);
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        await base.AfterPlayerTurnStart(ctx, player);
        if (player != Owner || Owner.Creature.CombatState?.RoundNumber != 1) return;
        Flash();
        await PowerCmd.Apply<LifestealPower>(ctx, Owner.Creature, LifestealAmount, Owner.Creature, null);
        if (StartBlood > 0) await CountCmd.GainBlood(ctx, Owner.Creature, StartBlood);
    }
}

/// <summary>Starter relic. Lifesteal 1.</summary>
[Pool(typeof(CountRelicPool))]
public sealed class Fangs : FangsRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override int LifestealAmount => 1;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<ElderFangs>();
}

/// <summary>Ancient (upgraded starter). Lifesteal 2; start each combat with 5 Blood.</summary>
[Pool(typeof(SharedRelicPool))]
public sealed class ElderFangs : FangsRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected override int LifestealAmount => 2;
    protected override int StartBlood => 5;
}

/// <summary>Common. Start each combat with 4 Blood.</summary>
public sealed class CrimsonChalice : CountRelic
{
    public const int Amount = 4;
    public override RelicRarity Rarity => RelicRarity.Common;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (player != Owner || Owner.Creature.CombatState?.RoundNumber != 1) return;
        Flash();
        await CountCmd.GainBlood(ctx, Owner.Creature, Amount);
    }
}

/// <summary>Uncommon. The first time each combat you become Wounded, gain 1 energy and draw 2 cards.</summary>
public sealed class BoneGoblet : CountRelic
{
    private bool _used;
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override Task BeforeCombatStart()
    {
        _used = false;
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext ctx, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_used || target != Owner.Creature || result.UnblockedDamage <= 0 || target.IsDead) return;
        if (!CountCmd.Wounded(target)) return;
        // Only when this hit crossed the line.
        if ((target.CurrentHp + result.UnblockedDamage) * 2 <= target.MaxHp) return;
        _used = true;
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
        await CardPileCmd.Draw(ctx, 2, Owner);
    }
}

/// <summary>Shop. Whenever you apply Bleed, apply 1 more (read in CountCmd.Bleed).</summary>
public sealed class CountsSignet : CountRelic
{
    public const int Extra = 1;
    public override RelicRarity Rarity => RelicRarity.Shop;
}
