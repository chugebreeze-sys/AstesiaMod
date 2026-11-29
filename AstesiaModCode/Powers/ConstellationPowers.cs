using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Powers;

internal static class ConstellationEffects
{
    public static async Task HandleTaurusCardPlayedAsync(Creature owner, CardPlay cardPlay, Action flash)
    {
        if (cardPlay.Card.Owner.Creature != owner || owner.Player == null)
        {
            return;
        }

        bool unleashed = AstesiaBalanceMode.IsUnleashed;
        bool fullOrbit = AstesiaCombatHelper.IsFullOrbit(owner);
        AstesiaTurnState state = AstesiaTurnTracker.Get(owner.Player);

        if (cardPlay.Card.Type == CardType.Skill)
        {
            decimal block = unleashed
                ? (fullOrbit ? 4m : 2m)
                : (fullOrbit ? 2m : 1m);
            flash();
            await CreatureCmd.GainBlock(owner, block, ValueProp.Unpowered, null, fast: true);
        }
        else if (cardPlay.Card.Type == CardType.Attack)
        {
            if (fullOrbit)
            {
                state.FirstTaurusAttackUsed = true;
                decimal block = unleashed ? 3m : 2m;
                flash();
                await CreatureCmd.GainBlock(owner, block, ValueProp.Unpowered, null, fast: true);
            }
            else if (!state.FirstTaurusAttackUsed)
            {
                state.FirstTaurusAttackUsed = true;
                flash();
                await CreatureCmd.GainBlock(owner, 2m, ValueProp.Unpowered, null, fast: true);
            }
        }
    }

    public static async Task HandleCygnusCardPlayedAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        CardPlay cardPlay,
        Action flash)
    {
        if (cardPlay.Card.Owner.Creature != owner || owner.Player == null)
        {
            return;
        }

        bool unleashed = AstesiaBalanceMode.IsUnleashed;
        bool fullOrbit = AstesiaCombatHelper.IsFullOrbit(owner);
        int cardsPerTrigger = unleashed ? 2 : 3;
        int maxDraws = unleashed ? (fullOrbit ? 4 : 2) : (fullOrbit ? 2 : 1);
        int maxEnergy = unleashed ? (fullOrbit ? 2 : 1) : (fullOrbit ? 1 : 0);

        AstesiaTurnState state = AstesiaTurnTracker.Get(owner.Player);
        state.CardsPlayedThisTurnForCygnus++;
        if (state.CardsPlayedThisTurnForCygnus % cardsPerTrigger != 0 || state.CygnusDrawsThisTurn >= maxDraws)
        {
            return;
        }

        state.CygnusDrawsThisTurn++;
        flash();
        await CardPileCmd.Draw(choiceContext, owner.Player);
        if (state.CygnusEnergyGainedThisTurn < maxEnergy)
        {
            state.CygnusEnergyGainedThisTurn++;
            await PlayerCmd.GainEnergy(1m, owner.Player);
        }
    }

    public static decimal GetDracoDamageAdditive(
        Creature owner,
        Creature? dealer,
        ValueProp props,
        CardModel? cardSource)
    {
        if (dealer != owner || cardSource == null || !props.IsPoweredAttack())
        {
            return 0m;
        }
        bool fullOrbit = AstesiaCombatHelper.IsFullOrbit(owner);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            return fullOrbit ? 4m : 2m;
        }
        return fullOrbit ? 2m : 1m;
    }

    public static async Task HandleDracoDamageGivenAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        Creature? dealer,
        ValueProp props,
        Creature target,
        CardModel? cardSource,
        HashSet<Creature> cardHitTargets,
        Action flash)
    {
        if (dealer != owner || target == owner || target.IsDead || owner.Player == null || !props.IsPoweredAttack())
        {
            return;
        }

        bool unleashed = AstesiaBalanceMode.IsUnleashed;
        bool fullOrbit = AstesiaCombatHelper.IsFullOrbit(owner);
        AstesiaTurnState state = AstesiaTurnTracker.Get(owner.Player);

        if (fullOrbit)
        {
            if (!unleashed && !cardHitTargets.Add(target))
            {
                return;
            }
            state.FirstDracoHitUsed = true;
            flash();
            await AstesiaCombatHelper.ApplyAstralFragileAsync(choiceContext, target, 1, owner, cardSource);
        }
        else if (!state.FirstDracoHitUsed)
        {
            state.FirstDracoHitUsed = true;
            cardHitTargets.Add(target);
            flash();
            await AstesiaCombatHelper.ApplyAstralFragileAsync(choiceContext, target, 1, owner, cardSource);
        }
    }
}

public class TaurusSignPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block)];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.HasPower<PolarisSignPower>())
        {
            return;
        }
        await ConstellationEffects.HandleTaurusCardPlayedAsync(Owner, cardPlay, () => Flash());
    }
}

public class CygnusSignPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Energy)];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.HasPower<PolarisSignPower>())
        {
            return;
        }
        await ConstellationEffects.HandleCygnusCardPlayedAsync(choiceContext, Owner, cardPlay, () => Flash());
    }
}

public class DracoSignPower : AstesiaModPower
{
    private readonly HashSet<Creature> _currentCardHitTargets = [];

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (Owner.HasPower<PolarisSignPower>())
        {
            return 0m;
        }
        return ConstellationEffects.GetDracoDamageAdditive(Owner, dealer, props, cardSource);
    }

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (Owner.HasPower<PolarisSignPower>())
        {
            return;
        }
        await ConstellationEffects.HandleDracoDamageGivenAsync(
            choiceContext, Owner, dealer, props, target, cardSource, _currentCardHitTargets, () => Flash());
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature == Owner)
        {
            _currentCardHitTargets.Clear();
        }
        return Task.CompletedTask;
    }
}

public class PolarisSignPower : AstesiaModPower
{
    private readonly HashSet<Creature> _currentCardHitTargets = [];

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
        HoverTipFactory.Static(StaticHoverTip.Energy),
        HoverTipFactory.FromPower<AstralFragilePower>()
    ];

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        return ConstellationEffects.GetDracoDamageAdditive(Owner, dealer, props, cardSource);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature == Owner)
        {
            _currentCardHitTargets.Clear();
        }
        await ConstellationEffects.HandleTaurusCardPlayedAsync(Owner, cardPlay, () => Flash());
        await ConstellationEffects.HandleCygnusCardPlayedAsync(choiceContext, Owner, cardPlay, () => Flash());
    }

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        await ConstellationEffects.HandleDracoDamageGivenAsync(
            choiceContext, Owner, dealer, props, target, cardSource, _currentCardHitTargets, () => Flash());
    }
}
