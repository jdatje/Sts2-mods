using BaseLib.Utils;
using Count.CountCode.Blood;
using Count.CountCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Count.CountCode.Cards;

// ================= Rare: powers =================

public sealed class CrimsonHunger : CountPowerCard<CrimsonHungerPower>
{
    public CrimsonHunger() : base(2, CardRarity.Rare, 1, 0, -1) { }
}

public sealed class Feast : CountPowerCard<FeastPower>
{
    public Feast() : base(3, CardRarity.Rare, 1, 0, -1) { }
}

/// <summary>Co-op (works solo too: your own HP loss counts).</summary>
public sealed class BloodBond : CountPowerCard<BloodBondPower>
{
    public BloodBond() : base(1, CardRarity.Rare, 1, 0, -1) { }
}

/// <summary>+2(3) Lifesteal and max Blood +10.</summary>
public sealed class ElderBlood : CountCard
{
    public ElderBlood() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self)
    { WithPower<LifestealPower>(2, 1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Buff<LifestealPower>(ctx); await Buff<ElderBloodPower>(ctx, 1); }
}

public sealed class NightEternal : CountPowerCard<NightEternalPower>
{
    public NightEternal() : base(1, CardRarity.Rare, 1, 0, -1) { }
}

public sealed class BloodEngine : CountPowerCard<BloodEnginePower>
{
    public BloodEngine() : base(1, CardRarity.Rare, 1, 1) { }
}

public sealed class ExquisitePain : CountPowerCard<ExquisitePainPower>
{
    public ExquisitePain() : base(1, CardRarity.Rare, 3, 2) { }
}

public sealed class SwarmLord : CountPowerCard<SwarmLordPower>
{
    public SwarmLord() : base(2, CardRarity.Rare, 3, 2) { }
}

public sealed class Bloodstorm : CountPowerCard<BloodstormPower>
{
    public Bloodstorm() : base(2, CardRarity.Rare, 2, 1) { }
}

// ================= Rare: attacks =================

public sealed class VampiricEmbrace : CountCard
{
    public VampiricEmbrace() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    { WithDamage(10, 4); WithPower<LifestealPower>(1); WithKeywords(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await Buff<LifestealPower>(ctx); }
}

public sealed class Massacre : CountCard
{
    public Massacre() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    { WithDamage(7, 2); WithTip(CountKeywords.Lifesteal); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 3);
}

/// <summary>Remove all Bleed from an enemy. Deal 3(4) damage per Bleed removed.</summary>
public sealed class BurstVeins : CountCard
{
    public BurstVeins() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    { WithVar("Mult", 3, 1); WithTip(CountKeywords.Bleed); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { IsAlive: true } t) return;
        var bleed = t.GetPowerAmount<BleedPower>();
        if (bleed <= 0) return;
        await PowerCmd.Remove<BleedPower>(t);
        await CommonActions.CardAttack(this, play, t, bleed * V("Mult"), ValueProp.Move).Execute(ctx);
    }
}

/// <summary>Deal 2(3) damage 3 times, plus once more for each Lifesteal you have.</summary>
public sealed class ThousandFangs : CountCard
{
    public ThousandFangs() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    { WithDamage(2, 1); WithTip(CountKeywords.Lifesteal); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 3 + Lifesteal);
}

/// <summary>Deal 1 damage for each HP you are missing.</summary>
public sealed class BloodiedFury : CountCard
{
    public BloodiedFury() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    { WithCalculatedDamage(0, 1, MissingHpOf); WithCostUpgradeBy(-1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

public sealed class NightTerror : CountCard
{
    public NightTerror() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    { WithDamage(12, 4); WithPower<WeakPower>(2); WithPower<VulnerablePower>(2); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        await Debuff<WeakPower>(ctx, play);
        await Debuff<VulnerablePower>(ctx, play);
    }
}

// ================= Rare: skills =================

public sealed class BecomeMist : CountCard
{
    public BecomeMist() : base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
    { WithPower<IntangiblePower>(1); WithKeywords(CardKeyword.Exhaust); WithCostUpgradeBy(-1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<IntangiblePower>(ctx);
}

/// <summary>Co-op. Every player gains 1(2) Lifesteal this combat.</summary>
public sealed class Kinship : CountCard
{
    public Kinship() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AllAllies)
    { WithPower<LifestealPower>(1, 1); WithKeywords(CardKeyword.Exhaust); WithTip(CountKeywords.Lifesteal); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var p in (CombatState?.PlayerCreatures ?? [Me]).Where(c => c.IsAlive).ToList())
            await PowerCmd.Apply<LifestealPower>(ctx, p, V("LifestealPower"), Me, this);
    }
}

/// <summary>Double the Bleed on ALL enemies.</summary>
public sealed class CrimsonTide : CountCard
{
    public CrimsonTide() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
    { WithKeyword(CardKeyword.Exhaust, UpgradeType.Remove); WithTip(CountKeywords.Bleed); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var e in Enemies.ToList())
            if (e.GetPowerAmount<BleedPower>() is var b and > 0)
                await PowerCmd.Apply<BleedPower>(ctx, e, b, Me, this);
    }
}

/// <summary>This turn, Lifesteal heals double.</summary>
public sealed class Bloodlust : CountCard
{
    public Bloodlust() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    { WithKeywords(CardKeyword.Retain); WithCostUpgradeBy(-1); WithTip(CountKeywords.Lifesteal); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<BloodlustPower>(ctx, 1);
}

public sealed class Midnight : CountCard
{
    public Midnight() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
    { WithVar("Hp", 6, -3); WithEnergy(2); WithCards(2); WithKeywords(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await LoseHp(ctx, V("Hp"));
        await Energy(V("Energy"));
        await DrawCards(ctx);
    }
}

/// <summary>Spend all Blood. Heal that much (up to the HP you started this combat with).</summary>
public sealed class CrimsonRebirth : CountCard
{
    public CrimsonRebirth() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
    { WithKeywords(CardKeyword.Exhaust); WithCostUpgradeBy(-1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var spent = await SpendBlood(ctx);
        var heal = Math.Min(spent, Math.Max(0, CountCmd.HealCap(Me) - Me.CurrentHp));
        if (heal > 0) await CreatureCmd.Heal(Me, heal);
    }
}

// ================= Token =================

/// <summary>Bat: 0-cost attack. Deal 3(5). Exhaust.</summary>
public sealed class Bat : CountCard
{
    public Bat() : base(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
    { WithDamage(3, 2); WithKeywords(CardKeyword.Exhaust); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}
