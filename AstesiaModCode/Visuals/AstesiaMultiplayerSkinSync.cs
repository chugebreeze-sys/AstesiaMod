using System.Collections.Concurrent;
using AstesiaMod.AstesiaModCode.Character;
using AstesiaMod.AstesiaModCode.Config;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace AstesiaMod.AstesiaModCode.Visuals;

/// <summary>
/// Presentation-only network message used to synchronize each player's Astesia skin choice in co-op.
/// Sent via BaseLib's CustomMessageWrapper so vanilla INetMessage type IDs are never shifted.
/// </summary>
public sealed class AstesiaSkinSyncMessage : ICustomMessage
{
    public const byte ProtocolVersion = 1;

    public byte Version = ProtocolVersion;
    public byte SkinId;
    public bool HasSkin = true;
    public bool RequestReplies;

    public AstesiaSkinSyncMessage()
    {
    }

    public AstesiaSkinSyncMessage(AstesiaSkin skin, bool hasSkin, bool requestReplies)
    {
        Version = ProtocolVersion;
        SkinId = (byte)skin;
        HasSkin = hasSkin;
        RequestReplies = requestReplies;
    }

    public bool ShouldBroadcast => true;
    public bool ShouldBuffer => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.Debug;

    public void Serialize(PacketWriter writer)
    {
        writer.WriteByte(Version);
        writer.WriteByte(SkinId);
        writer.WriteBool(HasSkin);
        writer.WriteBool(RequestReplies);
    }

    public void Deserialize(PacketReader reader)
    {
        Version = reader.ReadByte();
        SkinId = reader.ReadByte();
        HasSkin = reader.ReadBool();
        RequestReplies = reader.ReadBool();
    }

    public void HandleMessage(ulong senderId)
    {
        if (Version != ProtocolVersion)
        {
            return;
        }

        AstesiaSkin? parsedSkin = null;
        if (HasSkin && Enum.IsDefined(typeof(AstesiaSkin), (int)SkinId))
        {
            parsedSkin = (AstesiaSkin)SkinId;
        }

        AstesiaMultiplayerSkinSync.OnMessageReceived(senderId, parsedSkin, RequestReplies);
    }
}

/// <summary>
/// Tracks synced Astesia skins per remote player NetId for the active multiplayer run.
/// Purely client-side visual presentation; never touches gameplay state or RNG.
/// </summary>
public static class AstesiaMultiplayerSkinSync
{
    private static readonly ConcurrentDictionary<ulong, AstesiaSkin> SyncedRemoteSkins = new();

    private static RunLobby? _subscribedRunLobby;
    private static bool _hasLocalAstesiaInRun;
    private static bool _hasAnyAstesiaInRun;
    private static AstesiaSkin? _lastSentLocalSkin;

    public static void ResetRunState()
    {
        if (_subscribedRunLobby != null)
        {
            _subscribedRunLobby.PlayerRejoined -= OnPeerRejoined;
            _subscribedRunLobby = null;
        }

        SyncedRemoteSkins.Clear();
        _hasLocalAstesiaInRun = false;
        _hasAnyAstesiaInRun = false;
        _lastSentLocalSkin = null;
    }

    public static void OnRunLaunched(RunState? runState)
    {
        _hasAnyAstesiaInRun = runState?.Players.Any(p => p.Character is Astesia) ?? false;
        _hasLocalAstesiaInRun = LocalContext.GetMe(runState)?.Character is Astesia;

        if (_subscribedRunLobby != null)
        {
            _subscribedRunLobby.PlayerRejoined -= OnPeerRejoined;
            _subscribedRunLobby = null;
        }

        RunLobby? lobby = RunManager.Instance.RunLobby;
        if (lobby != null)
        {
            lobby.PlayerRejoined += OnPeerRejoined;
            _subscribedRunLobby = lobby;
        }

        if (_hasAnyAstesiaInRun)
        {
            TrySendSyncMessage(hasSkin: _hasLocalAstesiaInRun, requestReplies: true);
        }
    }

    public static void BroadcastLocalSkinIfChanged()
    {
        if (!RunManager.Instance.IsInProgress || !_hasLocalAstesiaInRun)
        {
            return;
        }

        AstesiaSkin current = AstesiaModConfig.SelectedSkin;
        if (_lastSentLocalSkin == current)
        {
            return;
        }

        TrySendSyncMessage(hasSkin: true, requestReplies: false);
    }

    public static bool TryGetRemoteSkin(ulong netId, out AstesiaSkin skin)
    {
        return SyncedRemoteSkins.TryGetValue(netId, out skin);
    }

    internal static void OnMessageReceived(ulong senderId, AstesiaSkin? skin, bool requestReplies)
    {
        if (senderId == 0 || (LocalContext.NetId.HasValue && senderId == LocalContext.NetId.Value))
        {
            return;
        }

        if (skin.HasValue)
        {
            SyncedRemoteSkins[senderId] = skin.Value;
        }

        if (!TestMode.IsOn)
        {
            bool updatedSkin = skin.HasValue;
            Callable.From(() => ProcessReceivedOnMainThread(senderId, updatedSkin, requestReplies)).CallDeferred();
        }
    }

    private static void ProcessReceivedOnMainThread(ulong senderId, bool updatedSkin, bool requestReplies)
    {
        if (updatedSkin)
        {
            AstesiaSkinVisuals.RefreshVisualsForPlayer(senderId);
        }

        if (requestReplies && _hasLocalAstesiaInRun && RunManager.Instance.IsInProgress)
        {
            TrySendSyncMessage(hasSkin: true, requestReplies: false, targetPeerId: senderId);
        }
    }

    private static void OnPeerRejoined(RunLobbyPlayer player)
    {
        if (_hasLocalAstesiaInRun)
        {
            TrySendSyncMessage(hasSkin: true, requestReplies: false, targetPeerId: player.id);
        }
    }

    private static void TrySendSyncMessage(bool hasSkin, bool requestReplies, ulong? targetPeerId = null)
    {
        if (TestMode.IsOn || !RunManager.Instance.IsInProgress)
        {
            return;
        }

        INetGameService? netService = RunManager.Instance.NetService;
        if (netService == null || !netService.IsConnected || !netService.Type.IsMultiplayer())
        {
            return;
        }

        try
        {
            AstesiaSkin selected = AstesiaModConfig.SelectedSkin;
            AstesiaSkinSyncMessage msg = new(selected, hasSkin, requestReplies);
            if (hasSkin)
            {
                _lastSentLocalSkin = selected;
            }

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
            MainFile.Logger.Warn($"Failed to send Astesia multiplayer skin sync message: {ex.Message}");
        }
    }
}
