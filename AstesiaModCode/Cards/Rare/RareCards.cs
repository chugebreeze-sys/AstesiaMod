using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Cards.Rare;

public class SwordIsStarlight : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(AstesiaBalanceMode.Pick(4m, 6m), ValueProp.Move)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public SwordIsStarlight() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);

        if (AstesiaBalanceMode.IsUnleashed)
        {
            int capBefore = AstesiaCombatHelper.GetSoftOrbitCap(Owner.Creature);
            int current = Owner.Creature.GetPowerAmount<StarOrbitPower>();
            int toFill = Math.Max(0, capBefore - current);
            if (toFill > 0)
            {
                await PowerCmd.Apply<StarOrbitPower>(choiceContext, Owner.Creature, toFill, Owner.Creature, this);
            }

            await PowerCmd.Apply<SwordIsStarlightPower>(
                choiceContext, Owner.Creature, DynamicVars.Block.BaseValue, Owner.Creature, this);
        }
        else
        {
            await PowerCmd.Apply<SwordIsStarlightPower>(
                choiceContext, Owner.Creature, DynamicVars.Block.BaseValue, Owner.Creature, this);
            await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner.Creature, 3, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
    }
}

public class GalaxySwordDomain : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.IsFullOrbit(Owner.Creature);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(6m, 9m), ValueProp.Move),
        new BlockVar(AstesiaBalanceMode.Pick(4m, 8m), ValueProp.Unpowered),
        new DynamicVar("PerOrbit", AstesiaBalanceMode.Pick(6m, 9m)),
        new DynamicVar("RetainOrbit", AstesiaBalanceMode.Pick(0m, 2m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public GalaxySwordDomain() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character.AttackAnimDelay);
        if (CombatState == null || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await using AttackContext attackContext = await AttackCommand.CreateContextAsync(CombatState, choiceContext, cardPlay);
        List<Creature> aoeTargets = CombatState.HittableEnemies.Where(e => !e.IsDead).ToList();
        if (aoeTargets.Count > 0)
        {
            await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                choiceContext, attackContext, this, cardPlay, aoeTargets, DynamicVars.Damage.BaseValue);
        }

        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        int retain = AstesiaBalanceMode.IsUnleashed ? DynamicVars["RetainOrbit"].IntValue : 0;
        int spent = await AstesiaCombatHelper.SpendAllStarOrbitAsync(
            choiceContext,
            Owner.Creature,
            this,
            retainAtFullOrbit: retain);
        if (spent <= 0 || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await CreatureCmd.GainBlock(
            Owner.Creature, DynamicVars.Block.BaseValue * spent, ValueProp.Unpowered, cardPlay, fast: true);

        decimal perOrbit = DynamicVars["PerOrbit"].BaseValue;
        if (CombatState != null)
        {
            for (int i = 0; i < spent; i++)
            {
                if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || CombatState == null)
                {
                    break;
                }
                IReadOnlyList<Creature> enemies = CombatState.HittableEnemies;
                if (enemies.Count == 0)
                {
                    break;
                }
                Creature target = Owner.RunState.Rng.CombatTargets.NextItem(enemies)!;
                await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                    choiceContext, attackContext, this, cardPlay, [target], perOrbit);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
        DynamicVars["PerOrbit"].UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
    }
}

public class GrandConjunction : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardsVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<PolarisSignPower>()];

    public GrandConjunction() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.SetConstellationAsync(
            choiceContext, Owner, ConstellationSign.Polaris, replaceExisting: true, notifySwitch: true, cardSource: this);

        for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
        {
            await CardPileCmd.Draw(choiceContext, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars.Cards.UpgradeValueBy(1m);
        }
    }
}

public class FrlibeOnThePalace : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("ExtraRoll", 0m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public FrlibeOnThePalace() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<FrlibePalacePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        if (IsUpgraded)
        {
            await AstesiaCombatHelper.RollAndSetConstellationAsync(
                choiceContext, Owner, allowPolaris: false, polarisChance: 0f,
                mustDifferFromCurrent: true, replaceExisting: false, notifySwitch: true, cardSource: this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["ExtraRoll"].UpgradeValueBy(1m);
    }
}

public class StarsWitnessPast : AstesiaModCard
{
    protected override int CanonicalEnergyCost => AstesiaBalanceMode.Pick(3, 2);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("ScryAmt", AstesiaBalanceMode.Pick(2m, 3m)),
        new DynamicVar("Triggers", 1m)
    ];

    public StarsWitnessPast() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<StarsWitnessPastPower>(
            choiceContext, Owner.Creature, DynamicVars["Triggers"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["ScryAmt"].UpgradeValueBy(1m);
            DynamicVars["Triggers"].UpgradeValueBy(1m);
        }
        else
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}
