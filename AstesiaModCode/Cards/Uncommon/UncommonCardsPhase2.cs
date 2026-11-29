using BaseLib.Cards.Variables;
using BaseLib.Commands;
using BaseLib.Extensions;
using AstesiaMod.AstesiaModCode.Cards.Tokens;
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

namespace AstesiaMod.AstesiaModCode.Cards.Uncommon;

public class TaurusBastion : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.HasConstellation(Owner.Creature, ConstellationSign.Taurus);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(10m, 12m), ValueProp.Move),
        new DynamicVar("Blur", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<TaurusSignPower>(),
        HoverTipFactory.FromPower<BlurPower>()
    ];

    public TaurusBastion() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        bool alreadyTaurus = AstesiaCombatHelper.HasConstellation(Owner.Creature, ConstellationSign.Taurus);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        await AstesiaCombatHelper.SetConstellationAsync(
            choiceContext,
            Owner,
            ConstellationSign.Taurus,
            replaceExisting: true,
            notifySwitch: true,
            cardSource: this);

        if (alreadyTaurus)
        {
            await PowerCmd.Apply<BlurPower>(
                choiceContext, Owner.Creature, DynamicVars["Blur"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Blur"].UpgradeValueBy(1m);
        }
    }
}

public class ArtsGuardCombo : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaTurnTracker.Get(Owner).ResonanceTriggeredThisTurn;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(5m, 6m), ValueProp.Move),
        new BlockVar(AstesiaBalanceMode.Pick(5m, 6m), ValueProp.Move),
        new CardsVar(1),
        new EnergyVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed ? [HoverTipFactory.Static(StaticHoverTip.Energy)] : [];

    public ArtsGuardCombo() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hadResonance = AstesiaTurnTracker.Get(Owner).ResonanceTriggeredThisTurn;

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (hadResonance)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
            if (AstesiaBalanceMode.IsUnleashed)
            {
                await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
    }
}

public class StarlightReflection : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5m, ValueProp.Move),
        new DynamicVar("Reflect", 5m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public StarlightReflection() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<StarlightReflectionPower>(
            choiceContext, Owner.Creature, DynamicVars["Reflect"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["Reflect"].UpgradeValueBy(3m);
    }
}

public class CeremonialStance : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Orbit", 1m),
        new BlockVar(AstesiaBalanceMode.Pick(1m, 2m), ValueProp.Unpowered)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    public CeremonialStance() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
        await PowerCmd.Apply<CeremonialStancePower>(
            choiceContext, Owner.Creature, DynamicVars.Block.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1m);
    }
}

public class TwinBladeWard : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(5m, 7m), ValueProp.Move),
        new BlockVar(AstesiaBalanceMode.Pick(3m, 4m), ValueProp.Move),
        new DynamicVar("PerOrbit", AstesiaBalanceMode.Pick(1m, 2m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public TwinBladeWard() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        int orbit = Owner.Creature.GetPowerAmount<StarOrbitPower>();
        if (orbit > 0)
        {
            await CreatureCmd.GainBlock(
                Owner.Creature, orbit * DynamicVars["PerOrbit"].BaseValue, ValueProp.Unpowered, cardPlay, fast: true);
        }

        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars.Block.UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
        DynamicVars["PerOrbit"].UpgradeValueBy(1m);
    }
}

public class AstralEclipseSpread : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Fragile", 2m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public AstralEclipseSpread() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.ApplyAstralFragileAsync(
            choiceContext, cardPlay.Target, DynamicVars["Fragile"].IntValue, Owner.Creature, this);

        int targetStacks = cardPlay.Target.GetPowerAmount<AstralFragilePower>();
        if (targetStacks <= 0 || CombatState == null)
        {
            return;
        }

        foreach (Creature enemy in CombatState.HittableEnemies.ToList())
        {
            if (enemy == cardPlay.Target || enemy.IsDead)
            {
                continue;
            }
            int diff = targetStacks - enemy.GetPowerAmount<AstralFragilePower>();
            if (diff > 0)
            {
                await PowerCmd.Apply<AstralFragilePower>(choiceContext, enemy, diff, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public class DracoSkyrend : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.HasConstellation(Owner.Creature, ConstellationSign.Draco);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10m, ValueProp.Move),
        new DynamicVar("HpLoss", 4m),
        new DynamicVar("Fragile", 2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<DracoSignPower>(),
        HoverTipFactory.FromPower<AstralFragilePower>()
    ];

    public DracoSkyrend() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool alreadyDraco = AstesiaCombatHelper.HasConstellation(Owner.Creature, ConstellationSign.Draco);
        await AstesiaCombatHelper.ExecutePenetratingAoeAttackAsync(
            choiceContext, this, cardPlay, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        await AstesiaCombatHelper.SetConstellationAsync(
            choiceContext,
            Owner,
            ConstellationSign.Draco,
            replaceExisting: true,
            notifySwitch: true,
            cardSource: this);

        if (alreadyDraco && CombatState != null)
        {
            await AstesiaCombatHelper.CauseHpLossToAllAsync(
                choiceContext, CombatState, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);
            await AstesiaCombatHelper.ApplyAstralFragileToAllAsync(
                choiceContext, CombatState, DynamicVars["Fragile"].IntValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
    }
}

public class StarlightCharge : AstesiaModCard
{
    protected override int CanonicalEnergyCost => AstesiaBalanceMode.Pick(0, 1);

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Orbit", AstesiaBalanceMode.Pick(1m, 2m)),
        new EnergyVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed
            ? [HoverTipFactory.FromPower<StarOrbitPower>(), HoverTipFactory.Static(StaticHoverTip.Energy)]
            : [HoverTipFactory.FromPower<StarOrbitPower>()];

    public StarlightCharge() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Orbit"].UpgradeValueBy(1m);
    }
}

public class DawnbladeMirage : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6m, ValueProp.Move)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<StarShardSlash>(IsUpgraded)];

    public DawnbladeMirage() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (CombatState != null)
        {
            CardModel token = CombatState.CreateCard<StarShardSlash>(Owner);
            if (IsUpgraded)
            {
                CardCmd.Upgrade(token);
            }
            await CardPileCmd.AddGeneratedCardToCombat(token, PileType.Hand, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}

public class OriginiumResonanceBlade : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && CombatState.HittableEnemies.Any(e => e.HasPower<AstralFragilePower>());

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(11m, ValueProp.Move),
        new DynamicVar("HpLoss", 6m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public OriginiumResonanceBlade() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hasFragile = cardPlay.Target.HasPower<AstralFragilePower>();
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (hasFragile && !cardPlay.Target.IsDead)
        {
            await AstesiaCombatHelper.CauseHpLossAsync(
                choiceContext, cardPlay.Target, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
    }
}

public class WhisperOfStars : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new ScryVar(3m)];

    public WhisperOfStars() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        if (CombatState != null)
        {
            await AstesiaCombatHelper.AddRandomStarlightTokenToHandAsync(Owner, CombatState, upgraded: IsUpgraded);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Scry().UpgradeValueBy(1m);
    }
}

public class FateDeflection : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(6m, 8m), ValueProp.Move),
        new DynamicVar("Weak", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>()];

    public FateDeflection() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        await AstesiaCombatHelper.RollAndSetConstellationAsync(
            choiceContext,
            Owner,
            allowPolaris: false,
            polarisChance: 0f,
            mustDifferFromCurrent: true,
            replaceExisting: true,
            notifySwitch: true,
            cardSource: this);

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
        DynamicVars.Block.UpgradeValueBy(3m);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Weak"].UpgradeValueBy(1m);
        }
    }
}

public class CygnusSlipstream : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.HasConstellation(Owner.Creature, ConstellationSign.Cygnus);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(AstesiaBalanceMode.Pick(1, 2)),
        new EnergyVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<CygnusSignPower>(),
        HoverTipFactory.Static(StaticHoverTip.Energy)
    ];

    public CygnusSlipstream() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        bool alreadyCygnus = AstesiaCombatHelper.HasConstellation(Owner.Creature, ConstellationSign.Cygnus);

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await AstesiaCombatHelper.SetConstellationAsync(
            choiceContext,
            Owner,
            ConstellationSign.Cygnus,
            replaceExisting: true,
            notifySwitch: true,
            cardSource: this);

        if (alreadyCygnus)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class OccultTeaParty : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(1),
        new CardsVar(AstesiaBalanceMode.Pick(1, 2))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed ? [HoverTipFactory.Static(StaticHoverTip.Energy)] : [];

    public OccultTeaParty() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        CardModel? selected = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1),
            c => c != this,
            this)).FirstOrDefault();

        if (selected != null)
        {
            await CardCmd.Exhaust(choiceContext, selected);
        }

        if (AstesiaBalanceMode.IsUnleashed)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);

        if (CombatState != null)
        {
            await AstesiaCombatHelper.AddRandomStarlightTokenToHandAsync(Owner, CombatState);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class RhineLiteratureStudy : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(2m, ValueProp.Unpowered),
        new ScryVar(2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block)];

    public RhineLiteratureStudy() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<RhineStudyPower>(
            choiceContext, Owner.Creature, DynamicVars.Block.BaseValue, Owner.Creature, this);
        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1m);
        DynamicVars.Scry().UpgradeValueBy(1m);
    }
}

public class FulfilledProphecy : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ScryVar(2m),
        new DamageVar(AstesiaBalanceMode.Pick(6m, 8m), ValueProp.Move),
        new DynamicVar("PerDiscard", AstesiaBalanceMode.Pick(4m, 5m))
    ];

    public FulfilledProphecy() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        ScryResult res = await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        decimal dmg = DynamicVars.Damage.BaseValue + res.Discarded.Count * DynamicVars["PerDiscard"].BaseValue;
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, dmg, forcePenetrate: false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Scry().UpgradeValueBy(1m);
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars["PerDiscard"].UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
    }
}

public class StarChartSurvey : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ScryVar(3m),
        new CardsVar(1)
    ];

    public StarChartSurvey() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        CardModel? drawn = await CardPileCmd.Draw(choiceContext, Owner);
        if (drawn != null)
        {
            drawn.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Scry().UpgradeValueBy(2m);
    }
}

public class ForgedConstellation : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5m, ValueProp.Move)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<TaurusSignPower>(),
        HoverTipFactory.FromPower<CygnusSignPower>(),
        HoverTipFactory.FromPower<DracoSignPower>()
    ];

    public ForgedConstellation() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        if (CombatState != null)
        {
            await AstesiaCombatHelper.ChooseConstellationAsync(
                choiceContext, Owner, CombatState, replaceExisting: true, notifySwitch: true, cardSource: this);
        }
    }

    protected override void OnUpgrade()
    {
        if (AstesiaBalanceMode.IsUnleashed)
        {
            EnergyCost.UpgradeBy(-1);
        }
        else
        {
            DynamicVars.Block.UpgradeValueBy(3m);
        }
    }
}

public class IngeniousCraft : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        AstesiaBalanceMode.IsUnleashed ? [] : [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(AstesiaBalanceMode.Pick(4m, 6m), ValueProp.Move)];

    public IngeniousCraft() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        if (IsUpgraded)
        {
            foreach (CardModel card in PileType.Hand.GetPile(Owner).Cards.Where(c => c.IsUpgradable && c != this).ToList())
            {
                CardCmd.Upgrade(card);
            }
        }
        else
        {
            CardModel? pick = await CardSelectCmd.FromHandForUpgrade(choiceContext, Owner, this);
            if (pick != null)
            {
                CardCmd.Upgrade(pick);
            }
        }

        if (CombatState != null)
        {
            await AstesiaCombatHelper.AddRandomStarlightTokenToHandAsync(Owner, CombatState);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
    }
}

public class StellarCalculus : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Orbit", 1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public StellarCalculus() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        CardPile discardPile = PileType.Discard.GetPile(Owner);
        if (discardPile.Cards.Count > 0)
        {
            CardModel? selected = (await CardSelectCmd.FromCombatPile(
                choiceContext,
                discardPile,
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();

            if (selected != null)
            {
                await CardPileCmd.Add(selected, PileType.Draw, CardPilePosition.Top);
                if (AstesiaBalanceMode.IsUnleashed)
                {
                    selected.EnergyCost.AddUntilPlayed(-1, reduceOnly: true);
                }
            }
        }

        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);

        if (IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, Owner);
        }
    }

    protected override void OnUpgrade()
    {
    }
}
