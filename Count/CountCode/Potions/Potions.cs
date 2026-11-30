using Count.CountCode.Blood;
using Count.CountCode.Cards;
using Count.CountCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Count.CountCode.Potions;

/// <summary>Common. Gain 10 Blood.</summary>
public sealed class VialOfBlood : CountPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => CountCmd.GainBlood(ctx, Owner.Creature, 10);
}

/// <summary>Uncommon. Add 4 Bats to your hand.</summary>
public sealed class BatInABottle : CountPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) =>
        CardPileCmd.AddToCombatAndPreview<Bat>(Owner.Creature, PileType.Hand, 4, Owner);
}

/// <summary>Rare. Gain 2 Lifesteal this combat.</summary>
public sealed class ElixirOfNight : CountPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) =>
        PowerCmd.Apply<LifestealPower>(ctx, Owner.Creature, 2, Owner.Creature, null);
}
