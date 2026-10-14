using System.Reflection;
using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace TouchSts2;

/// <summary>Input seams that changed between the stable and beta API baselines.</summary>
internal static class GameCompatibility
{
    internal const string SupportedBaselines = "stable v0.107.1 and beta v0.111.0";
    private const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly Lazy<InputContract> Contract = new(ResolveInputContract);

    private sealed record InputContract(Func<NControllerManager, bool> DirectionalNavigation,
        Action<NControllerManager, InputEventMouseButton> SwitchToMouse, string[] Members);

    // ReleaseInfoManager is shared by both baselines; NGame.GetGameVersion is beta-only.
    internal static string GameVersion => ReleaseInfoManager.Instance.ReleaseInfo?.Version ?? "UNKNOWN";

    // Match the complete semantic version, allowing the game's v prefix and release suffixes.
    // Substring matching would incorrectly accept versions such as 0.111.00 or 10.111.0.
    internal static bool IsSupportedVersion(string? version) => version != null && Regex.IsMatch(version.Trim(),
        @"\Av?(?:0\.107\.1|0\.111\.0)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?\z",
        RegexOptions.CultureInvariant);

    internal static bool IsUsingDirectionalNavigation(NControllerManager controller) =>
        Contract.Value.DirectionalNavigation(controller);

    internal static void SwitchToMouse(NControllerManager controller, InputEventMouseButton press)
    {
        if (IsUsingDirectionalNavigation(controller)) Contract.Value.SwitchToMouse(controller, press);
    }

    // Resolves and validates signatures only; it never calls game/Godot methods.
    internal static string[] ValidateContract() => Contract.Value.Members.ToArray();

    private static InputContract ResolveInputContract()
    {
        var type = typeof(NControllerManager);
        var directional = type.GetProperty("IsUsingDirectionalNavigation", InstanceMembers);
        if (directional != null)
        {
            var getter = BooleanGetter(directional);
            var forceMouse = VoidMethod(type, "ForceMouseMode", Type.EmptyTypes)
                .CreateDelegate<Action<NControllerManager>>();
            // The beta getter includes keyboard-only navigation as well as controllers.
            return new InputContract(getter, (controller, _) => forceMouse(controller),
                ["NControllerManager.IsUsingDirectionalNavigation", "NControllerManager.ForceMouseMode"]);
        }

        var usingController = type.GetProperty("IsUsingController", InstanceMembers)
            ?? throw new MissingMemberException(type.FullName, "IsUsingController");
        var stableGetter = BooleanGetter(usingController);
        var mouseInput = VoidMethod(type, "CheckForMouseInput", [typeof(InputEvent)])
            .CreateDelegate<Action<NControllerManager, InputEvent>>();
        // Reuse the stable game's full transition (focus, signals and controller UI).
        // Pass the actual press: no synthetic motion that could bypass warp/drift guards.
        return new InputContract(stableGetter, (controller, press) => mouseInput(controller, press),
            ["NControllerManager.IsUsingController", "NControllerManager.CheckForMouseInput"]);
    }

    private static Func<NControllerManager, bool> BooleanGetter(PropertyInfo property)
    {
        var getter = property.GetGetMethod(true);
        if (property.PropertyType != typeof(bool) || property.GetIndexParameters().Length != 0 ||
            getter == null || getter.IsStatic || getter.GetParameters().Length != 0)
            throw new InvalidOperationException($"Unexpected input property signature: {property}");
        return getter.CreateDelegate<Func<NControllerManager, bool>>();
    }

    private static MethodInfo VoidMethod(Type type, string name, Type[] arguments)
    {
        var method = type.GetMethod(name, InstanceMembers, null, arguments, null)
            ?? throw new MissingMethodException(type.FullName, name);
        if (method.ReturnType != typeof(void) || method.IsGenericMethod || method.IsStatic)
            throw new InvalidOperationException($"Unexpected input method signature: {method}");
        return method;
    }
}
