using BaseLib.Cards.Variables;
using BaseLib.Extensions;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Cards.Tokens;

public class StarShardSlash : AstesiaTokenCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(2m, 3m), ValueProp.Move),
        new DynamicVar("HpLoss", AstesiaBalanceMode.Pick(2m, 3m)),
        new DynamicVar("Fragile", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public StarShardSlash() : base(0, CardType.Attack, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext,
            this,
            cardPlay,
            cardPlay.Target,
            DynamicVars.Damage.BaseValue,
            forcePenetrate: false);
        if (!cardPlay.Target.IsDead)
        {
            await AstesiaCombatHelper.CauseHpLossAsync(
                choiceContext,
                cardPlay.Target,
                DynamicVars["HpLoss"].BaseValue,
                Owner.Creature,
                this);
        }
        await AstesiaCombatHelper.ApplyAstralFragileAsync(
            choiceContext,
            cardPlay.Target,
            DynamicVars["Fragile"].IntValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars["HpLoss"].UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
    }
}

public class StarCurtain : AstesiaTokenCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(4m, 5m), ValueProp.Move),
        new CardsVar(1)
    ];

    public StarCurtain() : base(0, CardType.Skill, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (AstesiaBalanceMode.IsUnleashed && AstesiaTurnTracker.Get(Owner).HasAttackedThisTurn)
        {
            await CardPileCmd.Draw(choiceContext, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
    }
}

public class GlimmerRevelation : AstesiaTokenCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ScryVar(2m),
        new CardsVar(1)
    ];

    public GlimmerRevelation() : base(0, CardType.Skill, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        await CardPileCmd.Draw(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Scry().UpgradeValueBy(1m);
    }
}

public class SignFragment : AstesiaTokenCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Orbit", AstesiaBalanceMode.Pick(0m, 1m))];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public SignFragment() : base(0, CardType.Skill, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        int orbit = DynamicVars["Orbit"].IntValue;
        if (orbit > 0)
        {
            await AstesiaCombatHelper.GainStarOrbitAsync(
                choiceContext,
                Owner.Creature,
                orbit,
                Owner.Creature,
                this);
        }
        await AstesiaCombatHelper.RollAndSetConstellationAsync(
            choiceContext,
            Owner,
            allowPolaris: false,
            polarisChance: 0f,
            mustDifferFromCurrent: true,
            replaceExisting: true,
            notifySwitch: true,
            cardSource: this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Orbit"].UpgradeValueBy(1m);
    }
}

public class MeteorAfterglow : AstesiaTokenCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(AstesiaBalanceMode.Pick(3m, 4m), ValueProp.Move)];

    public MeteorAfterglow() : base(0, CardType.Attack, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AstesiaCombatHelper.ExecutePenetratingAoeAttackAsync(
            choiceContext,
            this,
            cardPlay,
            DynamicVars.Damage.BaseValue,
            forcePenetrate: false);

        List<CardModel> reducible = PileType.Hand.GetPile(Owner).Cards
            .Where(c => c != this && c.EnergyCost.GetResolved() > 0)
            .ToList();
        if (reducible.Count > 0)
        {
            CardModel picked = Owner.RunState.Rng.CombatCardSelection.NextItem(reducible)!;
            picked.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}
