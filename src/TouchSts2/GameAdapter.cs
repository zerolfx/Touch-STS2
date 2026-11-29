using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Events.Custom.CrystalSphere;
using MegaCrit.Sts2.Core.Events.Custom.CrystalSphereEvent;

namespace TouchSts2;

/// <summary>Version-sensitive patch points and private-member access for touch overrides.</summary>
internal static class GameAdapter
{
    private static readonly Harmony Patches = new("touchsts2.input");
    private static NHandCardHolder? _startingHolder;
    private static Task _crystalOperation = Task.CompletedTask;
    public static bool Healthy { get; private set; }

    private static (MethodInfo Method, string? Prefix, string? Postfix)[] ResolvePatches()
    {
        // Resolve the entire manifest before changing any game method.
        var specs = new (Type Type, string Method, Type[] Args, string? Prefix, string? Postfix)[]
        {
            (typeof(NControllerManager), "_Input", [typeof(InputEvent)], nameof(ObserveInput), null),
            (typeof(NGame), "_Input", [typeof(InputEvent)], nameof(ObserveInput), null),
            (typeof(NControllerManager), "_Process", [typeof(double)], null, nameof(Process)),
            (typeof(NPlayerHand), "StartCardPlay", [typeof(NHandCardHolder), typeof(bool)], nameof(StartCard), nameof(EndStartCard)),
            (typeof(NMouseCardPlay), "Create", [typeof(NHandCardHolder), typeof(StringName), typeof(bool)], null, nameof(CardCreated)),
            (typeof(NMouseCardPlay), "_Input", [typeof(InputEvent)], nameof(CardInput), null),
            (typeof(NTargetManager), "_Input", [typeof(InputEvent)], nameof(TargetInput), null),
            (typeof(NMouseCardPlay), "IsCardInPlayZone", [], nameof(PlayZone), null),
            (typeof(NMouseCardPlay), "IsCardInCancelZone", [], nameof(CancelZone), null),
            (typeof(NHandCardHolder), "SetTargetPosition", [typeof(Vector2)], nameof(CardPosition), null),
            (typeof(NInputSettingsPanel), "_Ready", [], null, nameof(SettingsReady)),
            (typeof(NCardRewardSelectionScreen), "SelectCard", [typeof(NCardHolder)], nameof(RewardSelected), null),
            (typeof(NChooseACardSelectionScreen), "SelectHolder", [typeof(NCardHolder)], nameof(ChoiceCardSelected), null),
            (typeof(NChooseARelicSelection), "SelectHolder", [typeof(NRelicBasicHolder)], nameof(ChoiceRelicSelected), null),
            (typeof(NTreasureRoomRelicCollection), "PickRelic", [typeof(NTreasureRoomRelicHolder)], nameof(TreasureRelicSelected), null),
            (typeof(NSimpleCardSelectScreen), "CheckIfSelectionComplete", [], nameof(GridAutoSubmit), null),
            (typeof(NSimpleCardSelectScreen), "OnCardClicked", [typeof(CardModel)], null, nameof(GridCardSelected)),
            (typeof(NEventOptionButton), "OnRelease", [], nameof(EventSelected), null),
            (typeof(NCrystalSphereScreen), "OnCellClicked", [typeof(NCrystalSphereCell)], nameof(CrystalCellSelected), null),
            (typeof(NCrystalSphereScreen), "OnHoverCell", [typeof(NCrystalSphereCell)], nameof(CrystalHover), null),
            (typeof(NCrystalSphereScreen), "OnUnhoverCell", [typeof(NCrystalSphereCell)], nameof(CrystalHover), null),
            (typeof(NMerchantSlot), "OnSelected", [], nameof(ShopSelected), null),
            (typeof(NMerchantSlot), "ClearHoverTip", [], nameof(KeepShopTip), null),
            (typeof(NRestSiteButton), "SelectOption", [typeof(RestSiteOption)], nameof(RestSelected), null),
            (typeof(NCardHolder), "ClearHoverTips", [], nameof(ClearCardTips), null),
            (typeof(NMainMenuTextButton), "ConnectSignals", [], null, nameof(MenuReady))
        };
        var resolved = specs.Select(s => (s.Prefix, s.Postfix, Method: AccessTools.DeclaredMethod(s.Type, s.Method, s.Args)
            ?? throw new MissingMethodException(s.Type.FullName, s.Method))).ToArray();
        if (AccessTools.Field(typeof(NMouseCardPlay), "_isLeftMouseDown")?.FieldType != typeof(bool))
            throw new MissingFieldException(typeof(NMouseCardPlay).FullName, "_isLeftMouseDown");
        foreach (var (name, type) in new[] { ("_targetPosition", typeof(Vector2)), ("_positionCancelToken", typeof(CancellationTokenSource)) })
            if (AccessTools.Field(typeof(NHandCardHolder), name)?.FieldType != type)
                throw new MissingFieldException(typeof(NHandCardHolder).FullName, name);
        foreach (var type in new[] { typeof(NChooseACardSelectionScreen), typeof(NChooseARelicSelection) })
            if (AccessTools.Field(type, "_screenComplete")?.FieldType != typeof(bool))
                throw new MissingFieldException(type.FullName, "_screenComplete");
        foreach (var type in new[] { typeof(NChooseACardSelectionScreen), typeof(NTreasureRoomRelicCollection) })
            if (AccessTools.Field(type, "_openedTicks")?.FieldType != typeof(ulong))
                throw new MissingFieldException(type.FullName, "_openedTicks");
        if (AccessTools.Field(typeof(NTreasureRoomRelicCollection), "_runState")?.FieldType != typeof(IRunState))
            throw new MissingFieldException(typeof(NTreasureRoomRelicCollection).FullName, "_runState");
        foreach (var (type, name, fieldType) in new[]
        {
            (typeof(NSimpleCardSelectScreen), "_prefs", typeof(CardSelectorPrefs)),
            (typeof(NSimpleCardSelectScreen), "_selectedCards", typeof(HashSet<CardModel>)),
            (typeof(NSimpleCardSelectScreen), "_confirmButton", typeof(NConfirmButton)),
            (typeof(NCrystalSphereScreen), "_entity", typeof(CrystalSphereMinigame))
        })
            if (AccessTools.Field(type, name)?.FieldType != fieldType)
                throw new MissingFieldException(type.FullName, name);
        if (AccessTools.DeclaredMethod(typeof(NEventOptionButton), "OnFocus", []) == null)
            throw new MissingMethodException("NEventOptionButton.OnFocus");
        if (AccessTools.Property(typeof(NTargetManager), "HoveredNode")?.PropertyType != typeof(Node))
            throw new MissingMemberException("NTargetManager.HoveredNode");
        if (AccessTools.DeclaredMethod(typeof(NRewardButton), "OnFocus", []) == null)
            throw new MissingMethodException("NRewardButton.OnFocus");
        // A held shop card or relic opens the slot's native inspector.
        if (AccessTools.DeclaredMethod(typeof(NMerchantSlot), "OnPreview", []) == null)
            throw new MissingMethodException("NMerchantSlot.OnPreview");
        foreach (var item in resolved)
        {
            if (item.Method.Name is "IsCardInPlayZone" or "IsCardInCancelZone" && item.Method.ReturnType != typeof(bool))
                throw new InvalidOperationException($"Unexpected return type: {item.Method}");
            if (item.Prefix is nameof(ShopSelected) or nameof(RestSelected) or nameof(CrystalCellSelected) && item.Method.ReturnType != typeof(Task))
                throw new InvalidOperationException($"Unexpected return type: {item.Method}");
        }
        GameCompatibility.ValidateContract();
        TouchUi.ValidateContract();
        return resolved.Select(s => (s.Method, s.Prefix, s.Postfix)).ToArray();
    }

    // Can be run without a Godot engine: verifies the very same private/public seam manifest.
    internal static string[] ValidateContract() => ResolvePatches().Select(p => $"{p.Method.DeclaringType!.Name}.{p.Method.Name}").ToArray();

    public static void Install()
    {
        foreach (var item in ResolvePatches())
        {
            Patches.Patch(item.Method, Hook(item.Prefix), Hook(item.Postfix));
            GD.Print($"[TouchSts2] patch OK: {item.Method.DeclaringType!.Name}.{item.Method.Name}");
        }
        Healthy = true;
    }

    private static HarmonyMethod? Hook(string? name) => name == null ? null :
        new HarmonyMethod(typeof(GameAdapter).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!);

    public static void Uninstall()
    {
        Healthy = false;
        Patches.UnpatchAll(Patches.Id);
    }

    private static bool ObserveInput(InputEvent inputEvent)
    {
        bool consumed = TouchRuntime.Observe(inputEvent);
        if (consumed) NGame.Instance?.GetViewport().SetInputAsHandled();
        return !consumed;
    }

    private static void Process(double __0) => TouchRuntime.Tick(__0);

    private static bool RewardSelected(NCardRewardSelectionScreen __instance, NCardHolder cardHolder)
    {
        var card = cardHolder.CardModel;
        return !TouchConfirmation.Stage(cardHolder,
            () => __instance.Call("SelectCard", cardHolder),
            () => TouchConfirmation.Usable(__instance) && TouchConfirmation.Usable(cardHolder) && ReferenceEquals(card, cardHolder.CardModel));
    }

    private static bool ShopSelected(NMerchantSlot __instance, ref Task __result, MethodBase __originalMethod)
    {
        var entry = __instance.Entry;
        if (!TouchRuntime.Active || TouchConfirmation.Submitting || entry == null || !entry.IsStocked) return true;
        if (!entry.EnoughGold)
        {
            // STS1 reports insufficient gold on the first tap. Let the native
            // purchase validation produce its usual feedback without a confirm UI.
            TouchConfirmation.Clear();
            return true;
        }
        int cost = entry.Cost;
        TouchConfirmation.Stage(__instance,
            () => ObserveTask((Task)__originalMethod.Invoke(__instance, null)!),
            () => TouchConfirmation.Usable(__instance) && ReferenceEquals(entry, __instance.Entry) && entry.IsStocked && entry.EnoughGold && entry.Cost == cost,
            () => ReleaseShopTip(__instance));
        __result = Task.CompletedTask;
        return false;
    }

    private static bool ChoiceCardSelected(NChooseACardSelectionScreen __instance, NCardHolder cardHolder,
        bool ____screenComplete, ulong ____openedTicks)
    {
        if (!TouchRuntime.Active || TouchConfirmation.Submitting) return true;
        // Preserve the native opening guard: the release that opened the screen
        // cannot select its first card. Discovery choices use STS1's reward flow.
        if (____screenComplete || Time.GetTicksMsec() - ____openedTicks <= 350) return false;
        var card = cardHolder.CardModel;
        return !TouchConfirmation.Stage(cardHolder,
            () => __instance.Call("SelectHolder", cardHolder),
            () => ChoiceAvailable(__instance) && TouchConfirmation.Usable(cardHolder) && ReferenceEquals(card, cardHolder.CardModel));
    }

    private static bool ChoiceRelicSelected(NChooseARelicSelection __instance, NRelicBasicHolder relicHolder,
        bool ____screenComplete)
    {
        if (!TouchRuntime.Active || TouchConfirmation.Submitting) return true;
        if (____screenComplete) return false;
        var relic = relicHolder.Relic.Model;
        return !TouchConfirmation.Stage(relicHolder,
            () => __instance.Call("SelectHolder", relicHolder),
            () => ChoiceAvailable(__instance) && TouchConfirmation.Usable(relicHolder) && ReferenceEquals(relic, relicHolder.Relic.Model));
    }

    private static bool ChoiceAvailable(Control screen) => TouchConfirmation.Usable(screen) &&
        !screen.Get("_screenComplete").AsBool();

    private static bool TreasureRelicSelected(NTreasureRoomRelicCollection __instance,
        NTreasureRoomRelicHolder holder, IRunState ____runState, ulong ____openedTicks)
    {
        if (!TouchRuntime.Active || TouchConfirmation.Submitting || ____runState.Players.Count <= 1) return true;
        if (Time.GetTicksMsec() - ____openedTicks <= 200) return false;
        var synchronizer = RunManager.Instance.TreasureRoomRelicSynchronizer;
        var relics = synchronizer.CurrentRelics;
        var relic = holder.Relic.Model;
        int index = holder.Index;
        // Preview locally: PickRelic sends a vote and may immediately finish allocation.
        return !TouchConfirmation.Stage(holder,
            () => __instance.Call("PickRelic", holder),
            () => TouchConfirmation.Usable(__instance) && TouchConfirmation.Usable(holder) && holder.IsEnabled &&
                holder.Index == index && ReferenceEquals(relic, holder.Relic.Model) &&
                ReferenceEquals(synchronizer, RunManager.Instance.TreasureRoomRelicSynchronizer) &&
                relics != null && ReferenceEquals(relics, synchronizer.CurrentRelics) &&
                index >= 0 && index < relics.Count && ReferenceEquals(relic, relics[index]));
    }

    private static bool RestSelected(NRestSiteButton __instance, RestSiteOption option, ref Task __result, MethodBase __originalMethod)
    {
        if (!TouchConfirmation.Stage(__instance,
            () => ObserveTask((Task)__originalMethod.Invoke(__instance, [option])!),
            () => TouchConfirmation.Usable(__instance) && __instance.IsEnabled && option.IsEnabled && ReferenceEquals(__instance.Option, option))) return true;
        __result = Task.CompletedTask;
        return false;
    }

    // Use the grid's native selection/highlights/button without changing its saved preferences.
    private static bool GridAutoSubmit() => !TouchRuntime.Active;

    private static void GridCardSelected(CardSelectorPrefs ____prefs, HashSet<CardModel> ____selectedCards,
        NConfirmButton ____confirmButton)
    {
        if (TouchRuntime.Active && ____selectedCards.Count >= ____prefs.MinSelect && ____selectedCards.Count <= ____prefs.MaxSelect)
            ____confirmButton.Enable();
    }

    private static bool EventSelected(NEventOptionButton __instance)
    {
        var option = __instance.Option;
        var eventModel = __instance.Event;
        if (!TouchRuntime.Active || TouchConfirmation.Submitting || eventModel is not AncientEventModel ||
            eventModel.IsShared || option.IsProceed || option.IsLocked) return true;
        return !TouchConfirmation.Stage(__instance, () => __instance.Call("OnRelease"),
            () => TouchConfirmation.Usable(__instance) && __instance.IsEnabled && !option.IsLocked &&
                ReferenceEquals(option, __instance.Option) && ReferenceEquals(eventModel, __instance.Event));
    }

    private static bool CrystalCellSelected(NCrystalSphereScreen __instance, NCrystalSphereCell cell,
        CrystalSphereMinigame ____entity, ref Task __result, MethodBase __originalMethod)
    {
        if (!TouchRuntime.Active || TouchConfirmation.Submitting) return true;
        var entity = ____entity;
        var target = cell.Entity;
        var tool = entity.CrystalSphereTool;
        int remaining = entity.DivinationCount;
        __result = Task.CompletedTask;
        if (!_crystalOperation.IsCompleted) return false;
        if (TouchConfirmation.Stage(cell,
            () => ObserveTask(_crystalOperation = (Task)__originalMethod.Invoke(__instance, [cell])!),
            () => TouchConfirmation.Usable(__instance) && TouchConfirmation.Usable(cell) &&
                _crystalOperation.IsCompleted && target.IsHidden && ReferenceEquals(target, cell.Entity) &&
                entity.DivinationCount == remaining && remaining > 0 && entity.CrystalSphereTool == tool,
            entity.UnsetHoveredCell))
        {
            if (TouchConfirmation.IsWithin(__instance)) entity.SetHoveredCell(target);
            return false;
        }
        return true;
    }

    // Keep the staged area visible while the pointer moves to the confirmation button.
    private static bool CrystalHover(NCrystalSphereScreen __instance) => !TouchConfirmation.IsWithin(__instance);

    // Same reason for a staged purchase: the item's own description is the only
    // statement of what is being bought, and unfocusing the slot would drop it.
    private static bool KeepShopTip(NMerchantSlot __instance) => !TouchConfirmation.IsSelection(__instance);

    // A pinned description outlives native hover, so release it with the confirmation.
    // A pointer still on the hitbox is the exception: native hover owns the tip again there,
    // and nothing would recreate it for a finger that never left. The test is the hitbox and
    // not the slot's own rect, because only a hitbox exit reaches OnUnfocus and clears the tip;
    // the rest of the slot, its price row included, can be hovered without that ever happening.
    private static void ReleaseShopTip(NMerchantSlot slot)
    {
        if (!GodotObject.IsInstanceValid(slot) || slot.IsQueuedForDeletion()) return;
        var hitbox = slot.Hitbox;
        var hovered = slot.IsInsideTree() ? slot.GetViewport()?.GuiGetHoveredControl() : null;
        if (hovered != null && GodotObject.IsInstanceValid(hitbox) &&
            (ReferenceEquals(hovered, hitbox) || hitbox.IsAncestorOf(hovered))) return;
        NHoverTipSet.Remove(slot);
    }

    private static async void ObserveTask(Task task)
    {
        try { await task; }
        catch (Exception error) { GD.PushError($"[TouchSts2] Native confirmed operation failed: {error}"); }
    }

    private static bool ClearCardTips(NCardHolder __instance) => !TouchRuntime.KeepCardTips(__instance);
    private static void MenuReady(NMainMenuTextButton __instance) => TouchUi.RegisterMenuButton(__instance);

    private static bool StartCard(NHandCardHolder holder, ref bool startedViaShortcut)
    {
        if (!TouchRuntime.Active || startedViaShortcut && !TouchRuntime.SwitchingCard) return true;
        if (!TouchRuntime.CanGrab(holder)) return false;
        // The native shortcut route is only a transport: our gesture policy supports both
        // drag/release and tap/tap. It avoids native auto-play on the initial touch.
        startedViaShortcut = true;
        _startingHolder = holder;
        return true;
    }

    private static void EndStartCard() => _startingHolder = null;

    private static void CardCreated(NHandCardHolder holder, NMouseCardPlay __result)
    {
        if (ReferenceEquals(holder, _startingHolder)) TouchRuntime.Attach(__result);
    }

    private static bool CardInput(NMouseCardPlay __instance, InputEvent inputEvent, ref bool ____isLeftMouseDown)
    {
        bool owned = TouchRuntime.Owns(__instance);
        bool consumed = TouchRuntime.Observe(inputEvent);
        if (owned)
        {
            // Keep this latched through the native async continuation. A synthetic down/up
            // in one frame would be missed by MultiCreatureTargeting's polling loop.
            ____isLeftMouseDown = TouchRuntime.CommitRequested;
            if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left }) consumed = true;
        }
        if (consumed) __instance.GetViewport().SetInputAsHandled();
        return !consumed;
    }

    private static bool TargetInput(NTargetManager __instance, InputEvent inputEvent)
    {
        if (TouchRuntime.Submitting) return true;
        bool owned = TouchRuntime.HasCard;
        bool consumed = TouchRuntime.Observe(inputEvent);
        if (owned && inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left }) consumed = true;
        if (consumed) __instance.GetViewport().SetInputAsHandled();
        return !consumed;
    }

    private static bool PlayZone(NMouseCardPlay __instance, ref bool __result)
    {
        if (!TouchRuntime.Owns(__instance)) return true;
        __result = TouchRuntime.CommitRequested || TouchRuntime.PointerInDropZone;
        return false;
    }

    private static bool CancelZone(NMouseCardPlay __instance, ref bool __result)
    {
        if (!TouchRuntime.Owns(__instance)) return true;
        // Cancellation uses the finger gesture, never the parked hardware cursor.
        __result = false;
        return false;
    }

    private static bool CardPosition(NHandCardHolder __instance, ref Vector2 ____targetPosition,
        ref CancellationTokenSource? ____positionCancelToken)
    {
        if (!TouchRuntime.Owns(__instance) || TouchRuntime.CommitRequested) return true;
        // Native SetTargetPosition eases local Position and is also called by
        // LerpToMouse. Own the position while dragging so both callers are idempotent.
        ____positionCancelToken?.Cancel();
        ____positionCancelToken = null;
        var parent = __instance.GetParent<CanvasItem>().GetGlobalTransformWithCanvas();
        ____targetPosition = parent.AffineInverse() * TouchRuntime.CardPosition;
        __instance.Position = ____targetPosition;
        if (!__instance.Hitbox.IsEnabled) __instance.Hitbox.SetEnabled(true);
        return false;
    }

    private static void SettingsReady(NInputSettingsPanel __instance)
    {
        try { SettingsUi.AddTo(__instance); }
        catch (Exception error) { GD.PushError($"[TouchSts2] Could not add input setting: {error}"); }
    }
}
