using System.Reflection;
using System.Runtime.CompilerServices;
using AstesiaMod.AstesiaModCode.Audio;
using AstesiaMod.AstesiaModCode.Cards;
using AstesiaMod.AstesiaModCode.Cards.Tokens;
using AstesiaMod.AstesiaModCode.Character;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Relics;
using AstesiaMod.AstesiaModCode.Visuals;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace AstesiaMod.AstesiaModCode.Patches;

internal static class AstesiaCharSelectCoordinator
{
    private const string AstesiaBgScenePath = $"{MainFile.ResPath}/scenes/astesia_bg.tscn";

    private static readonly ConditionalWeakTable<Control, AstesiaCharSelectSkinPanel> Panels = new();
    private static readonly ConditionalWeakTable<Control, object> GuardedScreens = new();
    private static readonly List<WeakReference<Control>> ActiveSelectScreens = [];

    static AstesiaCharSelectCoordinator()
    {
        AstesiaBalanceMode.ModeChanged += RefreshActiveSelectScreenStats;
    }

    public static void RefreshActiveSelectScreenStats()
    {
        Astesia astesia = ModelDb.Character<Astesia>();
        int hp = astesia.StartingHp;
        RelicModel? starterRelic = astesia.StartingRelics.FirstOrDefault();

        for (int i = ActiveSelectScreens.Count - 1; i >= 0; i--)
        {
            if (!ActiveSelectScreens[i].TryGetTarget(out Control? screen)
                || !GodotObject.IsInstanceValid(screen))
            {
                ActiveSelectScreens.RemoveAt(i);
                continue;
            }

            if (!Panels.TryGetValue(screen, out AstesiaCharSelectSkinPanel? panel)
                || !panel.IsValid
                || !panel.Root.Visible)
            {
                continue;
            }

            FieldInfo? hpField = AccessTools.Field(screen.GetType(), "_hp");
            if (hpField?.GetValue(screen) is MegaLabel hpLabel && GodotObject.IsInstanceValid(hpLabel))
            {
                hpLabel.SetTextAutoSize($"{hp}/{hp}");
            }

            FieldInfo? relicDescField = AccessTools.Field(screen.GetType(), "_relicDescription");
            if (starterRelic != null
                && relicDescField?.GetValue(screen) is MegaRichTextLabel relicDesc
                && GodotObject.IsInstanceValid(relicDesc))
            {
                relicDesc.Text = starterRelic.DynamicDescription.GetFormattedText();
            }
        }
    }

    private static void TrackSelectScreen(Control screen)
    {
        for (int i = ActiveSelectScreens.Count - 1; i >= 0; i--)
        {
            if (!ActiveSelectScreens[i].TryGetTarget(out Control? existing)
                || !GodotObject.IsInstanceValid(existing))
            {
                ActiveSelectScreens.RemoveAt(i);
                continue;
            }
            if (ReferenceEquals(existing, screen))
            {
                return;
            }
        }
        ActiveSelectScreens.Add(new WeakReference<Control>(screen));
    }

    public static void BindLobbyFromScreen(Control screen)
    {
        FieldInfo? lobbyField = AccessTools.Field(screen.GetType(), "_lobby");
        if (lobbyField?.GetValue(screen) is StartRunLobby lobby)
        {
            AstesiaBalanceMode.BindStartRunLobby(lobby);
        }
    }

    public static void SuppressUnderConstruction(Control? screen)
    {
        if (screen == null || !GodotObject.IsInstanceValid(screen))
        {
            return;
        }

        Control? banner = screen.GetNodeOrNull<Control>("%UnderConstruction")
            ?? screen.GetNodeOrNull<Control>("UnderConstruction");
        if (banner != null && GodotObject.IsInstanceValid(banner))
        {
            banner.Visible = false;
        }

        foreach (Node child in screen.GetChildren())
        {
            if (child is NUnderConstruction uc && GodotObject.IsInstanceValid(uc))
            {
                uc.Visible = false;
            }
        }
    }

    public static void HidePanel(Control? screen)
    {
        if (screen == null)
        {
            return;
        }

        SuppressUnderConstruction(screen);

        if (Panels.TryGetValue(screen, out AstesiaCharSelectSkinPanel? panel))
        {
            if (!panel.IsValid)
            {
                Panels.Remove(screen);
                return;
            }

            panel.SetVisible(false);
        }
    }

    public static void ApplySelectBgIfAstesia(Control? bgContainer)
    {
        if (bgContainer == null || !GodotObject.IsInstanceValid(bgContainer))
        {
            return;
        }

        foreach (Node child in bgContainer.GetChildren())
        {
            if (child is Control bgRoot
                && GodotObject.IsInstanceValid(bgRoot)
                && !bgRoot.IsQueuedForDeletion()
                && IsAstesiaBgNode(bgRoot)
                && bgRoot.GetNodeOrNull<TextureRect>("Background") != null)
            {
                AstesiaSkinVisuals.ApplySelectBgVisuals(bgRoot);
            }
        }
    }

    public static void OnCharacterSelected(
        Control screen,
        Control? bgContainer,
        NCharacterSelectButton? charSelectButton,
        bool playVoice)
    {
        SuppressUnderConstruction(screen);

        if (Panels.TryGetValue(screen, out AstesiaCharSelectSkinPanel? panel) && !panel.IsValid)
        {
            Panels.Remove(screen);
            panel = null;
        }

        bool isAstesia = charSelectButton != null
            && !charSelectButton.IsRandom
            && !charSelectButton.IsLocked
            && charSelectButton.Character is Astesia;

        if (!isAstesia)
        {
            panel?.SetVisible(false);
            return;
        }

        ApplySelectBgIfAstesia(bgContainer);

        if (panel == null)
        {
            panel = new AstesiaCharSelectSkinPanel();
            Panels.AddOrUpdate(screen, panel);
            screen.AddChild(panel.Root);
            panel.StartPreviewIdle();
        }
        else
        {
            panel.SyncSelectionState();
        }

        EnsureScreenGuards(screen, bgContainer);
        TrackSelectScreen(screen);
        BindLobbyFromScreen(screen);
        panel.SetVisible(true);
        RefreshActiveSelectScreenStats();

        if (playVoice)
        {
            AstesiaVoiceManager.PlaySelectVoice();
        }
    }

    public static void OnDreadVisualsUpdated(
        NDreadScreen screen,
        Control? bgContainer,
        CharacterModel? characterModel)
    {
        SuppressUnderConstruction(screen);

        if (characterModel is Astesia)
        {
            ApplySelectBgIfAstesia(bgContainer);
        }
        else
        {
            HidePanel(screen);
        }
    }

    private static void EnsureScreenGuards(Control screen, Control? bgContainer)
    {
        if (GuardedScreens.TryGetValue(screen, out _))
        {
            return;
        }

        GuardedScreens.AddOrUpdate(screen, new object());
        screen.VisibilityChanged += () =>
        {
            if (!GodotObject.IsInstanceValid(screen) || !screen.Visible)
            {
                HidePanel(screen);
            }
        };

        if (bgContainer != null && GodotObject.IsInstanceValid(bgContainer))
        {
            bgContainer.ChildOrderChanged += () =>
                Callable.From(() => VerifyBgMatchesAstesia(screen, bgContainer)).CallDeferred();
        }
    }

    private static void VerifyBgMatchesAstesia(Control screen, Control bgContainer)
    {
        if (!GodotObject.IsInstanceValid(screen) || !GodotObject.IsInstanceValid(bgContainer))
        {
            return;
        }

        if (!Panels.TryGetValue(screen, out AstesiaCharSelectSkinPanel? panel)
            || !panel.IsValid
            || !panel.Root.Visible)
        {
            return;
        }

        bool hasAstesiaBg = false;
        foreach (Node child in bgContainer.GetChildren())
        {
            if (GodotObject.IsInstanceValid(child) && !child.IsQueuedForDeletion() && IsAstesiaBgNode(child))
            {
                hasAstesiaBg = true;
                break;
            }
        }

        if (!hasAstesiaBg)
        {
            panel.SetVisible(false);
        }
    }

    private static bool IsAstesiaBgNode(Node node)
    {
        if (string.Equals(node.SceneFilePath, AstesiaBgScenePath, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string name = node.Name.ToString();
        return name == "AstesiaSelectBg" || name.Contains("ASTESIA", StringComparison.OrdinalIgnoreCase);
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
public static class CharSelectSkinAndVoicePatch
{
    private static readonly FieldInfo? BgContainerField =
        AccessTools.Field(typeof(NCharacterSelectScreen), "_bgContainer");

    [HarmonyPostfix]
    private static void Postfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton)
    {
        AstesiaCharSelectCoordinator.OnCharacterSelected(
            __instance,
            BgContainerField?.GetValue(__instance) as Control,
            charSelectButton,
            playVoice: true);
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuOpened))]
public static class CharSelectOpenResetPatch
{
    [HarmonyPrefix]
    private static void Prefix(NCharacterSelectScreen __instance)
    {
        AstesiaCharSelectCoordinator.HidePanel(__instance);
    }

    [HarmonyPostfix]
    private static void Postfix(NCharacterSelectScreen __instance)
    {
        AstesiaCharSelectCoordinator.BindLobbyFromScreen(__instance);
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuClosed))]
public static class CharSelectCloseResetPatch
{
    [HarmonyPrefix]
    private static void Prefix(NCharacterSelectScreen __instance)
    {
        AstesiaCharSelectCoordinator.HidePanel(__instance);
        AstesiaBalanceMode.BindStartRunLobby(null);
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.InitializeMultiplayerAsHost))]
public static class CharSelectMultiplayerHostLobbyPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCharacterSelectScreen __instance)
    {
        AstesiaCharSelectCoordinator.BindLobbyFromScreen(__instance);
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.InitializeMultiplayerAsClient))]
public static class CharSelectMultiplayerClientLobbyPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCharacterSelectScreen __instance)
    {
        AstesiaCharSelectCoordinator.BindLobbyFromScreen(__instance);
    }
}

[HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen.SelectCharacter))]
public static class BlitzSelectSkinAndVoicePatch
{
    private static readonly FieldInfo? BgContainerField =
        AccessTools.Field(typeof(NBlitzScreen), "_bgContainer");

    [HarmonyPostfix]
    private static void Postfix(NBlitzScreen __instance, NCharacterSelectButton charSelectButton)
    {
        AstesiaCharSelectCoordinator.OnCharacterSelected(
            __instance,
            BgContainerField?.GetValue(__instance) as Control,
            charSelectButton,
            playVoice: true);
    }
}

[HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen.OnSubmenuOpened))]
public static class BlitzOpenResetPatch
{
    [HarmonyPrefix]
    private static void Prefix(NBlitzScreen __instance)
    {
        AstesiaCharSelectCoordinator.HidePanel(__instance);
    }
}

[HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen.OnSubmenuClosed))]
public static class BlitzCloseResetPatch
{
    [HarmonyPrefix]
    private static void Prefix(NBlitzScreen __instance)
    {
        AstesiaCharSelectCoordinator.HidePanel(__instance);
    }
}

[HarmonyPatch(typeof(NDreadScreen), nameof(NDreadScreen.SelectCharacter))]
public static class DreadSelectSkinAndVoicePatch
{
    private static readonly FieldInfo? BgContainerField =
        AccessTools.Field(typeof(NDreadScreen), "_bgContainer");

    [HarmonyPostfix]
    private static void Postfix(NDreadScreen __instance, NCharacterSelectButton charSelectButton)
    {
        AstesiaCharSelectCoordinator.OnCharacterSelected(
            __instance,
            BgContainerField?.GetValue(__instance) as Control,
            charSelectButton,
            playVoice: true);
    }
}

[HarmonyPatch(typeof(NDreadScreen), "SetSelectedCharacterVisuals")]
public static class DreadVisualsSkinPatch
{
    private static readonly FieldInfo? BgContainerField =
        AccessTools.Field(typeof(NDreadScreen), "_bgContainer");

    [HarmonyPostfix]
    private static void Postfix(NDreadScreen __instance, CharacterModel characterModel)
    {
        AstesiaCharSelectCoordinator.OnDreadVisualsUpdated(
            __instance,
            BgContainerField?.GetValue(__instance) as Control,
            characterModel);
    }
}

[HarmonyPatch(typeof(NDreadScreen), nameof(NDreadScreen.OnSubmenuOpened))]
public static class DreadOpenResetPatch
{
    [HarmonyPrefix]
    private static void Prefix(NDreadScreen __instance)
    {
        AstesiaCharSelectCoordinator.HidePanel(__instance);
    }
}

[HarmonyPatch(typeof(NDreadScreen), nameof(NDreadScreen.OnSubmenuClosed))]
public static class DreadCloseResetPatch
{
    [HarmonyPrefix]
    private static void Prefix(NDreadScreen __instance)
    {
        AstesiaCharSelectCoordinator.HidePanel(__instance);
    }
}

[HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
public static class RestSiteSpinePatch
{
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void Prefix(NRestSiteCharacter __instance)
    {
        if (__instance.Player?.Character is Astesia)
        {
            AstesiaSkinVisuals.AttachRestSiteSpine(__instance);
        }
    }
}

[HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready))]
public static class MerchantSpinePatch
{
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void Prefix(NMerchantCharacter __instance)
    {
        if (__instance.GetNodeOrNull("AstesiaMerchantAnchor") != null)
        {
            AstesiaSkinVisuals.AttachMerchantSpine(__instance);
        }
    }
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
public static class CreatureAnimFeedbackPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCreature __instance, string trigger)
    {
        if (__instance.Entity.Player?.Character is not Astesia)
        {
            return;
        }

        if (trigger is "Hit" or "hit")
        {
            AstesiaSkinVisuals.PlayHitFeedbackTween(__instance);
        }
        else if (trigger is "Attack" or "Cast" or "PowerUp")
        {
            AstesiaVoiceManager.PlayBattleCry(__instance.Entity);
        }
    }
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
public static class CreatureDeathVoicePatch
{
    [HarmonyPostfix]
    private static void Postfix(NCreature __instance)
    {
        if (__instance.Entity.Player?.Character is Astesia)
        {
            AstesiaVoiceManager.PlayDeathVoice(__instance.Entity);
        }
    }
}

[HarmonyPatch(typeof(NUnderConstruction), nameof(NUnderConstruction._Ready))]
public static class HideUnderConstructionBannerPatch
{
    [HarmonyPostfix]
    private static void Postfix(NUnderConstruction __instance)
    {
        __instance.Visible = false;
    }
}

[HarmonyPatch(typeof(NRun), nameof(NRun._Ready))]
public static class RunCombatVoiceLifecyclePatch
{
    private static readonly ConditionalWeakTable<NRun, object> SubscribedRuns = new();

    [HarmonyPostfix]
    private static void Postfix(NRun __instance)
    {
        CombatManager.Instance.CombatBegan -= AstesiaVoiceManager.PlayCombatStartVoice;
        CombatManager.Instance.CombatBegan += AstesiaVoiceManager.PlayCombatStartVoice;
        CombatManager.Instance.CombatWon -= AstesiaVoiceManager.PlayVictoryVoice;
        CombatManager.Instance.CombatWon += AstesiaVoiceManager.PlayVictoryVoice;

        if (!SubscribedRuns.TryGetValue(__instance, out _))
        {
            SubscribedRuns.AddOrUpdate(__instance, new object());
            __instance.TreeExiting += UnsubscribeCombatEvents;
        }
    }

    private static void UnsubscribeCombatEvents()
    {
        CombatManager.Instance.CombatBegan -= AstesiaVoiceManager.PlayCombatStartVoice;
        CombatManager.Instance.CombatWon -= AstesiaVoiceManager.PlayVictoryVoice;
    }
}

[HarmonyPatch(typeof(Creature), nameof(Creature.CreateVisuals))]
public static class CreatureVisualsOwnerScopePatch
{
    [HarmonyPrefix]
    private static void Prefix(Creature __instance, out bool __state)
    {
        if (__instance.Player?.Character is Astesia)
        {
            AstesiaSkinVisuals.PushVisualsOwner(__instance.Player);
            __state = true;
        }
        else
        {
            __state = false;
        }
    }

    [HarmonyFinalizer]
    private static void Finalizer(bool __state)
    {
        if (__state)
        {
            AstesiaSkinVisuals.PopVisualsOwner();
        }
    }
}

[HarmonyPatch(typeof(NMerchantRoom), "AfterRoomIsLoaded")]
public static class MerchantRoomSkinOwnerPatch
{
    private static readonly FieldInfo? PlayersField =
        AccessTools.Field(typeof(NMerchantRoom), "_players");

    [HarmonyPostfix]
    private static void Postfix(NMerchantRoom __instance)
    {
        if (PlayersField?.GetValue(__instance) is not IReadOnlyList<Player> players)
        {
            return;
        }

        IReadOnlyList<NMerchantCharacter> visuals = __instance.PlayerVisuals;
        int count = Math.Min(players.Count, visuals.Count);
        for (int i = 0; i < count; i++)
        {
            if (players[i].Character is Astesia)
            {
                AstesiaSkinVisuals.BindMerchantSpineOwner(visuals[i], players[i]);
            }
        }
    }
}

[HarmonyPatch(typeof(NFakeMerchant), "AfterRoomIsLoaded")]
public static class FakeMerchantSkinOwnerPatch
{
    private static readonly FieldInfo? PlayersField =
        AccessTools.Field(typeof(NFakeMerchant), "_players");

    [HarmonyPrefix]
    private static void Prefix()
    {
        AstesiaSkinVisuals.BeginCapturedCombatSpines();
    }

    [HarmonyFinalizer]
    private static void Finalizer(NFakeMerchant __instance)
    {
        List<Node2D> capturedSpines = AstesiaSkinVisuals.EndCapturedCombatSpines();
        if (capturedSpines.Count == 0 || PlayersField?.GetValue(__instance) is not IReadOnlyList<Player> players)
        {
            return;
        }

        List<Player> astesiaPlayers = players.Where(p => p.Character is Astesia).ToList();
        int count = Math.Min(capturedSpines.Count, astesiaPlayers.Count);
        for (int i = 0; i < count; i++)
        {
            AstesiaSkinVisuals.BindCombatSpineOwner(capturedSpines[i], astesiaPlayers[i], isFakeMerchant: true);
        }
    }
}

[HarmonyPatch(typeof(NMultiplayerLoadGameScreen), "AfterMultiplayerStarted")]
public static class MultiplayerLoadGameBgSkinPatch
{
    private static readonly FieldInfo? BgContainerField =
        AccessTools.Field(typeof(NMultiplayerLoadGameScreen), "_bgContainer");

    [HarmonyPostfix]
    private static void Postfix(NMultiplayerLoadGameScreen __instance)
    {
        AstesiaCharSelectCoordinator.ApplySelectBgIfAstesia(BgContainerField?.GetValue(__instance) as Control);
    }
}

[HarmonyPatch(typeof(RunManager), "InitializeShared")]
public static class RunManagerSkinSyncInitializePatch
{
    [HarmonyPrefix]
    private static void Prefix()
    {
        AstesiaMultiplayerSkinSync.ResetRunState();
        AstesiaBalanceMode.OnRunInitializeShared();
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.Launch))]
public static class RunManagerSkinSyncLaunchPatch
{
    [HarmonyPostfix]
    private static void Postfix(RunState __result)
    {
        AstesiaMultiplayerSkinSync.OnRunLaunched(__result);
        AstesiaBalanceMode.OnRunLaunched(__result);
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.CleanUp))]
public static class RunManagerSkinSyncCleanUpPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        AstesiaMultiplayerSkinSync.ResetRunState();
        AstesiaBalanceMode.OnRunCleanUp();
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.Description), MethodType.Getter)]
public static class AstesiaCardUnleashedDescriptionPatch
{
    [HarmonyPostfix]
    private static void Postfix(CardModel __instance, ref LocString __result)
    {
        if (!AstesiaBalanceMode.IsUnleashed)
        {
            return;
        }

        if (__instance is AstesiaModCard or AstesiaTokenCard or AstesiaChoiceOptionCard)
        {
            string key = __instance.Id.Entry + ".unleashedDescription";
            if (LocString.Exists("cards", key))
            {
                __result = new LocString("cards", key);
            }
        }
    }
}

[HarmonyPatch(typeof(RelicModel), "Description", MethodType.Getter)]
public static class AstesiaRelicUnleashedDescriptionPatch
{
    [HarmonyPostfix]
    private static void Postfix(RelicModel __instance, ref LocString __result)
    {
        if (!AstesiaBalanceMode.IsUnleashed)
        {
            return;
        }

        if (__instance is AstesiaModRelic)
        {
            string key = __instance.Id.Entry + ".unleashedDescription";
            if (LocString.Exists("relics", key))
            {
                __result = new LocString("relics", key);
            }
        }
    }
}

[HarmonyPatch(typeof(DustyTome), nameof(DustyTome.AfterObtained))]
public static class DustyTomeAstesiaFallbackPatch
{
    [HarmonyPrefix]
    private static void Prefix(DustyTome __instance)
    {
        if (__instance.AncientCard == null && __instance.Owner?.Character is Astesia)
        {
            __instance.SetupForPlayer(__instance.Owner);
        }
    }
}
