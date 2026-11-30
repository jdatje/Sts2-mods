using BaseLib.Utils;
using Count.CountCode.Blood;
using Count.CountCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Count.CountCode.Cards;

// ================= Uncommon: powers =================

/// <summary>+1(2) Lifesteal.</summary>
public sealed class Thirst : CountPowerCard<LifestealPower>
{
    public Thirst() : base(1, CardRarity.Uncommon, 1, 1) { }
}

public sealed class SanguineArmor : CountPowerCard<SanguineArmorPower>
{
    public SanguineArmor() : base(1, CardRarity.Uncommon, 1, 0, -1) { }
}

public sealed class Bloodhound : CountPowerCard<BloodhoundPower>
{
    public Bloodhound() : base(1, CardRarity.Uncommon, 1, 1) { }
}

public sealed class NightHunter : CountPowerCard<NightHunterPower>
{
    public NightHunter() : base(1, CardRarity.Uncommon, 1, 1) { }
}

/// <summary>Co-op.</summary>
public sealed class SharedHunger : CountPowerCard<SharedHungerPower>
{
    public SharedHunger() : base(1, CardRarity.Uncommon, 1, 1) { }
}

public sealed class BloodReserve : CountPowerCard<BloodReservePower>
{
    public BloodReserve() : base(1, CardRarity.Uncommon, 2, 1) { }
}

public sealed class BloodScent : CountPowerCard<BloodScentPower>
{
    public BloodScent() : base(1, CardRarity.Uncommon, 2, 1) { }
}

public sealed class PainFeeds : CountPowerCard<PainFeedsPower>
{
    public PainFeeds() : base(1, CardRarity.Uncommon, 1, 1) { }
}

public sealed class Familiar : CountPowerCard<FamiliarPower>
{
    public Familiar() : base(1, CardRarity.Uncommon, 1, 0, -1) { }
}

public sealed class BloodMoon : CountPowerCard<BloodMoonPower>
{
    public BloodMoon() : base(2, CardRarity.Uncommon, 3, 1) { }
}

// ================= Uncommon: attacks =================

/// <summary>Deal 2(3) damage per Blood, then spend all Blood.</summary>
public sealed class Exsanguinate : CountCard
{
    public Exsanguinate() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithCalculatedDamage(0, 2, BloodOf, bonusUpgrade: 1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await SpendBlood(ctx); }
}

/// <summary>Deal 4(6). Double the target's Bleed.</summary>
public sealed class OpenVein : CountCard
{
    public OpenVein() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(4, 2); WithTip(CountKeywords.Bleed); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (play.Target is { IsAlive: true } t && t.GetPowerAmount<BleedPower>() is var b and > 0)
            await PowerCmd.Apply<BleedPower>(ctx, t, b, Me, this);
    }
}

public sealed class Frenzy : CountCard
{
    public Frenzy() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(4); WithVar("Hits", 5, 1); WithTip(CountKeywords.Lifesteal); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, V("Hits"));
}

public sealed class Bloodrush : CountCard
{
    public Bloodrush() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(6, 3); WithEnergy(1); WithTip(CountKeywords.Wounded); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var wounded = Wounded;
        await Hit(ctx, play);
        if (wounded) await Energy(V("Energy"));
    }
}

/// <summary>Deal 8(11) to ALL enemies. Gain 2(3) Blood per enemy hit.</summary>
public sealed class Reap : CountCard
{
    public Reap() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    { WithDamage(8, 3); WithVar("Blood", 2, 1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var (_, hits) = await Hit(ctx, play);
        await GainBlood(ctx, V("Blood") * hits);
    }
}

/// <summary>Deal 9(12). Lifesteal triggers twice for this hit.</summary>
public sealed class CrimsonFang : CountCard
{
    public CrimsonFang() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(9, 3); WithTip(CountKeywords.Lifesteal); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var (_, hits) = await Hit(ctx, play);
        if (hits > 0) await CountCmd.LifestealHits(ctx, Me, 1);
    }
}

public sealed class FinalEmbrace : CountCard
{
    public FinalEmbrace() : base(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(24, 8); WithVar("Blood", 10); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (play.Target is { IsDead: true }) await GainBlood(ctx, V("Blood"));
    }
}

public sealed class SerratedClaws : CountCard
{
    public SerratedClaws() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(3, 1); WithPower<BleedPower>(4, 2); WithTip(CountKeywords.Bleed); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play, 2); await Bleed(ctx, play.Target, V("BleedPower")); }
}

public sealed class Bloodboil : CountCard
{
    public Bloodboil() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    { WithVar("Hp", 3); WithDamage(7, 3); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await LoseHp(ctx, V("Hp")); await Hit(ctx, play); }
}

public sealed class ThrillOfTheHunt : CountCard
{
    public ThrillOfTheHunt() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithDamage(4, 2); WithCards(1); WithTip(CountKeywords.Wounded); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await Draw(ctx, V("Cards") + (Wounded ? 1 : 0)); }
}

// ================= Uncommon: skills =================

public sealed class MistForm : CountCard
{
    public MistForm() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    { WithPower<BufferPower>(1); WithKeywords(CardKeyword.Exhaust); WithCostUpgradeBy(-1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<BufferPower>(ctx);
}

/// <summary>Co-op. The target player gains 6(9) Vigor.</summary>
public sealed class DarkGift : CountCard
{
    public DarkGift() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
    { WithPower<VigorPower>(8, 3); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        PowerCmd.Apply<VigorPower>(ctx, PlayerTarget(play), V("VigorPower"), Me, this);
}

public sealed class Sacrament : CountCard
{
    public Sacrament() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    { WithVar("Hp", 6); WithVar("Blood", 10, 4); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await LoseHp(ctx, V("Hp")); await GainBlood(ctx, V("Blood")); }
}

public sealed class Hypnotize : CountCard
{
    public Hypnotize() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
    { WithPower<WeakPower>(2, 1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => DebuffAll<WeakPower>(ctx);
}

/// <summary>Spend up to 8(12) Blood. Gain that much Block.</summary>
public sealed class CrimsonVeil : CountCard
{
    public CrimsonVeil() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    { WithVar("Max", 8, 4); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var spent = await SpendBlood(ctx, V("Max"));
        if (spent > 0) await GainBlock(Me, spent, play);
    }
}

public sealed class SeekPrey : CountCard
{
    public SeekPrey() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithCards(2, 1); WithPower<BleedPower>(2); WithTip(CountKeywords.Bleed); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await DrawCards(ctx); await Bleed(ctx, play.Target, V("BleedPower")); }
}

public sealed class CoffinRest : CountCard
{
    public CoffinRest() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    { WithVar("Blood", 8, 4); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await GainBlood(ctx, V("Blood")); await Buff<RetainHandPower>(ctx, 1); }
}

/// <summary>Spend 5 Blood: gain 1 energy and draw 1(2).</summary>
public sealed class BloodTithe : CountCard
{
    public BloodTithe() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    { WithVar("Price", 5); WithEnergy(1); WithCards(1, 1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Blood < V("Price")) return;
        await SpendBlood(ctx, V("Price"));
        await Energy(V("Energy"));
        await DrawCards(ctx);
    }
}

public sealed class SanguineRite : CountCard
{
    public SanguineRite() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    { WithKeyword(CardKeyword.Exhaust, UpgradeType.Remove); WithTip(CountKeywords.Blood); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => GainBlood(ctx, Blood);
}

/// <summary>An enemy loses 6(9) Strength until your next turn.</summary>
public sealed class Enthrall : CountCard
{
    public Enthrall() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
    { WithVar("Str", 6, 3); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { IsAlive: true } t) return;
        var before = t.GetPowerAmount<StrengthPower>();
        await PowerCmd.Apply<StrengthPower>(ctx, t, -V("Str"), Me, this);
        // Only give back what was really taken (Artifact can block it).
        var lost = before - t.GetPowerAmount<StrengthPower>();
        if (lost > 0) await PowerCmd.Apply<EnthralledPower>(ctx, t, lost, Me, this);
    }
}
