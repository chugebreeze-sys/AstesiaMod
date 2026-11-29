using BaseLib.Cards.Variables;
using BaseLib.Extensions;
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
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Cards.Uncommon;

public class ConstellationGuard : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(6m, 10m), ValueProp.Move),
        new DynamicVar("Guard", AstesiaBalanceMode.Pick(1m, 2m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ConstellationGuardPower>()];

    public ConstellationGuard() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<ConstellationGuardPower>(
            choiceContext, Owner.Creature, DynamicVars["Guard"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 4m));
        DynamicVars["Guard"].UpgradeValueBy(1m);
    }
}

public class AstrolabeCycle : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("CapBonus", AstesiaBalanceMode.Pick(1m, 2m))];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public AstrolabeCycle() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<AstrolabeCyclePower>(
            choiceContext, Owner.Creature, DynamicVars["CapBonus"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["CapBonus"].UpgradeValueBy(1m);
    }
}

public class StarShieldRite : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(7m, 9m), ValueProp.Move),
        new CalculationBaseVar(0m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, _) => card.Owner.Creature.Block + card.DynamicVars.Block.BaseValue)
    ];

    public StarShieldRite() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        decimal dmg = Owner.Creature.Block;
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, dmg, forcePenetrate: false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
    }
}

public class MorningAlarm : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [CardKeyword.Innate, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(AstesiaBalanceMode.Pick(1, 2)),
        new EnergyVar(1),
        new DynamicVar("Orbit", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public MorningAlarm() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
        {
            await CardPileCmd.Draw(choiceContext, Owner);
        }
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class StarlightSword : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.IsFullOrbit(Owner.Creature);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(4m, 6m), ValueProp.Move),
        new DamageVar(AstesiaBalanceMode.Pick(6m, 8m), ValueProp.Move),
        new DynamicVar("PerOrbit", AstesiaBalanceMode.Pick(5m, 9m)),
        new DynamicVar("RetainOrbit", AstesiaBalanceMode.Pick(0m, 2m)),
        new DynamicVar("BonusBlock", 4m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public StarlightSword() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        bool wasFullOrbit = AstesiaCombatHelper.IsFullOrbit(Owner.Creature);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (!AstesiaBalanceMode.IsUnleashed && wasFullOrbit && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await CreatureCmd.GainBlock(
                Owner.Creature, DynamicVars["BonusBlock"].BaseValue, ValueProp.Unpowered, cardPlay, fast: true);
        }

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
        decimal perOrbit = DynamicVars["PerOrbit"].BaseValue;
        if (CombatState != null && spent > 0)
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
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars["PerOrbit"].UpgradeValueBy(2m);
        DynamicVars["BonusBlock"].UpgradeValueBy(2m);
    }
}

public class UnchartedStarMap : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Reduce", 15m),
        new DynamicVar("HpLoss", 3m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public UnchartedStarMap() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        UnchartedStarMapPower? existing = Owner.Creature.GetPower<UnchartedStarMapPower>();
        int targetVal = AstesiaBalanceMode.IsUnleashed
            ? DynamicVars["Reduce"].IntValue
            : DynamicVars["HpLoss"].IntValue;
        int delta = existing == null ? targetVal : Math.Max(0, targetVal - existing.Amount);
        if (delta > 0)
        {
            await PowerCmd.Apply<UnchartedStarMapPower>(choiceContext, Owner.Creature, delta, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Reduce"].UpgradeValueBy(5m);
        DynamicVars["HpLoss"].UpgradeValueBy(1m);
    }
}

public class OrbitShatterBurst : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.IsFullOrbit(Owner.Creature);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(5m, 9m), ValueProp.Move),
        new DynamicVar("MaxSpend", 3m),
        new DynamicVar("HpLoss", AstesiaBalanceMode.Pick(4m, 6m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed
            ? [HoverTipFactory.FromPower<StarOrbitPower>(), HoverTipFactory.Static(StaticHoverTip.Energy)]
            : [HoverTipFactory.FromPower<StarOrbitPower>()];

    public OrbitShatterBurst() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        bool wasFullOrbit = AstesiaCombatHelper.IsFullOrbit(Owner.Creature);
        int spent = await AstesiaCombatHelper.SpendStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["MaxSpend"].IntValue, this);
        if (spent > 0 && CombatState != null && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .WithHitCount(spent)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState)
                .SpawningHitVfxOnEachCreature()
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }

        if (wasFullOrbit && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            if (AstesiaBalanceMode.IsUnleashed)
            {
                await PlayerCmd.GainEnergy(1m, Owner);
            }
            if (CombatState != null && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
            {
                await AstesiaCombatHelper.CauseHpLossToAllAsync(
                    choiceContext, CombatState, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
    }
}

public class SignReprise : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("PolarisPct", AstesiaBalanceMode.Pick(10m, 25m)),
        new CardsVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<PolarisSignPower>()];

    public SignReprise() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        float chance = DynamicVars["PolarisPct"].BaseValue > 0 ? (float)(DynamicVars["PolarisPct"].BaseValue / 100m) : 0.10f;
        await AstesiaCombatHelper.RollAndSetConstellationAsync(
            choiceContext, Owner, allowPolaris: true, polarisChance: chance,
            mustDifferFromCurrent: true, replaceExisting: true, notifySwitch: true, cardSource: this);
        await CardPileCmd.Draw(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["PolarisPct"].UpgradeValueBy(AstesiaBalanceMode.Pick(10m, 15m));
    }
}

public class OrbitAnchor : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(7m, ValueProp.Move),
        new DynamicVar("Turns", 2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ConstellationLockPower>()];

    public OrbitAnchor() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<ConstellationLockPower>(
            choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["Turns"].UpgradeValueBy(1m);
    }
}

public class StarSurgeMoment : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Stacks", 1m)];

    public StarSurgeMoment() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<StarSurgePower>(
            choiceContext, Owner.Creature, DynamicVars["Stacks"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Stacks"].UpgradeValueBy(1m);
    }
}

public class StarfallDice : AstesiaModCard
{
    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(AstesiaBalanceMode.Pick(5m, 6m), ValueProp.Move)];

    public StarfallDice() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        int bonusHits = (AstesiaBalanceMode.IsUnleashed || IsUpgraded) ? 1 : 0;
        int hits = ResolveEnergyXValue() + bonusHits;
        if (hits <= 0 || CombatState.HittableEnemies.Count == 0)
        {
            return;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character.AttackAnimDelay);
        if (CombatState == null || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        Rng selRng = Owner.RunState.Rng.CombatCardSelection;
        Rng tgtRng = Owner.RunState.Rng.CombatTargets;
        await using AttackContext attackContext = await AttackCommand.CreateContextAsync(CombatState, choiceContext, cardPlay);

        for (int i = 0; i < hits; i++)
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

            Creature target = tgtRng.NextItem(enemies)!;
            await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                choiceContext, attackContext, this, cardPlay, [target], DynamicVars.Damage.BaseValue);

            if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
            {
                break;
            }

            int roll = selRng.NextInt(4);
            switch (roll)
            {
                case 0:
                    await CreatureCmd.GainBlock(Owner.Creature, 3m, ValueProp.Unpowered, null, fast: true);
                    break;
                case 1:
                    if (!target.IsDead)
                    {
                        await AstesiaCombatHelper.ApplyAstralFragileAsync(choiceContext, target, 1, Owner.Creature, this);
                    }
                    break;
                case 2:
                    await CardPileCmd.Draw(choiceContext, Owner);
                    break;
                default:
                    await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner.Creature, 1, Owner.Creature, this);
                    break;
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
    }
}

public class AstgenneResonance : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new ScryVar(2m)
    ];

    public AstgenneResonance() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        if (CombatState == null || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character.AttackAnimDelay);
        if (CombatState == null || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        decimal baseDmg = DynamicVars.Damage.BaseValue;
        List<Creature> others = CombatState.HittableEnemies.Where(e => e != cardPlay.Target).ToList();

        await using (AttackContext attackContext = await AttackCommand.CreateContextAsync(CombatState, choiceContext, cardPlay))
        {
            if (others.Count == 0)
            {
                decimal soloDmg = Math.Ceiling(baseDmg * 1.5m);
                await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                    choiceContext, attackContext, this, cardPlay, [cardPlay.Target], soloDmg);
            }
            else
            {
                await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                    choiceContext, attackContext, this, cardPlay, [cardPlay.Target], baseDmg);

                if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
                {
                    Creature bounce = Owner.RunState.Rng.CombatTargets.NextItem(others)!;
                    if (!bounce.IsDead)
                    {
                        await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                            choiceContext, attackContext, this, cardPlay, [bounce], baseDmg);
                    }
                }
            }
        }

        if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars.Scry().UpgradeValueBy(1m);
    }
}

public class TwinStarsIntertwined : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(AstesiaBalanceMode.Pick(2m, 3m), ValueProp.Unblockable | ValueProp.Unpowered)];

    public TwinStarsIntertwined() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<TwinStarsPower>(
            choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
    }
}
