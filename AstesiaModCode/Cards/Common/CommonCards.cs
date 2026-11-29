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
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Cards.Common;

public class OriginiumSwordRite : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new BlockVar(5m, ValueProp.Move)
    ];

    public OriginiumSwordRite() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars.Block.UpgradeValueBy(2m);
    }
}

public class TwinStarCross : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4m, ValueProp.Move),
        new DynamicVar("Fragile", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public TwinStarCross() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        for (int i = 0; i < 2; i++)
        {
            if (cardPlay.Target.IsDead) break;
            await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
                choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);
        }
        if (AstesiaTurnTracker.Get(Owner).HasGainedBlockThisTurn && !cardPlay.Target.IsDead)
        {
            await AstesiaCombatHelper.ApplyAstralFragileAsync(
                choiceContext, cardPlay.Target, DynamicVars["Fragile"].IntValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
    }
}

public class ArcReflection : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(6m, 7m), ValueProp.Move),
        new DynamicVar("Bonus", AstesiaBalanceMode.Pick(3m, 4m))
    ];

    public ArcReflection() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<NextAttackBonusPower>(
            choiceContext, Owner.Creature, DynamicVars["Bonus"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars["Bonus"].UpgradeValueBy(2m);
    }
}

public class ArtsShieldBreaker : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new DynamicVar("HpLoss", 4m)
    ];

    public ArtsShieldBreaker() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (Owner.Creature.Block > 0 && !cardPlay.Target.IsDead)
        {
            await AstesiaCombatHelper.CauseHpLossAsync(
                choiceContext, cardPlay.Target, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
    }
}

public class StarlightPierce : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new DynamicVar("HpLoss", AstesiaBalanceMode.Pick(3m, 4m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed
            ? [HoverTipFactory.FromPower<AstralFragilePower>(), HoverTipFactory.Static(StaticHoverTip.Energy)]
            : [HoverTipFactory.FromPower<AstralFragilePower>()];

    public StarlightPierce() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hasFragile = cardPlay.Target.HasPower<AstralFragilePower>();
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (hasFragile)
        {
            await AstesiaCombatHelper.CauseHpLossAsync(
                choiceContext, cardPlay.Target, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);

            AstesiaTurnState state = AstesiaTurnTracker.Get(Owner);
            if (!state.StarlightPierceEnergyUsed)
            {
                state.StarlightPierceEnergyUsed = true;
                if (AstesiaBalanceMode.IsUnleashed)
                {
                    await PlayerCmd.GainEnergy(1m, Owner);
                }
                else
                {
                    await CardPileCmd.Draw(choiceContext, Owner);
                }
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
    }
}

public class StardustSweep : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new DynamicVar("Fragile", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public StardustSweep() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AstesiaCombatHelper.ExecutePenetratingAoeAttackAsync(
            choiceContext, this, cardPlay, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (CombatState != null)
        {
            foreach (Creature enemy in CombatState.HittableEnemies.ToList())
            {
                await AstesiaCombatHelper.ApplyAstralFragileAsync(
                    choiceContext, enemy, DynamicVars["Fragile"].IntValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}

public class GatheringSlash : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new DynamicVar("Orbit", 2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public GatheringSlash() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
    }
}

public class AstrologyReading : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardsVar(2)];

    public AstrologyReading() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
        {
            await CardPileCmd.Draw(choiceContext, Owner);
        }
        await AstesiaCombatHelper.RollAndSetConstellationAsync(
            choiceContext, Owner, allowPolaris: false, polarisChance: 0f,
            mustDifferFromCurrent: true, replaceExisting: true, notifySwitch: true, cardSource: this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class StardustGleaning : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5m, ValueProp.Move),
        new CardsVar(1)
    ];

    public StardustGleaning() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (CombatState != null)
        {
            for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
            {
                await AstesiaCombatHelper.AddRandomStarlightTokenToHandAsync(Owner, CombatState);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class SignResonance : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(9m, 11m), ValueProp.Move),
        new CardsVar(2),
        new DamageVar(AstesiaBalanceMode.Pick(7m, 9m), ValueProp.Move)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<TaurusSignPower>(),
        HoverTipFactory.FromPower<CygnusSignPower>(),
        HoverTipFactory.FromPower<DracoSignPower>(),
        HoverTipFactory.FromPower<PolarisSignPower>()
    ];

    public SignResonance() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        bool polaris = Owner.Creature.HasPower<PolarisSignPower>();
        bool taurus = polaris || Owner.Creature.HasPower<TaurusSignPower>();
        bool cygnus = polaris || Owner.Creature.HasPower<CygnusSignPower>();
        bool draco = polaris || Owner.Creature.HasPower<DracoSignPower>();

        if (taurus && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        }
        if (cygnus && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
            {
                if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                {
                    break;
                }
                await CardPileCmd.Draw(choiceContext, Owner);
            }
            if (AstesiaBalanceMode.IsUnleashed && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
            {
                await PlayerCmd.GainEnergy(1m, Owner);
            }
        }
        if (draco && CombatState != null && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            List<Creature> enemies = CombatState.HittableEnemies.Where(e => !e.IsDead).ToList();
            if (enemies.Count > 0)
            {
                await using AttackContext attackContext = await AttackCommand.CreateContextAsync(CombatState, choiceContext, cardPlay);
                await AstesiaCombatHelper.ExecuteContextualCardHitAsync(
                    choiceContext, attackContext, this, cardPlay, enemies, DynamicVars.Damage.BaseValue);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(3m, 4m));
        DynamicVars.Cards.UpgradeValueBy(1m);
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(3m, 4m));
    }
}

public class StarryShorthand : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ScryVar(3m),
        new CardsVar(1)
    ];

    public StarryShorthand() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { }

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

public class PropheticSlash : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(6m, 7m), ValueProp.Move),
        new ScryVar(2m),
        new BlockVar(AstesiaBalanceMode.Pick(5m, 6m), ValueProp.Move)
    ];

    public PropheticSlash() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);

        CardModel? topCard = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault();
        if (topCard != null && topCard.Type == CardType.Skill)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars.Scry().UpgradeValueBy(1m);
        DynamicVars.Block.UpgradeValueBy(2m);
    }
}
