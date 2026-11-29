using AstesiaMod.AstesiaModCode.Cards;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Relics;
using AstesiaMod.AstesiaModCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Powers;

public class StarOrbitPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block)];

    public void TriggerFlash() => Flash();

    public override async Task AfterCardExhausted(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool causedByEthereal)
    {
        if (!AstesiaBalanceMode.IsUnleashed)
        {
            return;
        }

        if (card.Owner.Creature != Owner || card is not AstesiaTokenCard)
        {
            return;
        }

        await AstesiaCombatHelper.TriggerStarOrbitPulseAsync(choiceContext, Owner, card);
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || !participants.Contains(Owner))
        {
            return;
        }

        if (Amount > AstesiaCombatHelper.BaseMaxStarOrbit)
        {
            Flash();
            int hpLoss = AstesiaBalanceMode.IsUnleashed ? Amount * 2 : Amount;
            if (Owner.CombatState != null)
            {
                AstesiaStarOrbitVfx.PlayOverflowWave(Owner, Amount);
                await Cmd.CustomScaledWait(0.24f, 0.38f);
                await AstesiaCombatHelper.CauseHpLossToAllAsync(choiceContext, Owner.CombatState, hpLoss, Owner);
            }
            await PowerCmd.Decrement(this);
            AstesiaStarOrbitVfx.NotifyOrbitChanged(Owner);
        }
    }
}

public class AstralFragilePower : AstesiaModPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack())
        {
            return 1m;
        }

        // Incoming powered attack damage against this afflicted creature:
        // Balanced: +15% (+25% with Prototype); Unleashed: +25% (+35% with Prototype).
        if (target == Owner)
        {
            bool hasProto = dealer?.Player?.GetRelic<UnchartedStarMapPrototypeRelic>() != null;
            if (AstesiaBalanceMode.IsUnleashed)
            {
                return hasProto ? 1.35m : 1.25m;
            }
            return hasProto ? 1.25m : 1.15m;
        }

        // Outgoing attack damage reduction applies only in Unleashed mode (removed in Balanced mode).
        if (AstesiaBalanceMode.IsUnleashed && dealer == Owner && Owner.CombatState != null)
        {
            int maxReductionPct = 0;
            foreach (Creature opp in Owner.CombatState.GetOpponentsOf(Owner))
            {
                UnchartedStarMapPower? mapPower = opp.GetPower<UnchartedStarMapPower>();
                if (mapPower != null && mapPower.Amount > maxReductionPct)
                {
                    maxReductionPct = mapPower.Amount;
                }
            }
            if (maxReductionPct > 0)
            {
                decimal mult = Math.Max(0.25m, 1m - maxReductionPct / 100m);
                return mult;
            }
        }

        return 1m;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy && Owner.Side == CombatSide.Enemy)
        {
            await PowerCmd.TickDownDuration(this);
        }
        else if (side == CombatSide.Player && Owner.Side == CombatSide.Player)
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}

public class ConstellationLockPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

public class NextAttackBonusPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (dealer != Owner || cardSource == null || !props.IsPoweredAttack())
        {
            return 0m;
        }
        return Amount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }
        await PowerCmd.Remove(this);
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == Owner.Side && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
