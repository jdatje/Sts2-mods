using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Patches.Content;
using BaseLib.Utils;
using Count.CountCode.Blood;
using Count.CountCode.Character;
using Count.CountCode.Extensions;
using Count.CountCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Count.CountCode.Cards;

public static class CountKeywords
{
    [CustomEnum("Lifesteal")] [KeywordProperties(AutoKeywordPosition.None)] public static CardKeyword Lifesteal;
    [CustomEnum("Blood")] [KeywordProperties(AutoKeywordPosition.None)] public static CardKeyword Blood;
    [CustomEnum("Bleed")] [KeywordProperties(AutoKeywordPosition.None)] public static CardKeyword Bleed;
    [CustomEnum("Wounded")] [KeywordProperties(AutoKeywordPosition.None)] public static CardKeyword Wounded;
    [CustomEnum("Bat")] [KeywordProperties(AutoKeywordPosition.None)] public static CardKeyword BatTip;
}

/// <summary>Base class for the Count's cards: image paths plus short helpers for Lifesteal, Blood and Bleed.</summary>
[Pool(typeof(CountCardPool))]
public abstract class CountCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    ConstructedCardModel(cost, type, rarity, target)
{
    /// <summary>
    /// Co-op cards are built with AnyAlly. AnyAlly has no valid target in solo (and leaves out yourself in co-op),
    /// so: solo → Self, co-op → AnyPlayer (yourself or an ally).
    /// </summary>
    public override TargetType TargetType
    {
        get
        {
            var t = base.TargetType;
            if (t != TargetType.AnyAlly) return t;
            var players = Owner?.RunState?.Players.Count ?? 1;
            return players > 1 ? TargetType.AnyPlayer : TargetType.Self;
        }
    }

    protected Creature Me => Owner.Creature;
    protected bool Wounded => CountCmd.Wounded(Owner.Creature);
    protected int Blood => CountCmd.Blood(Owner.Creature);
    protected int Lifesteal => CountCmd.Lifesteal(Owner.Creature);

    /// <summary>For co-op cards: the chosen player, or yourself.</summary>
    protected Creature PlayerTarget(CardPlay play) => play.Target is { IsPlayer: true } t ? t : Me;

    // ---- Helpers for WithCalculatedDamage/Block ----
    protected static decimal BloodOf(CardModel c, Creature? _) => CountCmd.Blood(c.Owner.Creature);
    protected static decimal WoundedOf(CardModel c, Creature? _) => CountCmd.Wounded(c.Owner.Creature) ? 1 : 0;
    protected static decimal MissingHpOf(CardModel c, Creature? _) => c.Owner.Creature.MaxHp - c.Owner.Creature.CurrentHp;
    protected static decimal LifestealOf(CardModel c, Creature? _) => CountCmd.Lifesteal(c.Owner.Creature);

    // ---- Small helpers so card classes stay short ----

    /// <summary>Attack with the card's damage. Returns (unblocked total, hits that got through).</summary>
    protected async Task<(int total, int hits)> Hit(PlayerChoiceContext ctx, CardPlay play, int hits = 1)
    {
        var cmd = await CommonActions.CardAttack(this, play, hits).Execute(ctx);
        return CountCmd.Unblocked(cmd.Results.SelectMany(r => r));
    }

    protected Task Drain(PlayerChoiceContext ctx, int amount) => CountCmd.Drain(ctx, Me, amount);
    protected Task GainBlood(PlayerChoiceContext ctx, int amount) => CountCmd.GainBlood(ctx, Me, amount);
    protected Task<int> SpendBlood(PlayerChoiceContext ctx, int? max = null) => CountCmd.SpendBlood(ctx, Me, max);
    protected Task LoseHp(PlayerChoiceContext ctx, int amount) => CountCmd.LoseHp(ctx, Me, amount, this);
    protected async Task Bleed(PlayerChoiceContext ctx, Creature? target, int amount)
    {
        if (target != null) await CountCmd.Bleed(ctx, target, amount, Me, this);
    }
    protected async Task BleedAll(PlayerChoiceContext ctx, int amount)
    {
        foreach (var e in Enemies.ToList()) await CountCmd.Bleed(ctx, e, amount, Me, this);
    }
    protected Task AddBats(int n) => CardPileCmd.AddToCombatAndPreview<Bat>(Me, PileType.Hand, n, Owner);

    protected Task DrawCards(PlayerChoiceContext ctx) => CommonActions.Draw(this, ctx);
    protected Task Draw(PlayerChoiceContext ctx, int n) => CardPileCmd.Draw(ctx, n, Owner);
    protected async Task Debuff<T>(PlayerChoiceContext ctx, CardPlay play) where T : PowerModel
    {
        if (play.Target != null) await CommonActions.Apply<T>(ctx, play.Target, this);
    }
    protected async Task DebuffAll<T>(PlayerChoiceContext ctx) where T : PowerModel
    {
        if (Enemies.Count > 0) await CommonActions.Apply<T>(ctx, Enemies, this);
    }
    protected Task Buff<T>(PlayerChoiceContext ctx) where T : PowerModel => CommonActions.ApplySelf<T>(ctx, this);
    protected Task Buff<T>(PlayerChoiceContext ctx, decimal amount) where T : PowerModel =>
        PowerCmd.Apply<T>(ctx, Me, amount, Me, this);
    protected Task Energy(decimal amount) => PlayerCmd.GainEnergy(amount, Owner);
    protected Task<decimal> GainBlock(Creature who, decimal amount, CardPlay play) =>
        CreatureCmd.GainBlock(who, amount, ValueProp.Unpowered, play);
    protected IReadOnlyList<Creature> Enemies => CombatState?.HittableEnemies ?? (IReadOnlyList<Creature>)[];
    protected int V(string name) => DynamicVars[name].IntValue;

    //Normal art: 1000x760 (500x380 also works). Small variant: 250x190.
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.jpg".BigCardImagePath();
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.jpg".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.jpg".CardImagePath();
}

/// <summary>Base for simple power cards.</summary>
public abstract class CountPowerCard<T> : CountCard where T : PowerModel
{
    protected CountPowerCard(int cost, CardRarity rarity, int amount, int upgrade = 0, int costUpgrade = 0)
        : base(cost, CardType.Power, rarity, TargetType.Self)
    {
        WithPower<T>(amount, upgrade);
        if (costUpgrade != 0) WithCostUpgradeBy(costUpgrade);
    }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => await Buff<T>(ctx);
}
