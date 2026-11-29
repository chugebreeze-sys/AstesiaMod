using BaseLib.Cards.Variables;
using BaseLib.Extensions;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Cards.Common;

public class GlimmerSwordDance : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner.Creature.GetPowerAmount<StarOrbitPower>() > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(3m, ValueProp.Move),
        new BlockVar(3m, ValueProp.Move)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public GlimmerSwordDance() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        for (int i = 0; i < 3; i++)
        {
            if (cardPlay.Target.IsDead)
            {
                break;
            }
            await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
                choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);
        }

        if (Owner.Creature.GetPowerAmount<StarOrbitPower>() > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars.Block.UpgradeValueBy(1m);
    }
}

public class GuardStance : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaTurnTracker.Get(Owner).HasAttackedThisTurn;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(7m, 8m), ValueProp.Move),
        new DynamicVar("Orbit", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public GuardStance() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        if (AstesiaTurnTracker.Get(Owner).HasAttackedThisTurn)
        {
            await AstesiaCombatHelper.GainStarOrbitAsync(
                choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
    }
}

public class HiltLuminance : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Orbit", 1m),
        new DynamicVar("Bonus", 3m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<NextAttackBonusPower>()
    ];

    public HiltLuminance() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
        await PowerCmd.Apply<NextAttackBonusPower>(
            choiceContext, Owner.Creature, DynamicVars["Bonus"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Bonus"].UpgradeValueBy(2m);
    }
}

public class MeteorThrust : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(8m, 9m), ValueProp.Move),
        new DynamicVar("Fragile", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public MeteorThrust() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (!cardPlay.Target.IsDead)
        {
            await AstesiaCombatHelper.ApplyAstralFragileAsync(
                choiceContext, cardPlay.Target, DynamicVars["Fragile"].IntValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars["Fragile"].UpgradeValueBy(1m);
    }
}

public class StarlightBarrier : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(11m, 13m), ValueProp.Move),
        new DynamicVar("Weak", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>()];

    public StarlightBarrier() : base(2, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        if (CombatState != null)
        {
            foreach (Creature enemy in CombatState.HittableEnemies.ToList())
            {
                if (!enemy.IsDead)
                {
                    await PowerCmd.Apply<WeakPower>(
                        choiceContext, enemy, DynamicVars["Weak"].BaseValue, Owner.Creature, this);
                }
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(3m, 4m));
        DynamicVars["Weak"].UpgradeValueBy(1m);
    }
}

public class FateRoll : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(7m, 8m), ValueProp.Move),
        new DynamicVar("PolarisPct", AstesiaBalanceMode.Pick(10m, 15m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<PolarisSignPower>()];

    public FateRoll() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        float chance = (float)(DynamicVars["PolarisPct"].BaseValue / 100m);
        await AstesiaCombatHelper.RollAndSetConstellationAsync(
            choiceContext,
            Owner,
            allowPolaris: true,
            polarisChance: chance,
            mustDifferFromCurrent: true,
            replaceExisting: true,
            notifySwitch: true,
            cardSource: this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars["PolarisPct"].UpgradeValueBy(AstesiaBalanceMode.Pick(5m, 15m));
    }
}

public class PropheticVeil : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6m, ValueProp.Move),
        new ScryVar(2m),
        new CardsVar(1)
    ];

    public PropheticVeil() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);

        CardModel? topCard = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault();
        if (topCard != null && topCard.Type == CardType.Attack)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars.Scry().UpgradeValueBy(1m);
    }
}

public class ArchiveFiling : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(4m, ValueProp.Move),
        new CardsVar(2)
    ];

    public ArchiveFiling() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);

        CardModel? selected = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1),
            c => c != this,
            this)).FirstOrDefault();

        if (selected != null)
        {
            await CardPileCmd.Add(selected, PileType.Draw, CardPilePosition.Top);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}
