using BaseLib.Hooks;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Relics;

public class StarChartFragmentRelic : AstesiaModRelic, IModifyScryAmount, IAfterScryed
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("ScryBonus", 1m),
        new BlockVar(AstesiaBalanceMode.Pick(3m, 4m), ValueProp.Unpowered)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block)];

    public int ModifyScryAmount(Player player, int amount)
    {
        return player == Owner ? amount + DynamicVars["ScryBonus"].IntValue : amount;
    }

    public Task AfterModifyingScryAmount(PlayerChoiceContext ctx, Player player, int originalAmount, int modifiedAmount)
    {
        if (player == Owner)
        {
            Flash();
        }
        return Task.CompletedTask;
    }

    public async Task AfterScryed(
        PlayerChoiceContext ctx,
        Player player,
        int scryAmount,
        int discardAmount,
        List<CardModel> seen,
        List<CardModel> discarded)
    {
        if (player != Owner || discardAmount <= 0 || Owner.Creature.IsDead)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(Owner);
        if (state.StarChartFragmentUsedThisTurn)
        {
            return;
        }

        state.StarChartFragmentUsedThisTurn = true;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null, fast: true);
    }
}

public class UnchartedStarMapPrototypeRelic : AstesiaModRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("ExtraFragile", 1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];
}

public class WarfarinSampleTubeRelic : AstesiaModRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Heal", AstesiaBalanceMode.Pick(3m, 4m)),
        new EnergyVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed ? [HoverTipFactory.Static(StaticHoverTip.Energy)] : [];

    public async Task OnResonanceTriggeredAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.Creature.IsDead)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(Owner);
        if (state.WarfarinTubeTriggeredThisCombat || state.TotalResonancesThisCombat < 2)
        {
            return;
        }

        state.WarfarinTubeTriggeredThisCombat = true;
        Flash();
        await CreatureCmd.Heal(Owner.Creature, DynamicVars["Heal"].BaseValue);
        if (AstesiaBalanceMode.IsUnleashed)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }
}

public class ShiningStepsTicketRelic : AstesiaModRelic
{
    public override RelicRarity Rarity => RelicRarity.Shop;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(1),
        new CardsVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        AstesiaBalanceMode.IsUnleashed ? [HoverTipFactory.Static(StaticHoverTip.Energy)] : [];

    public async Task OnConstellationSwitchedAsync(PlayerChoiceContext choiceContext)
    {
        if (Owner.Creature.IsDead)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(Owner);
        if (state.ShiningStepsTriggeredThisTurn)
        {
            return;
        }

        state.ShiningStepsTriggeredThisTurn = true;
        Flash();
        if (AstesiaBalanceMode.IsUnleashed)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
        await CardPileCmd.Draw(choiceContext, Owner);
    }
}
