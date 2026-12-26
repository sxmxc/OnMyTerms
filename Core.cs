using MelonLoader;
using S1API.Lifecycle;
using OnMyTerms.Utils;

[assembly: MelonInfo(typeof(OnMyTerms.Core), Constants.ModName, Constants.ModVersion, Constants.ModAuthor)]
[assembly: MelonGame(Constants.Game.Studio, Constants.Game.Name)]

namespace OnMyTerms;

public sealed class Core : MelonMod
{
    private static MelonPreferences_Entry<bool>? debug;
    private static readonly HashSet<string> warnings = new();

    public override void OnInitializeMelon()
    {
        debug = MelonPreferences.CreateCategory(Constants.PreferencesCategory)
            .CreateEntry("DebugLogs", Constants.Defaults.DebugLogsEnabled, "Enable Debug Logs");
        GameLifecycle.OnPreLoad += Reset;
        GameLifecycle.OnPreSceneChange += Reset;
        try
        {
            Patches.Install(HarmonyInstance);
            LoggerInstance.Msg("Meeting location selector initialized.");
        }
        catch (Exception error)
        {
            Warn("Selector unavailable", error);
        }
    }

    public override void OnDeinitializeMelon()
    {
        GameLifecycle.OnPreLoad -= Reset;
        GameLifecycle.OnPreSceneChange -= Reset;
        Reset();
    }

    private static void Reset()
    {
        Deals.Reset();
        warnings.Clear();
    }

    internal static void Trace(string message)
    {
        if (debug?.Value == true) MelonLogger.Msg(message);
    }

    internal static void Warn(string message, Exception? error = null)
    {
        if (warnings.Add(message)) MelonLogger.Warning(error == null ? message : $"{message}: {error}");
    }
}
