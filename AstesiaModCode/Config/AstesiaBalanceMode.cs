using System.Reflection;
using AstesiaMod.AstesiaModCode.Cards.Tokens;
using AstesiaMod.AstesiaModCode.Character;
using AstesiaMod.AstesiaModCode.Relics;
using BaseLib.Abstracts;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace AstesiaMod.AstesiaModCode.Config;

/// <summary>
/// Network message to synchronize Astesia's "Unleash True Starry Sky" (pre-nerf / balanced) toggle
/// across multiplayer lobbies and runs so all clients simulate identical gameplay numbers and logic.
/// </summary>
public sealed class AstesiaBalanceSyncMessage : ICustomMessage
{
    public const byte ProtocolVersion = 1;

    public byte Version = ProtocolVersion;
    public bool Unleashed;
    public bool IsRunLock;
    public bool RequestReplies;

    public AstesiaBalanceSyncMessage()
    {
    }

    public AstesiaBalanceSyncMessage(bool unleashed, bool isRunLock, bool requestReplies)
    {
        Version = ProtocolVersion;
        Unleashed = unleashed;
        IsRunLock = isRunLock;
        RequestReplies = requestReplies;
    }

    public bool ShouldBroadcast => true;
    public bool ShouldBuffer => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.Debug;

    public void Serialize(PacketWriter writer)
    {
        writer.WriteByte(Version);
        writer.WriteBool(Unleashed);
        writer.WriteBool(IsRunLock);
        writer.WriteBool(RequestReplies);
    }

    public void Deserialize(PacketReader reader)
    {
        Version = reader.ReadByte();
        Unleashed = reader.ReadBool();
        IsRunLock = reader.ReadBool();
        RequestReplies = reader.ReadBool();
    }

    public void HandleMessage(ulong senderId)
    {
        if (Version != ProtocolVersion)
        {
            return;
        }

        AstesiaBalanceMode.OnSyncMessageReceived(senderId, Unleashed, IsRunLock, RequestReplies);
    }
}

/// <summary>
/// Central dual-mode balance controller for AstesiaMod:
/// - Balanced (default, IsUnleashed == false): tuned to vanilla STS2 A10 power curves.
/// - Unleashed ("解放真实星空", IsUnleashed == true): restores original pre-nerf numbers & mechanics.
/// Synchronized in multiplayer lobbies and locked per run to guarantee zero desync.
/// </summary>
public static class AstesiaBalanceMode
{
    private static readonly FieldInfo? CardDynamicVarsField = AccessTools.Field(typeof(CardModel), "_dynamicVars");
    private static readonly FieldInfo? CardEnergyCostField = AccessTools.Field(typeof(CardModel), "_energyCost");
    private static readonly FieldInfo? CardKeywordsField = AccessTools.Field(typeof(CardModel), "_keywords");
    private static readonly FieldInfo? RelicDynamicVarsField = AccessTools.Field(typeof(RelicModel), "_dynamicVars");
    private static readonly FieldInfo? PotionDynamicVarsField = AccessTools.Field(typeof(PotionModel), "_dynamicVars");
    private static readonly FieldInfo? PowerDynamicVarsField = AccessTools.Field(typeof(PowerModel), "_dynamicVars");

    private static bool? _lobbyOverride;
    private static bool? _runOverride;
    private static StartRunLobby? _activeLobby;
    private static RunLobby? _subscribedRunLobby;

    public static event Action? ModeChanged;

    public static bool IsUnleashed => _runOverride ?? _lobbyOverride ?? AstesiaModConfig.UnleashTrueStarrySky;

    public static T Pick<T>(T balanced, T unleashed) => IsUnleashed ? unleashed : balanced;

    public static void SetLocalToggle(bool unleashed, INetGameService? lobbyNetService = null)
    {
        bool previous = IsUnleashed;
        AstesiaModConfig.UnleashTrueStarrySky = unleashed;
        ModConfig.SaveDebounced<AstesiaModConfig>(200);

        INetGameService? net = lobbyNetService ?? _activeLobby?.NetService;
        if (net != null && net.IsConnected && net.Type.IsMultiplayer())
        {
            _lobbyOverride = unleashed;
            TrySendSyncMessage(net, unleashed, isRunLock: false, requestReplies: false);
        }
        else if (!RunManager.Instance.IsInProgress)
        {
            _lobbyOverride = null;
        }

        if (previous != IsUnleashed)
        {
            InvalidateAllModelCaches();
        }
        ModeChanged?.Invoke();
    }

    public static void OnConfigChanged()
    {
        if (RunManager.Instance.IsInProgress)
        {
            return;
        }

        InvalidateAllModelCaches();
        ModeChanged?.Invoke();
    }

    public static void BindStartRunLobby(StartRunLobby? lobby)
    {
        if (ReferenceEquals(_activeLobby, lobby))
        {
            return;
        }

        if (_activeLobby != null)
        {
            _activeLobby.PlayerConnected -= OnLobbyPlayerConnected;
            _activeLobby = null;
        }

        _lobbyOverride = null;
        _activeLobby = lobby;
        if (lobby == null)
        {
            InvalidateAllModelCaches();
            ModeChanged?.Invoke();
            return;
        }

        INetGameService? net = lobby.NetService;
        if (net != null && net.IsConnected && net.Type.IsMultiplayer())
        {
            lobby.PlayerConnected += OnLobbyPlayerConnected;
            if (net.Type == NetGameType.Host)
            {
                bool hostMode = AstesiaModConfig.UnleashTrueStarrySky;
                _lobbyOverride = hostMode;
                TrySendSyncMessage(net, hostMode, isRunLock: false, requestReplies: false);
            }
            else
            {
                TrySendSyncMessage(net, AstesiaModConfig.UnleashTrueStarrySky, isRunLock: false, requestReplies: true);
            }
        }
    }

    public static void OnRunInitializeShared()
    {
        _runOverride = _lobbyOverride ?? AstesiaModConfig.UnleashTrueStarrySky;
        InvalidateAllModelCaches();
    }

    public static void OnRunLaunched(RunState? runState)
    {
        if (_subscribedRunLobby != null)
        {
            _subscribedRunLobby.PlayerRejoined -= OnRunPeerRejoined;
            _subscribedRunLobby = null;
        }

        if (_runOverride == null)
        {
            _runOverride = _lobbyOverride ?? AstesiaModConfig.UnleashTrueStarrySky;
            InvalidateAllModelCaches();
        }

        RunLobby? lobby = RunManager.Instance.RunLobby;
        if (lobby != null)
        {
            lobby.PlayerRejoined += OnRunPeerRejoined;
            _subscribedRunLobby = lobby;
        }

        INetGameService? net = RunManager.Instance.NetService;
        if (net != null && net.IsConnected && net.Type.IsMultiplayer())
        {
            if (net.Type == NetGameType.Host)
            {
                TrySendSyncMessage(net, IsUnleashed, isRunLock: true, requestReplies: false);
            }
            else
            {
                TrySendSyncMessage(net, IsUnleashed, isRunLock: true, requestReplies: true);
            }
        }
    }

    public static void OnRunCleanUp()
    {
        if (_subscribedRunLobby != null)
        {
            _subscribedRunLobby.PlayerRejoined -= OnRunPeerRejoined;
            _subscribedRunLobby = null;
        }

        if (_activeLobby != null)
        {
            _activeLobby.PlayerConnected -= OnLobbyPlayerConnected;
            _activeLobby = null;
        }

        bool previous = IsUnleashed;
        _runOverride = null;
        _lobbyOverride = null;
        if (previous != IsUnleashed)
        {
            InvalidateAllModelCaches();
            ModeChanged?.Invoke();
        }
    }

    internal static void OnSyncMessageReceived(ulong senderId, bool unleashed, bool isRunLock, bool requestReplies)
    {
        if (senderId == 0 || (LocalContext.NetId.HasValue && senderId == LocalContext.NetId.Value))
        {
            return;
        }

        if (!TestMode.IsOn)
        {
            Callable.From(() => ProcessSyncOnMainThread(senderId, unleashed, isRunLock, requestReplies)).CallDeferred();
        }
    }

    private static void ProcessSyncOnMainThread(ulong senderId, bool unleashed, bool isRunLock, bool requestReplies)
    {
        if (requestReplies)
        {
            INetGameService? replyNet = isRunLock ? RunManager.Instance.NetService : _activeLobby?.NetService;
            if (replyNet != null && replyNet.IsConnected && replyNet.Type == NetGameType.Host)
            {
                TrySendSyncMessage(replyNet, IsUnleashed, isRunLock, requestReplies: false, targetPeerId: senderId);
            }
            return;
        }

        bool previous = IsUnleashed;
        if (isRunLock)
        {
            _runOverride = unleashed;
        }
        else
        {
            _lobbyOverride = unleashed;
        }

        if (previous != IsUnleashed)
        {
            InvalidateAllModelCaches();
        }
        ModeChanged?.Invoke();
    }

    private static void OnLobbyPlayerConnected(StartRunLobbyPlayer player)
    {
        INetGameService? net = _activeLobby?.NetService;
        if (net != null && net.IsConnected && net.Type == NetGameType.Host)
        {
            TrySendSyncMessage(net, IsUnleashed, isRunLock: false, requestReplies: false, targetPeerId: player.id);
        }
    }

    private static void OnRunPeerRejoined(RunLobbyPlayer player)
    {
        INetGameService? net = RunManager.Instance.NetService;
        if (net != null && net.IsConnected && net.Type == NetGameType.Host)
        {
            TrySendSyncMessage(net, IsUnleashed, isRunLock: true, requestReplies: false, targetPeerId: player.id);
        }
    }

    private static void TrySendSyncMessage(
        INetGameService netService,
        bool unleashed,
        bool isRunLock,
        bool requestReplies,
        ulong? targetPeerId = null)
    {
        if (TestMode.IsOn || !netService.IsConnected || !netService.Type.IsMultiplayer())
        {
            return;
        }

        try
        {
            AstesiaBalanceSyncMessage msg = new(unleashed, isRunLock, requestReplies);
            if (targetPeerId.HasValue && netService.Type == NetGameType.Host)
            {
                netService.SendMessage(new CustomMessageWrapper { Message = msg }, targetPeerId.Value);
            }
            else
            {
                CustomMessageWrapper.Send(msg, netService);
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Failed to send Astesia balance mode sync message: {ex.Message}");
        }
    }

    public static void InvalidateAllModelCaches()
    {
        try
        {
            foreach (CardModel card in ModelDb.CardPool<AstesiaModCardPool>().AllCards)
            {
                ResetCardCache(card);
            }

            ResetCardCache(ModelDb.Card<StarShardSlash>());
            ResetCardCache(ModelDb.Card<StarCurtain>());
            ResetCardCache(ModelDb.Card<GlimmerRevelation>());
            ResetCardCache(ModelDb.Card<SignFragment>());
            ResetCardCache(ModelDb.Card<MeteorAfterglow>());
            ResetCardCache(ModelDb.Card<ChooseTaurusOption>());
            ResetCardCache(ModelDb.Card<ChooseCygnusOption>());
            ResetCardCache(ModelDb.Card<ChooseDracoOption>());

            foreach (RelicModel relic in ModelDb.RelicPool<AstesiaModRelicPool>().AllRelics)
            {
                RelicDynamicVarsField?.SetValue(relic, null);
            }
            RelicDynamicVarsField?.SetValue(ModelDb.Relic<UbicaAstrolabeRelic>(), null);
            RelicDynamicVarsField?.SetValue(ModelDb.Relic<TruthAstrolabeRelic>(), null);

            foreach (PotionModel potion in ModelDb.PotionPool<AstesiaModPotionPool>().AllPotions)
            {
                PotionDynamicVarsField?.SetValue(potion, null);
            }
        }
        catch
        {
            // ModelDb may not be fully initialized yet during early startup; safe to ignore.
        }
    }

    private static void ResetCardCache(CardModel? card)
    {
        if (card == null)
        {
            return;
        }

        CardDynamicVarsField?.SetValue(card, null);
        CardEnergyCostField?.SetValue(card, null);
        CardKeywordsField?.SetValue(card, null);
    }

    public static void ResetPowerCache(PowerModel? power)
    {
        if (power != null)
        {
            PowerDynamicVarsField?.SetValue(power, null);
        }
    }
}
