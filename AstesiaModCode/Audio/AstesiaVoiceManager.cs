using AstesiaMod.AstesiaModCode.Character;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Helpers;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;

namespace AstesiaMod.AstesiaModCode.Audio;

/// <summary>
/// Single-channel, throttled client-side voice player for Astesia.
/// Strictly presentation-only: uses a local visual-only hash/counter and never mutates gameplay state or RNG.
/// </summary>
public static class AstesiaVoiceManager
{
    private const ulong PolarisChancePercentThreshold = 999;

    private static readonly Dictionary<string, AudioStream> StreamCache = new();
    private static AudioStreamPlayer? _voicePlayer;

    private static ulong _lastVoiceEndMsec;
    private static ulong _lastBattleCryEndMsec;
    private static ulong _lastConstellationEndMsec;
    private static uint _roundRobinCounter;
    private static ulong _presentationHashState = 0x517CC1B727220A95UL;

    public static void PlaySelectVoice()
    {
        uint pick = _roundRobinCounter++;
        string clip = (pick % 2 == 0) ? "select_1.mp3" : "select_2.mp3";
        PlayVoiceClip(clip, interrupt: true);
    }

    public static void PlayCombatStartVoice(CombatState combatState)
    {
        Player? localPlayer = LocalContext.GetMe(combatState);
        if (localPlayer?.Character is not Astesia)
        {
            return;
        }

        uint pick = _roundRobinCounter++;
        string clip = (pick % 2 == 0) ? "combat_start_1.mp3" : "combat_start_2.mp3";
        PlayVoiceClip(clip, interrupt: true);
    }

    public static void PlayConstellationVoice(Player player, ConstellationSign sign)
    {
        if (!AstesiaModConfig.EnableConstellationVoices || !LocalContext.IsMe(player) || IsVoicePlaying())
        {
            return;
        }

        double freq = Math.Clamp(AstesiaModConfig.CombatVoiceFrequency, 0.0, 100.0) / 100.0;
        if (freq <= 0.001)
        {
            return;
        }

        ulong silenceGapMs = (ulong)Math.Round(12000.0 - 9500.0 * freq);
        ulong signCooldownMs = (ulong)Math.Round(20000.0 - 15000.0 * freq);
        bool isPolaris = sign == ConstellationSign.Polaris;
        ulong requiredSilenceMs = isPolaris ? silenceGapMs / 2 : silenceGapMs;
        ulong requiredSignCdMs = isPolaris ? signCooldownMs / 2 : signCooldownMs;
        double signChance = isPolaris ? Math.Min(1.0, freq * 2.0) : freq;

        ulong now = Time.GetTicksMsec();
        if (!HasElapsedSince(now, _lastVoiceEndMsec, requiredSilenceMs)
            || !HasElapsedSince(now, _lastConstellationEndMsec, requiredSignCdMs))
        {
            return;
        }

        if (signChance * 1000.0 < PolarisChancePercentThreshold && NextClientUnitDouble(now) >= signChance)
        {
            return;
        }

        string clip = sign switch
        {
            ConstellationSign.Taurus => "taurus.mp3",
            ConstellationSign.Cygnus => "cygnus.mp3",
            ConstellationSign.Draco => "draco.mp3",
            ConstellationSign.Polaris => "polaris.mp3",
            _ => "polaris.mp3"
        };

        if (PlayVoiceClip(clip, interrupt: false, out ulong estimatedEndMsec))
        {
            _lastConstellationEndMsec = estimatedEndMsec;
        }
    }

    public static void PlayBattleCry(Creature creature)
    {
        if (!AstesiaModConfig.EnableCombatCallouts || !LocalContext.IsMe(creature) || IsVoicePlaying())
        {
            return;
        }

        double freq = Math.Clamp(AstesiaModConfig.CombatVoiceFrequency, 0.0, 100.0) / 100.0;
        if (freq <= 0.001)
        {
            return;
        }

        ulong silenceGapMs = (ulong)Math.Round(12000.0 - 9500.0 * freq);
        ulong battleCryCdMs = (ulong)Math.Round(28000.0 - 20000.0 * freq);
        double calloutChance = Math.Clamp(freq * 0.60, 0.0, 0.60);

        ulong now = Time.GetTicksMsec();
        if (!HasElapsedSince(now, _lastVoiceEndMsec, silenceGapMs)
            || !HasElapsedSince(now, _lastBattleCryEndMsec, battleCryCdMs))
        {
            return;
        }

        if (NextClientUnitDouble(now) >= calloutChance)
        {
            return;
        }

        if (PlayVoiceClip("battle_cry.mp3", interrupt: false, out ulong estimatedEndMsec))
        {
            _lastBattleCryEndMsec = estimatedEndMsec;
        }
    }

    public static void PlayVictoryVoice(CombatRoom room)
    {
        Player? localPlayer = LocalContext.GetMe(room.CombatState);
        if (localPlayer?.Character is not Astesia)
        {
            return;
        }

        PlayVoiceClip("victory.mp3", interrupt: true);
    }

    public static void PlayDeathVoice(Creature creature)
    {
        if (!LocalContext.IsMe(creature))
        {
            return;
        }

        PlayVoiceClip("death.mp3", interrupt: true);
    }

    private static bool IsVoicePlaying() =>
        _voicePlayer != null && GodotObject.IsInstanceValid(_voicePlayer) && _voicePlayer.Playing;

    private static bool HasElapsedSince(ulong now, ulong endMsec, ulong requiredGapMs) =>
        endMsec == 0 || (now >= endMsec && (now - endMsec) >= requiredGapMs);

    private static double NextClientUnitDouble(ulong nowMsec)
    {
        _presentationHashState += 0x9E3779B97F4A7C15UL ^ nowMsec;
        ulong z = _presentationHashState;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return (z & 0xFFFFFFUL) / (double)0x1000000UL;
    }

    private static ulong EstimateClipEndMsec(ulong now, AudioStream stream)
    {
        double sec = stream.GetLength();
        if (double.IsNaN(sec) || double.IsInfinity(sec) || sec <= 0.1 || sec > 30.0)
        {
            sec = 2.5;
        }
        return now + (ulong)Math.Round(sec * 1000.0);
    }

    private static bool PlayVoiceClip(string fileName, bool interrupt) =>
        PlayVoiceClip(fileName, interrupt, out _);

    private static bool PlayVoiceClip(string fileName, bool interrupt, out ulong estimatedEndMsec)
    {
        estimatedEndMsec = 0;
        if (TestMode.IsOn)
        {
            return false;
        }

        AstesiaVoiceLanguage lang = AstesiaModConfig.VoiceLanguage;
        if (lang == AstesiaVoiceLanguage.Off)
        {
            return false;
        }

        SettingsSave? settings = SaveManager.Instance?.SettingsSave;
        if (settings != null && (settings.VolumeMaster <= 0f || settings.VolumeSfx <= 0f))
        {
            return false;
        }

        float volLinear = (float)Math.Clamp(AstesiaModConfig.VoiceVolume / 100.0, 0.0, 1.5);
        if (volLinear <= 0.001f)
        {
            return false;
        }

        string langFolder = lang == AstesiaVoiceLanguage.Chinese ? "cn" : "jp";
        string path = $"{MainFile.ResPath}/audio/voice/{langFolder}/{fileName}";

        AudioStream? stream = LoadStream(path);
        if (stream == null)
        {
            return false;
        }

        AudioStreamPlayer? player = EnsureVoicePlayer();
        if (player == null)
        {
            return false;
        }

        if (!interrupt && player.Playing)
        {
            return false;
        }

        if (player.Playing)
        {
            player.Stop();
        }

        ulong now = Time.GetTicksMsec();
        estimatedEndMsec = EstimateClipEndMsec(now, stream);
        player.VolumeDb = Mathf.LinearToDb(volLinear);
        player.Stream = stream;
        player.Play();
        _lastVoiceEndMsec = estimatedEndMsec;
        return true;
    }

    private static AudioStream? LoadStream(string path)
    {
        if (StreamCache.TryGetValue(path, out AudioStream? cached) && GodotObject.IsInstanceValid(cached))
        {
            return cached;
        }

        if (!ResourceLoader.Exists(path))
        {
            MainFile.Logger.Warn($"Missing voice asset: {path}");
            return null;
        }

        AudioStream? loaded = ResourceLoader.Load<AudioStream>(path);
        if (loaded != null)
        {
            StreamCache[path] = loaded;
        }
        return loaded;
    }

    private static AudioStreamPlayer? EnsureVoicePlayer()
    {
        if (_voicePlayer != null && GodotObject.IsInstanceValid(_voicePlayer) && _voicePlayer.IsInsideTree())
        {
            return _voicePlayer;
        }

        SceneTree? tree = Engine.GetMainLoop() as SceneTree;
        Window? root = tree?.Root;
        if (root == null)
        {
            return null;
        }

        StringName bus = AudioServer.GetBusIndex("SFX") >= 0 ? new StringName("SFX") : new StringName("Master");
        AudioStreamPlayer player = new()
        {
            Name = "AstesiaVoicePlayer",
            Bus = bus
        };
        root.AddChild(player);
        _voicePlayer = player;
        return player;
    }
}
