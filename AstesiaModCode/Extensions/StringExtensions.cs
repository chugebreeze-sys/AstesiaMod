using Godot;

namespace AstesiaMod.AstesiaModCode.Extensions;

//Mostly utilities to get asset paths.
public static class StringExtensions
{
    private static string JoinResPath(params string[] parts) =>
        string.Join("/", parts.Select(p => p.Trim('/')));

    public static string ImagePath(this string path)
    {
        return JoinResPath(MainFile.ResPath, "images", path);
    }

    public static string CardImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "card_portraits", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find card image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "card_portraits", "card.png");
    }

    public static string BigCardImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "card_portraits", "big", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find big card image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "card_portraits", "big", "card.png");
    }

    public static string PowerImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "powers", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find power image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "powers", "power.png");
    }

    public static string BigPowerImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "powers", "big", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find big power image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "powers", "big", "power.png");
    }

    public static string RelicImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "relics", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find relic image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "relics", "relic.png");
    }

    public static string BigRelicImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "relics", "big", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find big relic image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "relics", "big", "relic.png");
    }

    public static string PotionImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "potions", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find potion image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "potions", "potion.png");
    }

    public static string PotionOutlineImagePath(this string path)
    {
        string resolved = JoinResPath(MainFile.ResPath, "images", "potions", "outline", path);
        if (ResourceLoader.Exists(resolved)) return resolved;

        MainFile.Logger.Info("Could not find potion outline image path: " + resolved);
        return JoinResPath(MainFile.ResPath, "images", "potions", "outline", "potion.png");
    }

    public static string CharacterUiPath(this string path)
    {
        return JoinResPath(MainFile.ResPath, "images", "charui", path);
    }
}