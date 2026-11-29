using System.Reflection;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Visuals;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace AstesiaMod.AstesiaModCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "AstesiaMod";
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        AstesiaModConfig config = new();
        ModConfigRegistry.Register(ModId, config);
        config.ConfigChanged += (_, _) =>
        {
            AstesiaSkinVisuals.RefreshAllActiveVisuals();
            AstesiaBalanceMode.OnConfigChanged();
        };
        config.OnConfigReloaded += () =>
        {
            AstesiaSkinVisuals.RefreshAllActiveVisuals();
            AstesiaBalanceMode.OnConfigChanged();
        };

        Assembly assembly = Assembly.GetExecutingAssembly();
        Harmony harmony = new(ModId);

        int ok = 0;
        int failed = 0;
        foreach (Type type in assembly.GetTypes())
        {
            if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0)
            {
                continue;
            }

            try
            {
                harmony.CreateClassProcessor(type).Patch();
                ok++;
            }
            catch (Exception ex)
            {
                failed++;
                Logger.Error($"Harmony patch class '{type.FullName}' failed: {ex}");
            }
        }

        Logger.Info($"AstesiaMod initialized. Harmony patches: {ok} applied, {failed} failed.");
    }
}
