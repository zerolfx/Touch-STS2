using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace TouchSts2;

[ModInitializer(nameof(Init))]
public static class ModEntry
{
    private static bool _initialized;
    public static void Init()
    {
        if (_initialized) return;
        _initialized = true;
        try
        {
            TouchSettings.Load();
            GameAdapter.Install();
            GD.Print($"[TouchSts2] {typeof(ModEntry).Assembly.GetName().Version} initialized; API baselines: {GameCompatibility.SupportedBaselines}. Enable Touchscreen Mode in Input Settings.");
        }
        catch (Exception error)
        {
            GameAdapter.Uninstall();
            GD.PushError($"[TouchSts2] DISABLED: incompatible game API or patch failure. {error}");
        }
    }
}
