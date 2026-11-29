using BaseLib.Cards.Variables;
using BaseLib.Extensions;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Potions;

public class StarOrbitElixir : AstesiaModPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Orbit", 2m)];

    public override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StarOrbitPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block)
    ];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await AstesiaCombatHelper.GainStarOrbitAsync(
            choiceContext,
            Owner.Creature,
            DynamicVars["Orbit"].IntValue,
            Owner.Creature);
        await AstesiaCombatHelper.TriggerStarOrbitPulseAsync(choiceContext, Owner.Creature);
    }
}

public class AstralFragileFlask : AstesiaModPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.AllEnemies;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Fragile", AstesiaBalanceMode.Pick(2m, 3m)),
        new DamageVar(AstesiaBalanceMode.Pick(5m, 6m), ValueProp.Unblockable | ValueProp.Unpowered)
    ];

    public override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AstralFragilePower>()];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        ICombatState? combatState = Owner.Creature.CombatState;
        if (combatState == null)
        {
            return;
        }

        foreach (Creature enemy in combatState.HittableEnemies.ToList())
        {
            if (enemy.IsDead)
            {
                continue;
            }
            await AstesiaCombatHelper.ApplyAstralFragileAsync(
                choiceContext,
                enemy,
                DynamicVars["Fragile"].IntValue,
                Owner.Creature);
            if (!enemy.IsDead)
            {
                VfxCmd.PlayOnCreatureCenter(enemy, "vfx/vfx_attack_slash");
                await CreatureCmd.Damage(
                    choiceContext,
                    enemy,
                    DynamicVars.Damage.BaseValue,
                    ValueProp.Unblockable | ValueProp.Unpowered,
                    Owner.Creature,
                    null,
                    null);
            }
        }
    }
}

public class PolarisDraught : AstesiaModPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ScryVar(AstesiaBalanceMode.Pick(2m, 3m)),
        new CardsVar(AstesiaBalanceMode.Pick(1, 2))
    ];

    public override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<PolarisSignPower>()];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await AstesiaCombatHelper.SetConstellationAsync(
            choiceContext,
            Owner,
            ConstellationSign.Polaris,
            replaceExisting: true,
            notifySwitch: true);
        await AstesiaCombatHelper.DivinateAsync(choiceContext, Owner, DynamicVars.Scry().IntValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}
