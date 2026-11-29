using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Relics;

public abstract class BaseAstrolabeRelic : AstesiaModRelic
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner)
        {
            return;
        }

        AstesiaTurnTracker.ResetTurn(player);

        ConstellationLockPower? lockPower = Owner.Creature.GetPower<ConstellationLockPower>();
        if (lockPower != null && lockPower.Amount > 0)
        {
            Flash();
            await PowerCmd.Decrement(lockPower);
            return;
        }

        bool isFirstTurn = (player.PlayerCombatState?.TurnNumber ?? 1) <= 1;
        if (isFirstTurn && this is TruthAstrolabeRelic)
        {
            Flash();
            await AstesiaCombatHelper.SetConstellationAsync(
                choiceContext,
                player,
                ConstellationSign.Polaris,
                replaceExisting: true,
                notifySwitch: false);
            return;
        }

        bool hasFrlibe = Owner.Creature.HasPower<FrlibePalacePower>();
        int desiredCount = hasFrlibe ? 2 : 1;

        await AstesiaCombatHelper.RollAndSetConstellationAsync(
            choiceContext,
            player,
            allowPolaris: false,
            polarisChance: 0f,
            mustDifferFromCurrent: !isFirstTurn && !hasFrlibe,
            replaceExisting: !isFirstTurn || AstesiaCombatHelper.HasAnyConstellation(Owner.Creature),
            notifySwitch: false);

        for (int i = 1; i < desiredCount; i++)
        {
            await AstesiaCombatHelper.RollAndSetConstellationAsync(
                choiceContext,
                player,
                allowPolaris: false,
                polarisChance: 0f,
                mustDifferFromCurrent: true,
                replaceExisting: false,
                notifySwitch: false);
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(Owner);
        if (cardPlay.Card.Type == CardType.Skill)
        {
            state.SkillsPlayedThisTurn++;
            return;
        }

        if (cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }

        state.AttacksPlayedThisTurn++;
        state.HasAttackedThisTurn = true;
        await AstesiaCombatHelper.CheckAndTriggerResonanceAsync(choiceContext, Owner, cardPlay.Card);
    }

    public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (creature != Owner.Creature || amount <= 0m || CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        AstesiaTurnTracker.Get(Owner).HasGainedBlockThisTurn = true;
        ulong? netId = LocalContext.NetId;
        if (netId.HasValue)
        {
            HookPlayerChoiceContext hookContext = new(this, Owner, netId.Value, GameActionType.Combat);
            Task task = AstesiaCombatHelper.CheckAndTriggerResonanceAsync(hookContext, Owner, cardSource);
            await hookContext.AssignTaskAndWaitForPauseOrCompletion(task);
        }
        else
        {
            await AstesiaCombatHelper.CheckAndTriggerResonanceAsync(new ThrowingPlayerChoiceContext(), Owner, cardSource);
        }
    }
}

public class UbicaAstrolabeRelic : BaseAstrolabeRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<TaurusSignPower>(),
        HoverTipFactory.FromPower<CygnusSignPower>(),
        HoverTipFactory.FromPower<DracoSignPower>()
    ];

    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<TruthAstrolabeRelic>();
}

public class TruthAstrolabeRelic : BaseAstrolabeRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.FromPower<PolarisSignPower>(),
        HoverTipFactory.FromPower<TaurusSignPower>(),
        HoverTipFactory.FromPower<CygnusSignPower>(),
        HoverTipFactory.FromPower<DracoSignPower>()
    ];
}

public class MorningAlarmRelic : AstesiaModRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(1),
        new CardsVar(AstesiaBalanceMode.Pick(0, 1))
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Energy)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || (player.PlayerCombatState?.TurnNumber ?? 0) != 2)
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (AstesiaBalanceMode.IsUnleashed && DynamicVars.Cards.BaseValue > 0m)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }
}

public class ElenaBadgeRelic : AstesiaModRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(2m, ValueProp.Unblockable | ValueProp.Unpowered)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    public async Task OnAstralFragileAppliedAsync(PlayerChoiceContext choiceContext)
    {
        ICombatState? combat = Owner.Creature.CombatState;
        if (combat == null)
        {
            return;
        }

        IReadOnlyList<Creature> enemies = combat.HittableEnemies;
        if (enemies.Count == 0)
        {
            return;
        }

        Flash();
        Creature target = Owner.RunState.Rng.CombatTargets.NextItem(enemies)!;
        VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_attack_slash");
        await CreatureCmd.Damage(
            choiceContext,
            target,
            DynamicVars.Damage.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered,
            Owner.Creature,
            null,
            null);
    }
}
