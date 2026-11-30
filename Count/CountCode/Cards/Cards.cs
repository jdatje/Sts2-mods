using BaseLib.Utils;
using Count.CountCode.Blood;
using Count.CountCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Count.CountCode.Cards;

// ================= Basic =================

public sealed class StrikeCount : CountCard
{
    public StrikeCount() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    { WithDamage(6, 3); WithTags(CardTag.Strike); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

/// <summary>Deal 5(7). If it gets through, heal 1(2) more.</summary>
public sealed class Bite : CountCard
{
    public Bite() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    { WithDamage(5, 2); WithVar("Extra", 1, 1); WithTip(CountKeywords.Lifesteal); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var (_, hits) = await Hit(ctx, play);
        if (hits > 0) await Drain(ctx, V("Extra"));
    }
}

public sealed class Mesmerize : CountCard
{
    public Mesmerize() : base(1, CardType.Skill, CardRarity.Basic, TargetType.AnyEnemy)
    { WithPower<WeakPower>(2, 1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Debuff<WeakPower>(ctx, play);
}

// ================= Common: attacks =================

public sealed class FlurryOfFangs : CountCard
{
    public FlurryOfFangs() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(2); WithVar("Hits", 4, 1); WithTip(CountKeywords.Lifesteal); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, V("Hits"));
}

/// <summary>Deal 10(14). Heal half the damage that got through.</summary>
public sealed class Siphon : CountCard
{
    public Siphon() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(10, 4); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var (total, _) = await Hit(ctx, play);
        await Drain(ctx, total / 2);
    }
}

public sealed class BloodPrice : CountCard
{
    public BloodPrice() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(12, 4); WithVar("Hp", 4); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await LoseHp(ctx, V("Hp")); await Hit(ctx, play); }
}

public sealed class Lacerate : CountCard
{
    public Lacerate() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(5, 2); WithPower<BleedPower>(3, 1); WithTip(CountKeywords.Bleed); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await Bleed(ctx, play.Target, V("BleedPower")); }
}

public sealed class Nightstalk : CountCard
{
    public Nightstalk() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(7, 3); WithTip(CountKeywords.Wounded); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, Wounded ? 2 : 1);
}

public sealed class Rend : CountCard
{
    public Rend() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(5, 2); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 2);
}

public sealed class ClawSweep : CountCard
{
    public ClawSweep() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
    { WithDamage(7, 3); WithTip(CountKeywords.Lifesteal); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

public sealed class Gorge : CountCard
{
    public Gorge() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(12, 4); WithVar("Blood", 4, 2); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await GainBlood(ctx, V("Blood")); }
}

public sealed class Sip : CountCard
{
    public Sip() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(3, 2); WithVar("Blood", 2, 1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await GainBlood(ctx, V("Blood")); }
}

public sealed class Pounce : CountCard
{
    public Pounce() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithDamage(8, 3); WithPower<VulnerablePower>(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Hit(ctx, play); await Debuff<VulnerablePower>(ctx, play); }
}

public sealed class Crunch : CountCard
{
    public Crunch() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    { WithCalculatedDamage(14, 6, WoundedOf, upgrade: 4); WithTip(CountKeywords.Wounded); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

// ================= Common: skills =================

public sealed class MistStep : CountCard
{
    public MistStep() : base(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
    { WithPower<WeakPower>(1); WithCards(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await DebuffAll<WeakPower>(ctx); await DrawCards(ctx); }
}

public sealed class Shroud : CountCard
{
    public Shroud() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    { WithVar("Blood", 6, 3); WithCards(1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await GainBlood(ctx, V("Blood")); await DrawCards(ctx); }
}

public sealed class Hunger : CountCard
{
    public Hunger() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    { WithVar("Hp", 2); WithCards(2, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await LoseHp(ctx, V("Hp")); await DrawCards(ctx); }
}

public sealed class OpenWound : CountCard
{
    public OpenWound() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    { WithVar("Hp", 3); WithEnergy(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await LoseHp(ctx, V("Hp")); await Energy(V("Energy")); }
}

public sealed class BatSwarm : CountCard
{
    public BatSwarm() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    { WithVar("Bats", 3, 1); WithTip(CountKeywords.BatTip); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => AddBats(V("Bats"));
}

public sealed class Dread : CountCard
{
    public Dread() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
    { WithPower<WeakPower>(1); WithPower<VulnerablePower>(1); WithCards(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Debuff<WeakPower>(ctx, play); await Debuff<VulnerablePower>(ctx, play); await DrawCards(ctx); }
}

/// <summary>Co-op. Spend all Blood; the target player gains that much Block.</summary>
public sealed class Transfusion : CountCard
{
    public Transfusion() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyAlly)
    { WithCostUpgradeBy(-1); WithTip(CountKeywords.Blood); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var spent = await SpendBlood(ctx);
        if (spent > 0) await GainBlock(PlayerTarget(play), spent, play);
    }
}

public sealed class ScentOfBlood : CountCard
{
    public ScentOfBlood() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
    { WithPower<BleedPower>(5, 2); WithTip(CountKeywords.Bleed); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Bleed(ctx, play.Target, V("BleedPower"));
}

/// <summary>Co-op. Lose 3 HP. The target player draws 2(3).</summary>
public sealed class BloodOffering : CountCard
{
    public BloodOffering() : base(0, CardType.Skill, CardRarity.Common, TargetType.AnyAlly)
    { WithVar("Hp", 3); WithCards(2, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await LoseHp(ctx, V("Hp"));
        var who = PlayerTarget(play).Player ?? Owner;
        await CardPileCmd.Draw(ctx, V("Cards"), who);
    }
}

public sealed class Glamour : CountCard
{
    public Glamour() : base(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
    { WithPower<WeakPower>(1, 1); WithCards(1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    { await Debuff<WeakPower>(ctx, play); await DrawCards(ctx); }
}
