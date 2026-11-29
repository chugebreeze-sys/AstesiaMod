using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;

namespace AstesiaMod.AstesiaModCode.Helpers;

/// <summary>
/// Per-player, per-combat turn state isolated via ConditionalWeakTable so co-op runs
/// (including multiple Astesia players) never share mutable static combat state.
/// </summary>
public sealed class AstesiaTurnState
{
    public bool HasAttackedThisTurn { get; set; }
    public bool HasGainedBlockThisTurn { get; set; }
    public bool ResonanceTriggeredThisTurn { get; set; }
    public bool HasDivinatedThisTurn { get; set; }
    public int DivinationsThisTurn { get; set; }
    public int SignSwitchesThisTurn { get; set; }
    public int SignSwitchesThisCombat { get; set; }
    public int CardsPlayedThisTurnForCygnus { get; set; }
    public int CygnusDrawsThisTurn { get; set; }
    public int CygnusEnergyGainedThisTurn { get; set; }
    public bool FirstTaurusAttackUsed { get; set; }
    public bool FirstCygnusEnergyUsed { get; set; }
    public bool FirstDracoHitUsed { get; set; }
    public bool FirstMorningAlarmUsed { get; set; }
    public int TwinStarsTriggersThisTurn { get; set; }
    public int StarsWitnessTriggersThisTurn { get; set; }
    public bool StarlightPierceEnergyUsed { get; set; }
    public CardType? LastPlayedCardType { get; set; }
    public int TurnCounter { get; set; }
    public int AttacksPlayedThisTurn { get; set; }
    public int SkillsPlayedThisTurn { get; set; }
    public int OrbitGainedThisTurn { get; set; }
    public int OrbitSpentThisTurn { get; set; }
    public int PulsesTriggeredThisTurn { get; set; }
    public int StarSurgeTriggersThisTurn { get; set; }
    public int FrlibeTriggersThisTurn { get; set; }
    public bool OrbitRefundUsedThisTurn { get; set; }
    public int CardsDiscardedViaScryThisTurn { get; set; }
    public bool StarChartFragmentUsedThisTurn { get; set; }
    public bool ShiningStepsTriggeredThisTurn { get; set; }
    public int OrbitSpentThisCombat { get; set; }
    public int TotalDivinationsThisCombat { get; set; }
    public int TotalScryDiscardsThisCombat { get; set; }
    public int TotalResonancesThisCombat { get; set; }
    public bool WarfarinTubeTriggeredThisCombat { get; set; }
    public bool PrototypeExtraFragileUsedThisCombat { get; set; }
    public int LastResetTurnNumber { get; private set; }

    public void ResetTurn() => ResetTurn(LastResetTurnNumber);

    public void ResetTurn(int turnNumber)
    {
        HasAttackedThisTurn = false;
        HasGainedBlockThisTurn = false;
        ResonanceTriggeredThisTurn = false;
        HasDivinatedThisTurn = false;
        DivinationsThisTurn = 0;
        SignSwitchesThisTurn = 0;
        CardsPlayedThisTurnForCygnus = 0;
        CygnusDrawsThisTurn = 0;
        CygnusEnergyGainedThisTurn = 0;
        FirstTaurusAttackUsed = false;
        FirstCygnusEnergyUsed = false;
        FirstDracoHitUsed = false;
        FirstMorningAlarmUsed = false;
        TwinStarsTriggersThisTurn = 0;
        StarsWitnessTriggersThisTurn = 0;
        StarlightPierceEnergyUsed = false;
        LastPlayedCardType = null;
        AttacksPlayedThisTurn = 0;
        SkillsPlayedThisTurn = 0;
        OrbitGainedThisTurn = 0;
        OrbitSpentThisTurn = 0;
        PulsesTriggeredThisTurn = 0;
        StarSurgeTriggersThisTurn = 0;
        FrlibeTriggersThisTurn = 0;
        OrbitRefundUsedThisTurn = false;
        CardsDiscardedViaScryThisTurn = 0;
        StarChartFragmentUsedThisTurn = false;
        ShiningStepsTriggeredThisTurn = false;
        LastResetTurnNumber = turnNumber;
        TurnCounter++;
    }
}

public static class AstesiaTurnTracker
{
    private static readonly ConditionalWeakTable<PlayerCombatState, AstesiaTurnState> States = new();

    public static AstesiaTurnState Get(Player player)
    {
        PlayerCombatState? pcs = player.PlayerCombatState;
        if (pcs == null)
        {
            return new AstesiaTurnState();
        }

        AstesiaTurnState state = States.GetOrCreateValue(pcs);
        int turn = pcs.TurnNumber;
        if (turn > 0 && state.LastResetTurnNumber != turn)
        {
            state.ResetTurn(turn);
        }
        return state;
    }

    public static void ResetTurn(Player player)
    {
        PlayerCombatState? pcs = player.PlayerCombatState;
        if (pcs == null)
        {
            return;
        }

        AstesiaTurnState state = States.GetOrCreateValue(pcs);
        int turn = pcs.TurnNumber;
        if (turn > 0)
        {
            if (state.LastResetTurnNumber != turn)
            {
                state.ResetTurn(turn);
            }
        }
        else
        {
            state.ResetTurn();
        }
    }
}
