using BaseLib.Commands;
using AstesiaMod.AstesiaModCode.Audio;
using AstesiaMod.AstesiaModCode.Cards.Tokens;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Powers;
using AstesiaMod.AstesiaModCode.Relics;
using AstesiaMod.AstesiaModCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace AstesiaMod.AstesiaModCode.Helpers;

public enum ConstellationSign
{
    Taurus = 0,
    Cygnus = 1,
    Draco = 2,
    Polaris = 3
}

public static class AstesiaCombatHelper
{
    public const int BaseMaxStarOrbit = 5;
    public const int BalancedHardMaxStarOrbit = 10;
    public const int BalancedMaxPulsesPerTurn = 2;

    private static readonly ConstellationSign[] BasicSigns =
    [
        ConstellationSign.Taurus,
        ConstellationSign.Cygnus,
        ConstellationSign.Draco
    ];

    public static int GetSoftOrbitCap(Creature owner)
    {
        int cap = BaseMaxStarOrbit;
        AstrolabeCyclePower? cycle = owner.GetPower<AstrolabeCyclePower>();
        if (cycle != null)
        {
            cap += cycle.Amount;
        }
        if (owner.Player?.GetRelic<TruthAstrolabeRelic>() != null)
        {
            cap += 2;
        }
        if (!AstesiaBalanceMode.IsUnleashed && owner.HasPower<SwordIsStarlightPower>())
        {
            cap += 3;
        }
        return AstesiaBalanceMode.IsUnleashed ? cap : Math.Min(BalancedHardMaxStarOrbit, cap);
    }

    public static int GetHardOrbitCap(Creature owner)
    {
        if (AstesiaBalanceMode.IsUnleashed && owner.HasPower<SwordIsStarlightPower>())
        {
            return int.MaxValue;
        }
        return GetSoftOrbitCap(owner);
    }

    public static bool IsFullOrbit(Creature owner) =>
        owner.GetPowerAmount<StarOrbitPower>() >= BaseMaxStarOrbit
        || owner.HasPower<PrimordialStarCodexPower>();

    public static async Task TriggerStarOrbitPulseAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || owner.IsDead)
        {
            return;
        }

        StarOrbitPower? orbitPower = owner.GetPower<StarOrbitPower>();
        int orbit = orbitPower?.Amount ?? 0;
        if (orbit <= 0)
        {
            return;
        }

        if (!AstesiaBalanceMode.IsUnleashed && owner.Player != null)
        {
            AstesiaTurnState state = AstesiaTurnTracker.Get(owner.Player);
            if (state.PulsesTriggeredThisTurn >= BalancedMaxPulsesPerTurn)
            {
                return;
            }
            state.PulsesTriggeredThisTurn++;
        }

        int pulseBlock = AstesiaBalanceMode.IsUnleashed ? orbit : Math.Max(1, (orbit + 1) / 2);

        orbitPower!.TriggerFlash();
        await CreatureCmd.GainBlock(owner, pulseBlock, ValueProp.Unpowered, null, fast: true);

        ICombatState? combat = owner.CombatState;
        if (combat == null || owner.Player == null || CombatManager.Instance.IsOverOrEnding || owner.IsDead)
        {
            return;
        }

        IReadOnlyList<Creature> enemies = combat.HittableEnemies;
        if (enemies.Count == 0)
        {
            AstesiaStarOrbitVfx.PlayOrbitWardPulse(owner, orbit);
            return;
        }

        Creature target = owner.Player.RunState.Rng.CombatTargets.NextItem(enemies)!;
        if (!target.IsDead)
        {
            AstesiaStarOrbitVfx.PlayPulseStrike(owner, target, orbit);
            await Cmd.CustomScaledWait(0.22f, 0.36f);
            if (CombatManager.Instance.IsOverOrEnding || owner.IsDead || target.IsDead)
            {
                return;
            }
            await CreatureCmd.Damage(
                choiceContext,
                target,
                orbit,
                ValueProp.Unpowered,
                owner,
                cardSource,
                null);
        }
        else
        {
            AstesiaStarOrbitVfx.PlayOrbitWardPulse(owner, orbit);
        }
    }

    public static async Task CauseHpLossAsync(
        PlayerChoiceContext choiceContext,
        Creature target,
        decimal amount,
        Creature? dealer,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || amount <= 0m || target.IsDead || (dealer != null && dealer.IsDead))
        {
            return;
        }

        VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_attack_slash");
        await CreatureCmd.Damage(
            choiceContext,
            target,
            amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            dealer,
            cardSource,
            null);
    }

    public static async Task CauseHpLossToAllAsync(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        decimal amount,
        Creature? dealer,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || amount <= 0m || (dealer != null && dealer.IsDead))
        {
            return;
        }

        foreach (Creature enemy in combatState.HittableEnemies.ToList())
        {
            if (CombatManager.Instance.IsOverOrEnding || (dealer != null && dealer.IsDead))
            {
                break;
            }
            if (!enemy.IsDead)
            {
                await CauseHpLossAsync(choiceContext, enemy, amount, dealer, cardSource);
            }
        }
    }

    public static async Task<int> GainStarOrbitAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        int amount,
        Creature? applier,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || amount <= 0 || owner.IsDead)
        {
            return 0;
        }

        int current = owner.GetPowerAmount<StarOrbitPower>();
        int cap = GetHardOrbitCap(owner);
        int toGain = cap == int.MaxValue ? amount : Math.Max(0, Math.Min(amount, cap - current));
        if (toGain <= 0)
        {
            return 0;
        }

        await PowerCmd.Apply<StarOrbitPower>(choiceContext, owner, toGain, applier, cardSource);
        AstesiaStarOrbitVfx.NotifyOrbitChanged(owner);
        if (owner.Player != null)
        {
            AstesiaTurnTracker.Get(owner.Player).OrbitGainedThisTurn += toGain;
        }

        CeremonialStancePower? stance = owner.GetPower<CeremonialStancePower>();
        if (stance != null)
        {
            await stance.OnStarOrbitGainedAsync(toGain);
        }
        return toGain;
    }

    public static async Task<int> SpendAllStarOrbitAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        CardModel? cardSource = null,
        int retainAtFullOrbit = 0)
    {
        StarOrbitPower? orbit = owner.GetPower<StarOrbitPower>();
        if (orbit == null || orbit.Amount <= 0)
        {
            return 0;
        }

        int effectiveSpent = orbit.Amount;
        int actualDeduct = (retainAtFullOrbit > 0 && IsFullOrbit(owner))
            ? Math.Max(0, effectiveSpent - retainAtFullOrbit)
            : effectiveSpent;

        if (actualDeduct >= orbit.Amount)
        {
            await PowerCmd.Remove(orbit);
        }
        else if (actualDeduct > 0)
        {
            await PowerCmd.ModifyAmount(choiceContext, orbit, -actualDeduct, owner, cardSource);
        }

        await HandleOrbitSpentAsync(choiceContext, owner, actualDeduct, cardSource);
        return effectiveSpent;
    }

    public static async Task<int> SpendStarOrbitAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        int maxToSpend,
        CardModel? cardSource = null)
    {
        StarOrbitPower? orbit = owner.GetPower<StarOrbitPower>();
        if (orbit == null || orbit.Amount <= 0 || maxToSpend <= 0)
        {
            return 0;
        }

        int spent = Math.Min(orbit.Amount, maxToSpend);
        if (spent == orbit.Amount)
        {
            await PowerCmd.Remove(orbit);
        }
        else
        {
            await PowerCmd.ModifyAmount(choiceContext, orbit, -spent, owner, cardSource);
        }

        await HandleOrbitSpentAsync(choiceContext, owner, spent, cardSource);
        return spent;
    }

    private static async Task HandleOrbitSpentAsync(
        PlayerChoiceContext choiceContext,
        Creature owner,
        int spent,
        CardModel? cardSource)
    {
        if (spent <= 0)
        {
            return;
        }

        AstesiaStarOrbitVfx.NotifyOrbitChanged(owner, spentBurst: true);

        if (owner.Player != null)
        {
            AstesiaTurnState state = AstesiaTurnTracker.Get(owner.Player);
            state.OrbitSpentThisTurn += spent;
            state.OrbitSpentThisCombat += spent;
        }

        SwordIsStarlightPower? swordPower = owner.GetPower<SwordIsStarlightPower>();
        if (swordPower != null)
        {
            await swordPower.OnOrbitSpentAsync(choiceContext, cardSource);
        }
    }

    public static async Task ApplyAstralFragileAsync(
        PlayerChoiceContext choiceContext,
        Creature target,
        int baseAmount,
        Creature? applier,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || baseAmount <= 0 || target.IsDead)
        {
            return;
        }

        int bonus = 0;
        if (applier != null && applier.HasPower<UnchartedStarMapPower>())
        {
            bonus += 1;
        }
        if (applier?.Player != null && applier != target)
        {
            UnchartedStarMapPrototypeRelic? proto = applier.Player.GetRelic<UnchartedStarMapPrototypeRelic>();
            if (proto != null)
            {
                AstesiaTurnState protoState = AstesiaTurnTracker.Get(applier.Player);
                if (!protoState.PrototypeExtraFragileUsedThisCombat)
                {
                    protoState.PrototypeExtraFragileUsedThisCombat = true;
                    proto.Flash();
                    bonus += 1;
                }
            }
        }

        int total = baseAmount + bonus;
        await PowerCmd.Apply<AstralFragilePower>(choiceContext, target, total, applier, cardSource);

        if (applier?.Player != null && applier != target)
        {
            ElenaBadgeRelic? badge = applier.Player.GetRelic<ElenaBadgeRelic>();
            if (badge != null)
            {
                await badge.OnAstralFragileAppliedAsync(choiceContext);
            }
        }
    }

    public static async Task ApplyAstralFragileToAllAsync(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        int baseAmount,
        Creature applier,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || baseAmount <= 0 || applier.IsDead)
        {
            return;
        }

        foreach (Creature enemy in combatState.HittableEnemies.ToList())
        {
            if (CombatManager.Instance.IsOverOrEnding || applier.IsDead)
            {
                break;
            }
            await ApplyAstralFragileAsync(choiceContext, enemy, baseAmount, applier, cardSource);
        }
    }

    public static bool HasConstellation(Creature owner, ConstellationSign sign)
    {
        if (owner.HasPower<PolarisSignPower>())
        {
            return true;
        }

        return sign switch
        {
            ConstellationSign.Taurus => owner.HasPower<TaurusSignPower>(),
            ConstellationSign.Cygnus => owner.HasPower<CygnusSignPower>(),
            ConstellationSign.Draco => owner.HasPower<DracoSignPower>(),
            ConstellationSign.Polaris => owner.HasPower<PolarisSignPower>(),
            _ => false
        };
    }

    public static async Task<ConstellationSign> ChooseConstellationAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        ICombatState combatState,
        bool replaceExisting,
        bool notifySwitch,
        CardModel? cardSource = null)
    {
        List<CardModel> options =
        [
            combatState.CreateCard<ChooseTaurusOption>(player),
            combatState.CreateCard<ChooseCygnusOption>(player),
            combatState.CreateCard<ChooseDracoOption>(player)
        ];

        CardModel? picked = await CardSelectCmd.FromChooseACardScreen(choiceContext, options, player, canSkip: false);
        ConstellationSign chosen = picked switch
        {
            ChooseCygnusOption => ConstellationSign.Cygnus,
            ChooseDracoOption => ConstellationSign.Draco,
            _ => ConstellationSign.Taurus
        };

        await SetConstellationAsync(choiceContext, player, chosen, replaceExisting, notifySwitch, cardSource);
        return chosen;
    }

    public static async Task ExecutePenetratingCardAttackAsync(
        PlayerChoiceContext choiceContext,
        CardModel card,
        CardPlay? cardPlay,
        Creature target,
        decimal baseDamage,
        bool forcePenetrate,
        string vfx = "vfx/vfx_attack_slash")
    {
        if (CombatManager.Instance.IsOverOrEnding || card.Owner.Creature.IsDead || target.IsDead)
        {
            return;
        }

        await DamageCmd.Attack(baseDamage)
            .FromCard(card, cardPlay)
            .Targeting(target)
            .WithHitFx(vfx)
            .Execute(choiceContext);
    }

    public static async Task ExecutePenetratingAoeAttackAsync(
        PlayerChoiceContext choiceContext,
        CardModel card,
        CardPlay? cardPlay,
        decimal baseDamage,
        bool forcePenetrate,
        string vfx = "vfx/vfx_attack_slash")
    {
        ICombatState? combat = card.CombatState;
        if (combat == null || CombatManager.Instance.IsOverOrEnding || card.Owner.Creature.IsDead || combat.HittableEnemies.Count == 0)
        {
            return;
        }

        await DamageCmd.Attack(baseDamage)
            .FromCard(card, cardPlay)
            .TargetingAllOpponents(combat)
            .SpawningHitVfxOnEachCreature()
            .WithHitFx(vfx)
            .Execute(choiceContext);
    }

    public static async Task<IReadOnlyList<DamageResult>> ExecuteContextualCardHitAsync(
        PlayerChoiceContext choiceContext,
        AttackContext attackContext,
        CardModel card,
        CardPlay? cardPlay,
        IEnumerable<Creature> targets,
        decimal baseDamage,
        string vfx = "vfx/vfx_attack_slash")
    {
        if (CombatManager.Instance.IsOverOrEnding || card.Owner.Creature.IsDead)
        {
            return [];
        }

        List<DamageTargetData> targetData = targets
            .Where(t => !t.IsDead)
            .Select(t => new DamageTargetData(t)
            {
                hitVfx = vfx,
                playVfxOnCreatureCenter = true
            })
            .ToList();
        if (targetData.Count == 0)
        {
            return [];
        }

        List<DamageResult> results = (await CreatureCmd.Damage(
            choiceContext,
            targetData,
            baseDamage,
            ValueProp.Move,
            card.Owner.Creature,
            card,
            cardPlay)).ToList();
        attackContext.AddHit(results);
        return results;
    }

    public static bool HasAnyConstellation(Creature owner)
    {
        return owner.HasPower<TaurusSignPower>()
            || owner.HasPower<CygnusSignPower>()
            || owner.HasPower<DracoSignPower>()
            || owner.HasPower<PolarisSignPower>();
    }

    public static List<ConstellationSign> GetActiveSigns(Creature owner)
    {
        List<ConstellationSign> active = [];
        if (owner.HasPower<TaurusSignPower>()) active.Add(ConstellationSign.Taurus);
        if (owner.HasPower<CygnusSignPower>()) active.Add(ConstellationSign.Cygnus);
        if (owner.HasPower<DracoSignPower>()) active.Add(ConstellationSign.Draco);
        if (owner.HasPower<PolarisSignPower>()) active.Add(ConstellationSign.Polaris);
        return active;
    }

    public static async Task ClearAllConstellationsAsync(Creature owner)
    {
        if (owner.HasPower<TaurusSignPower>()) await PowerCmd.Remove<TaurusSignPower>(owner);
        if (owner.HasPower<CygnusSignPower>()) await PowerCmd.Remove<CygnusSignPower>(owner);
        if (owner.HasPower<DracoSignPower>()) await PowerCmd.Remove<DracoSignPower>(owner);
        if (owner.HasPower<PolarisSignPower>()) await PowerCmd.Remove<PolarisSignPower>(owner);
    }

    public static async Task<ConstellationSign> RollAndSetConstellationAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        bool allowPolaris,
        float polarisChance,
        bool mustDifferFromCurrent,
        bool replaceExisting,
        bool notifySwitch,
        CardModel? cardSource = null)
    {
        // Deterministic multiplayer-safe RNG tied to RunState.
        Rng rng = player.RunState.Rng.CombatCardSelection;

        if (allowPolaris && polarisChance > 0f && rng.NextFloat() < polarisChance)
        {
            await SetConstellationAsync(choiceContext, player, ConstellationSign.Polaris, replaceExisting, notifySwitch, cardSource);
            return ConstellationSign.Polaris;
        }

        List<ConstellationSign> current = GetActiveSigns(player.Creature);
        List<ConstellationSign> candidates = mustDifferFromCurrent
            ? BasicSigns.Where(s => !current.Contains(s)).ToList()
            : [.. BasicSigns];

        if (candidates.Count == 0)
        {
            candidates = [.. BasicSigns];
        }

        ConstellationSign chosen = rng.NextItem(candidates);
        await SetConstellationAsync(choiceContext, player, chosen, replaceExisting, notifySwitch, cardSource);
        return chosen;
    }

    public static async Task SetConstellationAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        ConstellationSign sign,
        bool replaceExisting,
        bool notifySwitch,
        CardModel? cardSource = null)
    {
        Creature owner = player.Creature;
        if (owner.IsDead)
        {
            return;
        }

        if (replaceExisting)
        {
            await ClearAllConstellationsAsync(owner);
        }

        switch (sign)
        {
            case ConstellationSign.Taurus:
                await PowerCmd.Apply<TaurusSignPower>(choiceContext, owner, 1m, owner, cardSource);
                break;
            case ConstellationSign.Cygnus:
                await PowerCmd.Apply<CygnusSignPower>(choiceContext, owner, 1m, owner, cardSource);
                break;
            case ConstellationSign.Draco:
                await PowerCmd.Apply<DracoSignPower>(choiceContext, owner, 1m, owner, cardSource);
                break;
            case ConstellationSign.Polaris:
                await PowerCmd.Apply<PolarisSignPower>(choiceContext, owner, 1m, owner, cardSource);
                break;
        }

        AstesiaStarOrbitVfx.NotifyOrbitChanged(owner);
        AstesiaVoiceManager.PlayConstellationVoice(player, sign);

        if (notifySwitch)
        {
            AstesiaTurnState state = AstesiaTurnTracker.Get(player);
            state.SignSwitchesThisTurn++;
            state.SignSwitchesThisCombat++;

            await TriggerStarOrbitPulseAsync(choiceContext, owner, cardSource);

            StarSurgePower? surge = owner.GetPower<StarSurgePower>();
            if (surge != null)
            {
                await surge.OnConstellationSwitchedAsync(choiceContext);
            }

            FrlibePalacePower? frlibe = owner.GetPower<FrlibePalacePower>();
            if (frlibe != null)
            {
                await frlibe.OnConstellationSwitchedAsync(choiceContext);
            }

            CelestialAtlasPower? atlas = owner.GetPower<CelestialAtlasPower>();
            if (atlas != null)
            {
                await atlas.OnConstellationSwitchedAsync(choiceContext);
            }

            ShiningStepsTicketRelic? ticket = player.GetRelic<ShiningStepsTicketRelic>();
            if (ticket != null)
            {
                await ticket.OnConstellationSwitchedAsync(choiceContext);
            }
        }
    }

    public static async Task<ScryResult> DivinateAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        int amount)
    {
        ScryResult result = await ScryCmd.Execute(choiceContext, player, amount);
        AstesiaTurnState state = AstesiaTurnTracker.Get(player);
        state.HasDivinatedThisTurn = true;
        state.DivinationsThisTurn++;
        state.TotalDivinationsThisCombat++;
        state.CardsDiscardedViaScryThisTurn += result.Discarded.Count;
        state.TotalScryDiscardsThisCombat += result.Discarded.Count;
        return result;
    }

    public static CardModel CreateRandomStarlightToken(Player player, ICombatState combatState, bool upgraded = false)
    {
        // Deterministic multiplayer-safe card generation RNG.
        Rng rng = player.RunState.Rng.CombatCardGeneration;
        int roll = rng.NextInt(5);
        CardModel token = roll switch
        {
            0 => combatState.CreateCard<StarShardSlash>(player),
            1 => combatState.CreateCard<StarCurtain>(player),
            2 => combatState.CreateCard<GlimmerRevelation>(player),
            3 => combatState.CreateCard<SignFragment>(player),
            _ => combatState.CreateCard<MeteorAfterglow>(player)
        };
        if (upgraded && token.IsUpgradable)
        {
            CardCmd.Upgrade(token);
        }
        return token;
    }

    public static async Task<CardModel?> AddRandomStarlightTokenToHandAsync(
        Player player,
        ICombatState combatState,
        bool upgraded = false)
    {
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return null;
        }
        CardModel token = CreateRandomStarlightToken(player, combatState, upgraded);
        await CardPileCmd.AddGeneratedCardToCombat(token, PileType.Hand, player);
        return token;
    }

    public static IReadOnlyList<CardModel> CreateDistinctStarlightTokens(
        Player player,
        ICombatState combatState,
        int count,
        bool upgraded = false)
    {
        Rng rng = player.RunState.Rng.CombatCardGeneration;
        List<int> indices = [0, 1, 2, 3, 4];
        List<CardModel> result = [];
        for (int i = 0; i < count && indices.Count > 0; i++)
        {
            int pickIdx = rng.NextInt(indices.Count);
            int choice = indices[pickIdx];
            indices.RemoveAt(pickIdx);
            CardModel token = choice switch
            {
                0 => combatState.CreateCard<StarShardSlash>(player),
                1 => combatState.CreateCard<StarCurtain>(player),
                2 => combatState.CreateCard<GlimmerRevelation>(player),
                3 => combatState.CreateCard<SignFragment>(player),
                _ => combatState.CreateCard<MeteorAfterglow>(player)
            };
            if (upgraded && token.IsUpgradable)
            {
                CardCmd.Upgrade(token);
            }
            result.Add(token);
        }
        return result;
    }

    public static async Task CheckAndTriggerResonanceAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? cardSource = null)
    {
        if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
        {
            return;
        }

        AstesiaTurnState state = AstesiaTurnTracker.Get(player);
        if (state.ResonanceTriggeredThisTurn || !state.HasAttackedThisTurn || !state.HasGainedBlockThisTurn)
        {
            return;
        }

        RelicModel? astrolabe = (RelicModel?)player.GetRelic<TruthAstrolabeRelic>() ?? player.GetRelic<UbicaAstrolabeRelic>();
        if (astrolabe == null)
        {
            return;
        }

        state.ResonanceTriggeredThisTurn = true;
        state.TotalResonancesThisCombat++;
        astrolabe.Flash();
        await GainStarOrbitAsync(choiceContext, player.Creature, 1, player.Creature, cardSource);
        await TriggerStarOrbitPulseAsync(choiceContext, player.Creature, cardSource);

        if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
        {
            return;
        }

        StarCoreWatchPower? watch = player.Creature.GetPower<StarCoreWatchPower>();
        if (watch != null)
        {
            await watch.OnResonanceTriggeredAsync(choiceContext);
        }

        DawnAndRefulgencePower? dawn = player.Creature.GetPower<DawnAndRefulgencePower>();
        if (dawn != null)
        {
            await dawn.OnResonanceTriggeredAsync(choiceContext);
        }

        WarfarinSampleTubeRelic? tube = player.GetRelic<WarfarinSampleTubeRelic>();
        if (tube != null)
        {
            await tube.OnResonanceTriggeredAsync(choiceContext);
        }
    }
}
