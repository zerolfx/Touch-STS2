# Touch interaction audit

Audited Touch-STS2 0.2.6 (`2bafafa`) against the locally inspected STS2 v0.111.0 source/scenes and STS1 PC touchscreen branches. This is a source review, not a live multiplayer or physical-device test. No gameplay changes were made during this audit.

The review scanned 68 event model source files, shared selection commands, custom event nodes, multiplayer voting/targeting interfaces, and the STS1 touchscreen call sites. Similar-looking screens do not necessarily share an input callback.

## Resolution in 0.2.7

Simple-grid confirmation, ancient gift confirmation, event hold inspection, and Crystal Sphere area confirmation are now implemented. Source/API and engine-free confirmation checks passed; in-game acceptance is outstanding. Shared-event short taps intentionally retain direct voting, and the reaction-wheel work is deferred. The STS1 fidelity differences below are outside this release.

The findings below describe the audited 0.2.6 behavior and explain the changes.

## Findings in 0.2.6

### Simple-grid card rewards

`EventModel.SelectCardsToAddToDeckFromGrid` calls `CardSelectCmd.FromSimpleGridForRewards`, opening `NSimpleCardSelectScreen`. This is distinct from the patched reward and choose-one screens.

`BrainLeech.ShareKnowledge` requests one card; `RoomFullOfCheese.Gorge` requests two. Their fixed-count `CardSelectorPrefs` do not require manual confirmation. `NSimpleCardSelectScreen.OnCardClicked` completes the choice when the required count is reached. Scroll protection and long-press inspection apply, but the final short tap still submits immediately.

`ChoicesParadox.AfterPlayerTurnStart` uses the simple grid for a generated combat card with the same behavior. Conversely, `SealedDeck` explicitly enables manual confirmation, and `SeaGlass` uses a variable count that enables it by default.

Suggested fix: reuse the simple grid's existing confirmation button for local touch selections. Preserve required counts, mandatory/optional rules, synchronization, and automatic choices where no screen is shown. Do not blanket-change every combat hand/pile selection.

### Ancient gifts and event inspection

Ancient gifts use `NEventOptionButton`, not `NChooseARelicSelection`. `AncientEventModel.RelicOption` supplies the gift; `NEventOptionButton.OnRelease` immediately calls `NEventRoom.OptionButtonClicked`. Generic relic confirmation does not cover it.

`NEventOptionButton.OnFocus` displays `Option.HoverTips`. Holding a finger can display those tips, but lifting it on the button still executes the option. `TouchUi` protects inspection releases for card holders and reward rows only, not event buttons.

Suggested fix: confirm ancient gift choices and provide safe inspection for event options that actually have native hover tips. Ordinary text-only events do not universally need confirmation; STS1 did not have that rule. Preserve locked/proceed options and native multiplayer death prevention.

### Shared event votes

`NEventRoom.OptionButtonClicked` forwards non-proceed choices to `EventSynchronizer.ChooseLocalOption`. Shared events immediately record/broadcast the vote. When all votes exist, the host selects and executes an outcome. `FlashConfirmation` is an animation after the decision, not a user confirmation step.

Affected shared-event paths include `DenseVegetation`, `BattlewornDummy`, `JungleMazeAdventure`, `MorphicGrove`, `PunchOff`, `WarHistorianRepy`, and `TheLanternKey`. The treasure patch only intercepts `NTreasureRoomRelicCollection.PickRelic`.

Suggested fix: stage choices locally before submitting. Validate event/page/option identity and enabled state. Test with all other players already voted, page changes, and disconnects. Preview must never send a vote.

### Crystal Sphere preview

`NCrystalSphereScreen.OnHoverCell` previews the affected area via `CrystalSphereMinigame.SetHoveredCell`. `OnCellClicked` calls `CellClicked`, immediately decrementing the remaining divination count. No existing mod handler stages this operation.

A normal touch release therefore spends a use rather than retaining the area preview. Separate preview from execution and revalidate the tool, cell, and remaining uses before confirming.

Both `MouseReleased` and `Released` are wired to the click path. A future patch must cover the shared operation and ensure one confirmation spends one use. This alone does not establish a native double-spend bug. Do not reveal hidden contents: `NCrystalSphereItem` has no native hover-tip interface to reproduce.

### Multiplayer reaction wheel

`NReactionWheel._Input` opens/closes on `react_wheel`, navigates using relative mouse motion, and warps the cursor back to its origin. The mod has no touch entry point or wheel-specific handling. A plain primary-touch stream cannot invoke that action by itself; device key mappings are an external workaround.

Suggested fix: provide a touch entry point and absolute-position selection while retaining the native wheel and synchronization. Avoid conflicts with card drags and inspection holds.

## Blitz coverage, reviewed on v0.114.0

Blitz is beta-only content added in game v0.113.0. Reviewed against the installed beta v0.114.0 assemblies and packed scenes; no gameplay session was run.

| Blitz surface | Disposition |
|---|---|
| Combat | Identical card-play chain; combat gestures apply unchanged |
| Merchant room | `NBlitzMerchantSlot` inherits `NMerchantSlot.OnSelected`, so purchase confirmation already applies. Entries cost nothing, so the insufficient-gold passthrough cannot fire, and the staged guard holds because Blitz entries are built once and never restocked |
| Merchant token button | Opens the rug reversibly; not a commit surface |
| Setup screen | Standard character-select controls; already select-then-confirm |
| Top-bar map | `NBlitzTopBarMapPoint` emits `Released` with no subscriber, so taps are inert; the strip neither scrolls nor pans, and a resting finger raises its node tip through native hover |
| Card rewards, rest sites, act-start Ancient event, Neow grid | Existing patched screens |
| Card-targeting tokens | Open `NCardGridSelectionScreen` siblings of the sealed `NSimpleCardSelectScreen`. Those screens carry native preview and confirmation, which this mod relies on rather than patches |
| Solo treasure chest | Blitz runs two picking rounds over two relics, so both are awarded and the tap order carries no loss; the solo bail-out in `TreasureRelicSelected` stays correct |
| Unspent tokens on proceed | Forfeited without a mod confirmation, as in a paid shop. The native red token and proceed state signal it, and skip/proceed controls remain deliberately native |

Shop descriptions now have a hold-to-inspect path through `NMerchantSlot`: a held card or relic opens the native inspector screen, resolved per concrete type so no Blitz type is named. A Blitz token has no such screen and its whole description is already on screen under a resting finger, so it keeps native tap handling rather than a hold that would only swallow the tap. Top-bar map node tips need no mod path, because `NBlitzTopBarMapPoint` is an ordinary `NClickableControl` whose hover builds the tip and whose tap does nothing, so a resting finger already raises it. The description also stays pinned once a purchase is staged, including a Blitz token's, so the trip to the confirmation button no longer clears it; that is a `ClearHoverTip` prefix in the shape of the existing Crystal Sphere hover pin, released from the confirmation's own cleanup. Two deliberate differences from that precedent are recorded in the [architecture](ARCHITECTURE.md): the pin suppresses only tip removal, so crossing another slot with a pointer still creates that slot's own tip beside the pinned one, and the staged slot still plays its shrink-back animation, because the pinned tip stays welded to the slot and the merchant hand keeps pointing at it.

## Dread coverage, reviewed on v0.114.0

Dread (恐惧) is beta-only content: a run forced to ascension 10 where each act's boss imposes a dominion. Reviewed against the installed beta v0.114.0 assemblies and packed scenes; no gameplay session was run.

| Dread surface | Disposition |
|---|---|
| Setup and co-op lobby | A copy of character select: `NCharacterSelectButton` selection is reversible and the native `NConfirmButton` commits. Nothing on the screen scrolls, so no drag can select |
| Rotating-streak tickbox | An `NTickbox` toggle; reversible, and nothing commits until embark |
| Rooms, rewards, shops, rest sites, events | Standard types. Dread adds no room, screen, or reward type, and no subclass of a patched type |
| Knowledge Demon dominion | Opens the patched `NChooseACardSelectionScreen`; the other twelve dominions open no choice screen |
| Co-op synchronizers | Unchanged by Dread, including the treasure, event, map, and merchant paths |
| First-visit disclaimer | Its confirm button is hit-testable during the delayed fade-in, so a stray tap can dismiss it unread. The information stays reachable from the info button, and Blitz has the same shape |

The per-act dominion is stated only in the top-bar boss icon's hover tip, which in Dread replaces the boss tip. That needs no mod path either, for the same reason as the Blitz map strip: `NTopBarBossIcon` is an ordinary `NClickableControl` whose `OnFocus` builds the dominion tip and whose press has no action, so a resting finger raises it and nothing competes for the release.

Neither mode overrides any of the 26 patched methods, checked across the v0.107.1, v0.111.0, and v0.114.0 assemblies; an override would make `AccessTools.DeclaredMethod` stop firing silently. The newest target, `NMerchantSlot.ClearHoverTip`, is structurally immune: it is non-virtual, and no merchant-slot subclass declares a member of that name on any of the three. One shape to watch: the patched `NSimpleCardSelectScreen.OnCardClicked` is itself an override of `NCardGridSelectionScreen.OnCardClicked`, and its five sibling screens are deliberately unpatched, four because they supply their own cancel/confirm preview and the combat pile screen because it keeps STS1's direct pick. A grid screen added under that base in a future beta would land in the same blind spot.

## STS1 fidelity differences

- **Dragging tips:** `AbstractCard.renderCardTip` and `TipHelper.render` permit tips in some touchscreen dragging states, but suppress them during targeting and in the drop zone. STS2 removes tips in `NMouseCardPlay.StartCardDrag`; the mod recreates/protects them for stationary inspection after release, not throughout those drag states. Matching this needs state-specific handling and visual comparison.
- **Aiming feedback:** STS1's targeted-aim path sets `GameCursor.hidden`; the mod continues showing its orb while aiming. Matching texture/fade does not establish identical visibility.
- **Hand geometry:** STS2 hitboxes and one-to-one movement after lifting are documented integration choices, not newly discovered missing screens.
- **End-turn hold:** STS2 already has `IsLongPressEnabled` and `NEndTurnLongPressBar`. Native ownership is retained, so no duplicate hold implementation is needed.

## Covered or deliberately native

| Area | Evidence and boundary |
|---|---|
| Standard rewards and choose-one screens | Patched `SelectCard` / `SelectHolder` |
| Generic relics and co-op treasure | Separate confirmation patches; treasure added in 0.2.6 |
| Removal, upgrade, transform, enchantment | Shared deck-selection screens provide native preview/confirmation, including event-originated effects |
| Card bundles | `NChooseABundleSelectionScreen.OnBundleClicked` opens native preview/cancel/confirm |
| Fake Merchant | Uses merchant inventory/slots, covered by purchase confirmation; its model currently excludes multiplayer runs |
| Other shops and rest options | Shared callbacks are patched; native validation remains authoritative |
| Mend a teammate | Rest action confirmed first; `MendRestSiteOption.OnSelect` then targets characters or party rows natively |
| Potions for allies or merchant | Popup and `NPotionHolder.TargetNode` already handle creatures, party rows, and merchant buttons |
| Teammate details | Party-row release opens `NMultiplayerPlayerExpandedState` outside targeting |
| Card intent synchronization | Native `NPlayerHand.StartCardPlay` still notifies `HoveredModelTracker`; action queue is retained |
| Map scrolling | Map-point scenes configure 20/30-unit drag rejection, checked by `NButton` |
| Map drawing/erasing | Visible tool buttons start left-button drawing; right/middle shortcuts are not the only entry |
| Map votes and pings | Native tap votes; repeat tap pings. Extra confirmation is a separate co-op UX decision, not an STS1 fidelity requirement |
| Enemy/player information | Reuse native hover content; do not expose hidden information |
| Combat hand/pile selection | Native count/confirmation flags retained; lack of universal extra confirmation is not itself an STS1 mismatch |

## Validation still required

Validate the new simple-grid, ancient gift/event inspection, and Crystal Sphere paths. Shared-event voting remains native by design; reaction-wheel touch support is deferred.

For each staged action, check replacement, cancellation, context changes, disabled controls, repeated confirmation, and host/client completion. Multiplayer previews must not submit gameplay commands. Retest native behavior with touch disabled and with controllers. Build/API checks do not establish these runtime outcomes.
