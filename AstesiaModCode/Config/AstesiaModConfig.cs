using BaseLib.Config;

namespace AstesiaMod.AstesiaModCode.Config;

public enum AstesiaSkin
{
    Default,
    XunYao,
    DianTang,
    QiGong
}

public enum AstesiaVoiceLanguage
{
    Japanese,
    Chinese,
    Off
}

/// <summary>
/// Client-side cosmetic, voice, and balance-mode preferences for AstesiaMod.
/// UnleashTrueStarrySky is synchronized across co-op peers before run start to preserve strict determinism.
/// </summary>
[ConfigHoverTipsByDefault]
public sealed class AstesiaModConfig : SimpleModConfig
{
    [ConfigSection("Gameplay")]
    public static bool UnleashTrueStarrySky { get; set; } = false;

    [ConfigSection("Appearance")]
    public static AstesiaSkin SelectedSkin { get; set; } = AstesiaSkin.Default;

    [ConfigSection("Audio")]
    public static AstesiaVoiceLanguage VoiceLanguage { get; set; } = AstesiaVoiceLanguage.Japanese;

    [ConfigSlider(0, 100, 5, Format = "{0:0}%")]
    public static double VoiceVolume { get; set; } = 85;

    [ConfigSlider(0, 100, 5, Format = "{0:0}%")]
    public static double CombatVoiceFrequency { get; set; } = 25;

    public static bool EnableConstellationVoices { get; set; } = true;

    public static bool EnableCombatCallouts { get; set; } = true;
}
