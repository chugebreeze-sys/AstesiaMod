using BaseLib.Hooks;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Powers;

public class ConstellationGuardPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block)];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner)
        {
            return;
        }

        if (cardPlay.Card.Type == CardType.Attack)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
        else if (cardPlay.Card.Type == CardType.Skill)
        {
            Flash();
            await PowerCmd.Apply<NextAttackBonusPower>(choiceContext, Owner, Amount, Owner, null);
        }
    }
}

public class AstrolabeCyclePower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner)
        {
            return;
        }

        Flash();
        await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner, 1, Owner);
    }
}

public class UnchartedStarMapPower : AstesiaModPower
{
    private readonly HashSet<Creature> _currentCardHitTargets = [];

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (dealer != Owner || target == Owner || target.IsDead || !props.IsPoweredAttack())
        {
            return;
        }

        if (target.HasPower<AstralFragilePower>())
        {
            if (!AstesiaBalanceMode.IsUnleashed && !_currentCardHitTargets.Add(target))
            {
                return;
            }

            Flash();
            decimal hpLoss = AstesiaBalanceMode.IsUnleashed
                ? (Amount >= 20 ? 4m : 3m)
                : Amount;
            await AstesiaCombatHelper.CauseHpLossAsync(choiceContext, target, hpLoss, Owner, cardSource);
        }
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

public class StarSurgePower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public async Task OnConstellationSwitchedAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player == null || Owner.CombatState == null)
        {
            return;
        }

        if (!AstesiaBalanceMode.IsUnleashed)
        {
            AstesiaTurnState state = AstesiaTurnTracker.Get(Owner.Player);
            if (state.StarSurgeTriggersThisTurn >= 2)
            {
                return;
            }
            state.StarSurgeTriggersThisTurn++;
        }

        Flash();
        if (Amount >= 2)
        {
            IReadOnlyList<CardModel> choices = AstesiaCombatHelper.CreateDistinctStarlightTokens(
                Owner.Player,
                Owner.CombatState,
                3,
                upgraded: false);

            CardModel? picked = await CardSelectCmd.FromChooseACardScreen(choiceContext, choices, Owner.Player, canSkip: true);
            if (picked != null)
            {
                await CardPileCmd.AddGeneratedCardToCombat(picked, PileType.Hand, Owner.Player);
            }
        }
        else
        {
            await AstesiaCombatHelper.AddRandomStarlightTokenToHandAsync(Owner.Player, Owner.CombatState);
        }
    }
}

public class TwinStarsPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || Owner.Player == null || Owner.CombatState == null)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(Owner.Player);
        CardType currentType = cardPlay.Card.Type;
        CardType? prevType = state.LastPlayedCardType;
        state.LastPlayedCardType = currentType;

        bool alternated =
            (prevType == CardType.Attack && currentType == CardType.Skill) ||
            (prevType == CardType.Skill && currentType == CardType.Attack);

        int maxTriggers = AstesiaBalanceMode.IsUnleashed
            ? (Amount >= 5 ? 6 : 4)
            : (Amount >= 3 ? 4 : 3);
        if (!alternated || state.TwinStarsTriggersThisTurn >= maxTriggers)
        {
            return;
        }

        IReadOnlyList<Creature> enemies = Owner.CombatState.HittableEnemies;
        if (enemies.Count == 0)
        {
            return;
        }

        state.TwinStarsTriggersThisTurn++;
        Flash();
        Creature target = Owner.Player.RunState.Rng.CombatTargets.NextItem(enemies)!;
        VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_attack_slash");
        await CreatureCmd.Damage(
            choiceContext,
            target,
            Amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            Owner,
            null,
            null);
    }
}

public class StarsWitnessPastPower : AstesiaModPower, IAfterScryed
{
    private int _replayChargesThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed ? [HoverTipFactory.Static(StaticHoverTip.Energy)] : [];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner)
        {
            return;
        }

        _replayChargesThisTurn = 0;
        int scryAmount = AstesiaBalanceMode.IsUnleashed
            ? Math.Min(7, 2 + Amount)
            : Math.Min(5, 1 + Amount);
        Flash();
        await AstesiaCombatHelper.DivinateAsync(choiceContext, player, scryAmount);
    }

    public async Task AfterScryed(
        PlayerChoiceContext ctx,
        Player player,
        int scryAmount,
        int discardAmount,
        List<CardModel> seen,
        List<CardModel> discarded)
    {
        if (player.Creature != Owner || discardAmount <= 0)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(player);
        if (state.StarsWitnessTriggersThisTurn >= Amount)
        {
            return;
        }

        state.StarsWitnessTriggersThisTurn++;
        _replayChargesThisTurn++;
        Flash();
        if (AstesiaBalanceMode.IsUnleashed)
        {
            await PlayerCmd.GainEnergy(1m, player);
        }
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (card.Owner.Creature != Owner || _replayChargesThisTurn <= 0)
        {
            return playCount;
        }
        return playCount + 1;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Owner.Creature == Owner && _replayChargesThisTurn > 0)
        {
            _replayChargesThisTurn--;
            Flash();
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == Owner.Side && participants.Contains(Owner))
        {
            _replayChargesThisTurn = 0;
        }
        return Task.CompletedTask;
    }
}

public class SwordIsStarlightPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    public async Task OnOrbitSpentAsync(PlayerChoiceContext choiceContext, CardModel? cardSource)
    {
        Flash();
        if (AstesiaBalanceMode.IsUnleashed)
        {
            await PowerCmd.Apply<StarOrbitPower>(choiceContext, Owner, 1m, Owner, cardSource);
        }
        else if (Owner.Player != null)
        {
            AstesiaTurnState state = AstesiaTurnTracker.Get(Owner.Player);
            if (!state.OrbitRefundUsedThisTurn)
            {
                state.OrbitRefundUsedThisTurn = true;
                await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner, 1, Owner, cardSource);
            }
        }
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
    }
}

public class FrlibePalacePower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public async Task OnConstellationSwitchedAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player == null || Owner.CombatState == null)
        {
            return;
        }

        bool unleashed = AstesiaBalanceMode.IsUnleashed;
        if (!unleashed)
        {
            AstesiaTurnState state = AstesiaTurnTracker.Get(Owner.Player);
            if (state.FrlibeTriggersThisTurn >= 2)
            {
                return;
            }
            state.FrlibeTriggersThisTurn++;
        }

        int fragileStacks = unleashed ? 2 : 1;
        Flash();
        foreach (Creature enemy in Owner.CombatState.HittableEnemies.ToList())
        {
            await AstesiaCombatHelper.ApplyAstralFragileAsync(choiceContext, enemy, fragileStacks, Owner);
        }
        await CardPileCmd.Draw(choiceContext, Owner.Player);
    }
}
