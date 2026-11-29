using BaseLib.Cards.Variables;
using BaseLib.Extensions;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Cards.Rare;

public class MyriadStarAegis : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(AstesiaBalanceMode.Pick(12m, 14m), ValueProp.Move),
        new DynamicVar("Blur", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<BlurPower>()
    ];

    public MyriadStarAegis() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        int enemyCount = CombatState?.HittableEnemies.Count ?? 0;
        if (!AstesiaBalanceMode.IsUnleashed)
        {
            enemyCount = Math.Min(3, enemyCount);
        }
        if (enemyCount > 0)
        {
            await AstesiaCombatHelper.GainStarOrbitAsync(
                choiceContext, Owner.Creature, enemyCount, Owner.Creature, this);
        }

        await PowerCmd.Apply<BlurPower>(
            choiceContext, Owner.Creature, DynamicVars["Blur"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4m);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Blur"].UpgradeValueBy(1m);
        }
    }
}

public class SacredStarVerdict : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && AstesiaCombatHelper.IsFullOrbit(Owner.Creature);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(10m, 12m), ValueProp.Move),
        new DynamicVar("MaxSpend", 3m),
        new DynamicVar("PerOrbit", AstesiaBalanceMode.Pick(7m, 9m)),
        new DynamicVar("Fragile", 2m),
        new DynamicVar("LossPerOrbit", AstesiaBalanceMode.Pick(3m, 4m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed
            ? [
                HoverTipFactory.FromPower<StarOrbitPower>(),
                HoverTipFactory.FromPower<AstralFragilePower>(),
                HoverTipFactory.Static(StaticHoverTip.Energy)
            ]
            : [
                HoverTipFactory.FromPower<StarOrbitPower>(),
                HoverTipFactory.FromPower<AstralFragilePower>()
            ];

    public SacredStarVerdict() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool wasFullOrbit = AstesiaCombatHelper.IsFullOrbit(Owner.Creature);
        int spent = await AstesiaCombatHelper.SpendStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["MaxSpend"].IntValue, this);

        decimal dmg = DynamicVars.Damage.BaseValue + spent * DynamicVars["PerOrbit"].BaseValue;
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, dmg, forcePenetrate: false);

        if (!cardPlay.Target.IsDead)
        {
            await AstesiaCombatHelper.ApplyAstralFragileAsync(
                choiceContext, cardPlay.Target, DynamicVars["Fragile"].IntValue, Owner.Creature, this);
        }

        if (wasFullOrbit)
        {
            if (AstesiaBalanceMode.IsUnleashed)
            {
                await PlayerCmd.GainEnergy(1m, Owner);
            }
            if (CombatState != null && spent > 0)
            {
                await AstesiaCombatHelper.CauseHpLossToAllAsync(
                    choiceContext, CombatState, spent * DynamicVars["LossPerOrbit"].BaseValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        DynamicVars["PerOrbit"].UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Fragile"].UpgradeValueBy(1m);
        }
        DynamicVars["LossPerOrbit"].UpgradeValueBy(1m);
    }
}

public class StarCoreWatch : AstesiaModCard
{
    protected override int CanonicalEnergyCost => AstesiaBalanceMode.Pick(3, 2);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Mult", AstesiaBalanceMode.Pick(1m, 2m))];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
        HoverTipFactory.Static(StaticHoverTip.Energy)
    ];

    public StarCoreWatch() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<StarCoreWatchPower>(
            choiceContext, Owner.Creature, DynamicVars["Mult"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Mult"].UpgradeValueBy(1m);
        }
        else
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}

public class SeekersElegance : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Picks", 2m)];

    public SeekersElegance() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        if (CombatState == null)
        {
            return;
        }

        bool upgradedTokens = AstesiaBalanceMode.IsUnleashed || IsUpgraded;
        int picks = DynamicVars["Picks"].IntValue;
        for (int i = 0; i < picks; i++)
        {
            IReadOnlyList<CardModel> choices = AstesiaCombatHelper.CreateDistinctStarlightTokens(
                Owner, CombatState, 3, upgraded: upgradedTokens);

            CardModel? picked = await CardSelectCmd.FromChooseACardScreen(
                choiceContext, choices, Owner, canSkip: true);

            if (picked != null)
            {
                await CardPileCmd.AddGeneratedCardToCombat(picked, PileType.Hand, Owner);
            }
        }
    }

    protected override void OnUpgrade()
    {
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Picks"].UpgradeValueBy(1m);
        }
    }
}

public class StarryMarvel : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(AstesiaBalanceMode.Pick(2m, 3m), ValueProp.Unblockable | ValueProp.Unpowered)];

    public StarryMarvel() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<StarryMarvelPower>(
            choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(1m, 2m));
    }
}

public class InvertedAstrolabe : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ScryVar(4m),
        new CardsVar(2),
        new DynamicVar("Orbit", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public InvertedAstrolabe() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        if (PileType.Discard.GetPile(Owner).Cards.Count > 0)
        {
            await CardPileCmd.Shuffle(choiceContext, Owner);
        }

        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Scry().UpgradeValueBy(2m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class DazzlingInstant : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(AstesiaBalanceMode.Pick(1, 2)),
        new CardsVar(1),
        new DynamicVar("Drain", 2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Energy),
        HoverTipFactory.FromPower<StarOrbitPower>()
    ];

    public DazzlingInstant() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PowerCmd.Apply<OrbitDrainPower>(
            choiceContext, Owner.Creature, DynamicVars["Drain"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Energy.UpgradeValueBy(1m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public class TrimountsVoid : AstesiaModCard
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && (Owner.Creature.HasPower<PolarisSignPower>() || AstesiaCombatHelper.IsFullOrbit(Owner.Creature));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(8m, 10m), ValueProp.Move),
        new DynamicVar("HpLoss", AstesiaBalanceMode.Pick(5m, 6m)),
        new DynamicVar("Fragile", 2m),
        new DynamicVar("Weak", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<AstralFragilePower>(),
        HoverTipFactory.FromPower<WeakPower>()
    ];

    public TrimountsVoid() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool fullConjunction = Owner.Creature.HasPower<PolarisSignPower>()
            || AstesiaCombatHelper.IsFullOrbit(Owner.Creature);

        await AstesiaCombatHelper.ExecutePenetratingAoeAttackAsync(
            choiceContext, this, cardPlay, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (CombatState != null)
        {
            await AstesiaCombatHelper.ApplyAstralFragileToAllAsync(
                choiceContext, CombatState, DynamicVars["Fragile"].IntValue, Owner.Creature, this);

            foreach (var enemy in CombatState.HittableEnemies.ToList())
            {
                if (!enemy.IsDead)
                {
                    await PowerCmd.Apply<WeakPower>(
                        choiceContext, enemy, DynamicVars["Weak"].BaseValue, Owner.Creature, this);
                }
            }

            if (fullConjunction)
            {
                await AstesiaCombatHelper.CauseHpLossToAllAsync(
                    choiceContext, CombatState, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Fragile"].UpgradeValueBy(1m);
            DynamicVars["Weak"].UpgradeValueBy(1m);
        }
    }
}

public class DawnAndRefulgence : AstesiaModCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Stacks", 1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<AstralFragilePower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    public DawnAndRefulgence() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<DawnAndRefulgencePower>(
            choiceContext, Owner.Creature, DynamicVars["Stacks"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        if (AstesiaBalanceMode.IsUnleashed)
        {
            DynamicVars["Stacks"].UpgradeValueBy(1m);
        }
        else
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}

public class GeminiRadiance : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        AstesiaBalanceMode.IsUnleashed ? [] : [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(AstesiaBalanceMode.Pick(6m, 7m), ValueProp.Move)];

    public GeminiRadiance() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AstesiaCombatHelper.ExecutePenetratingCardAttackAsync(
            choiceContext, this, cardPlay, cardPlay.Target, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        CardModel? selected = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1),
            c => c != this,
            this)).FirstOrDefault();

        if (selected != null)
        {
            CardModel copy = selected.CreateClone();
            copy.AddKeyword(CardKeyword.Exhaust);
            if (IsUpgraded)
            {
                if (AstesiaBalanceMode.IsUnleashed)
                {
                    copy.SetToFreeThisTurn();
                }
                else
                {
                    copy.EnergyCost.AddThisTurn(-1, reduceOnly: true);
                }
            }
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(2m, 3m));
    }
}

public class FaintStarlightEcho : AstesiaModCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Orbit", 1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public FaintStarlightEcho() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        CardPile exhaustPile = PileType.Exhaust.GetPile(Owner);
        if (exhaustPile.Cards.Any(c => c is not FaintStarlightEcho))
        {
            CardModel? selected = (await CardSelectCmd.FromCombatPile(
                choiceContext,
                exhaustPile,
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1),
                c => c is not FaintStarlightEcho)).FirstOrDefault();

            if (selected != null)
            {
                await CardPileCmd.Add(selected, PileType.Hand);
            }
        }

        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext, Owner.Creature, DynamicVars["Orbit"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public class CelestialAtlas : AstesiaModCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<PolarisSignPower>()
    ];

    public CelestialAtlas() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<CelestialAtlasPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        if (CombatState != null)
        {
            await AstesiaCombatHelper.ChooseConstellationAsync(
                choiceContext, Owner, CombatState, replaceExisting: true, notifySwitch: true, cardSource: this);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public class DawnbreakerMorningstar : AstesiaModCard
{
    protected override int CanonicalEnergyCost => AstesiaBalanceMode.Pick(4, 3);

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && (Owner.Creature.HasPower<PolarisSignPower>() || AstesiaCombatHelper.IsFullOrbit(Owner.Creature));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(AstesiaBalanceMode.Pick(11m, 14m), ValueProp.Move),
        new DynamicVar("HpLoss", AstesiaBalanceMode.Pick(4m, 6m)),
        new DynamicVar("Fragile", AstesiaBalanceMode.Pick(1m, 2m))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<AstralFragilePower>(),
        HoverTipFactory.FromPower<PolarisSignPower>()
    ];

    public DawnbreakerMorningstar() : base(4, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || Owner.Creature.CombatState == null)
        {
            return false;
        }

        int orbit = Owner.Creature.GetPowerAmount<StarOrbitPower>();
        if (orbit <= 0)
        {
            return false;
        }

        modifiedCost = Math.Max(0m, originalCost - orbit);
        return modifiedCost != originalCost;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool fullConjunction = Owner.Creature.HasPower<PolarisSignPower>()
            || AstesiaCombatHelper.IsFullOrbit(Owner.Creature);

        await AstesiaCombatHelper.ExecutePenetratingAoeAttackAsync(
            choiceContext, this, cardPlay, DynamicVars.Damage.BaseValue, forcePenetrate: false);

        if (CombatState != null)
        {
            await AstesiaCombatHelper.ApplyAstralFragileToAllAsync(
                choiceContext, CombatState, DynamicVars["Fragile"].IntValue, Owner.Creature, this);

            if (fullConjunction)
            {
                await AstesiaCombatHelper.CauseHpLossToAllAsync(
                    choiceContext, CombatState, DynamicVars["HpLoss"].BaseValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(AstesiaBalanceMode.Pick(3m, 4m));
        DynamicVars["HpLoss"].UpgradeValueBy(2m);
        DynamicVars["Fragile"].UpgradeValueBy(1m);
    }
}
