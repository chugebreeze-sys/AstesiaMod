using BaseLib.Hooks;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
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

public class StarlightReflectionPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || dealer == null || dealer == Owner || dealer.IsDead || !props.IsPoweredAttack())
        {
            return;
        }

        Flash();
        VfxCmd.PlayOnCreatureCenter(dealer, "vfx/vfx_attack_slash");
        await CreatureCmd.Damage(
            choiceContext,
            dealer,
            Amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            Owner,
            null,
            null);

        if (!dealer.IsDead)
        {
            await AstesiaCombatHelper.ApplyAstralFragileAsync(choiceContext, dealer, 1, Owner);
        }
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != Owner.Side || !participants.Contains(Owner))
        {
            return;
        }

        await PowerCmd.Remove(this);
    }
}

public class CeremonialStancePower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    public async Task OnStarOrbitGainedAsync(int gained)
    {
        if (gained <= 0 || Owner.IsDead)
        {
            return;
        }

        Flash();
        await CreatureCmd.GainBlock(Owner, (decimal)Amount * gained, ValueProp.Unpowered, null, fast: true);
    }
}

public class RhineStudyPower : AstesiaModPower, IAfterScryed
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block)];

    public async Task AfterScryed(
        PlayerChoiceContext ctx,
        Player player,
        int scryAmount,
        int discardAmount,
        List<CardModel> seen,
        List<CardModel> discarded)
    {
        if (player.Creature != Owner || Owner.IsDead)
        {
            return;
        }

        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
    }
}

public class StarCoreWatchPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
        HoverTipFactory.Static(StaticHoverTip.Energy)
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner)
        {
            return;
        }

        int orbit = Owner.GetPowerAmount<StarOrbitPower>();
        if (orbit <= 0)
        {
            return;
        }

        Flash();
        await CreatureCmd.GainBlock(Owner, (decimal)orbit * Amount, ValueProp.Unpowered, null, fast: true);
    }

    public async Task OnResonanceTriggeredAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player == null)
        {
            return;
        }

        if (!AstesiaBalanceMode.IsUnleashed && !AstesiaCombatHelper.IsFullOrbit(Owner))
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(1m, Owner.Player);
    }
}

public class StarryMarvelPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Owner.CombatState == null)
        {
            return;
        }

        Flash();
        int upgradeThreshold = AstesiaBalanceMode.IsUnleashed ? 5 : 3;
        await AstesiaCombatHelper.AddRandomStarlightTokenToHandAsync(player, Owner.CombatState, upgraded: Amount >= upgradeThreshold);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || Owner.Player == null || Owner.CombatState == null)
        {
            return;
        }

        if (cardPlay.Card.EnergyCost.GetResolved() != 0)
        {
            return;
        }

        IReadOnlyList<Creature> enemies = Owner.CombatState.HittableEnemies;
        if (enemies.Count == 0)
        {
            return;
        }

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

public class DawnAndRefulgencePower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<AstralFragilePower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    public async Task OnResonanceTriggeredAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.CombatState == null || Owner.IsDead)
        {
            return;
        }

        decimal blockPerStack = AstesiaBalanceMode.IsUnleashed ? 4m : 3m;
        Flash();
        await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner, Amount, Owner);
        await AstesiaCombatHelper.ApplyAstralFragileToAllAsync(choiceContext, Owner.CombatState, Amount, Owner);
        await CreatureCmd.GainBlock(Owner, blockPerStack * Amount, ValueProp.Unpowered, null, fast: true);
    }
}

public class CelestialAtlasPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<PolarisSignPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    public async Task OnConstellationSwitchedAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player == null || Owner.IsDead)
        {
            return;
        }

        bool unleashed = AstesiaBalanceMode.IsUnleashed;
        decimal blockPerStack = unleashed ? 4m : 2m;
        int switchesForPolaris = unleashed ? 3 : 4;

        Flash();
        await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner, Amount, Owner);
        await CreatureCmd.GainBlock(Owner, blockPerStack * Amount, ValueProp.Unpowered, null, fast: true);

        AstesiaTurnState state = AstesiaTurnTracker.Get(Owner.Player);
        if (state.SignSwitchesThisCombat > 0
            && state.SignSwitchesThisCombat % switchesForPolaris == 0
            && !Owner.HasPower<PolarisSignPower>())
        {
            await AstesiaCombatHelper.SetConstellationAsync(
                choiceContext,
                Owner.Player,
                ConstellationSign.Polaris,
                replaceExisting: true,
                notifySwitch: false);
        }
    }
}

public class OrbitDrainPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || !participants.Contains(Owner))
        {
            return;
        }

        StarOrbitPower? orbit = Owner.GetPower<StarOrbitPower>();
        if (orbit != null && orbit.Amount > 0)
        {
            Flash();
            int drain = Math.Min(orbit.Amount, Amount);
            if (drain >= orbit.Amount)
            {
                await PowerCmd.Remove(orbit);
            }
            else
            {
                await PowerCmd.ModifyAmount(choiceContext, orbit, -drain, Owner, null);
            }
        }

        await PowerCmd.Remove(this);
    }
}

public class PrimordialStarCodexPower : AstesiaModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!AstesiaBalanceMode.IsUnleashed || player.Creature != Owner || Owner.IsDead)
        {
            return;
        }

        Flash();
        await AstesiaCombatHelper.GainStarOrbitAsync(choiceContext, Owner, Amount, Owner);
    }
}
