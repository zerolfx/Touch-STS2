# Changelog

Release notes describe implementation changes. Offline checks and in-game validation are recorded separately in the [test report](docs/TESTING.md).

## 0.2.12 - 2026-11-29

- Hold a shop card or relic to open the game's own inspector screen without purchasing it, including one too expensive to buy. This reaches the native preview that previously needed a right-click or a controller. Potions, the removal service and Blitz tokens have no such screen and already show their whole description under a resting finger, so they keep native tap handling.
- Keep the selected item's description on screen while the finger travels to the confirmation checkmark, so a purchase is no longer confirmed blind. The pinned description is released with the confirmation, and native hover is left in charge whenever the pointer is still on the item.
- Release a staged confirmation when the touch runtime faults, so a mod that has disabled itself cannot leave a description or a confirmation button that native play can no longer remove.
- Accept a verified game-version range, v0.107.1 through v0.114.0, instead of two exact baselines, so neither stable v0.111.1 nor beta v0.114.0 reports an unsupported version.
- Report the supported versions from one constant, so the startup log and the warning cannot disagree.
- Record Blitz and Dread coverage and the rule that beta-only game modes must be resolved by name, because the mandatory patch manifest is all-or-nothing on the stable branch.

## 0.2.11 - 2026-10-14

- Fix mod loading on the default stable game branch (v0.107.1).
- Support mouse/controller switching on both stable v0.107.1 and beta v0.111.0.
- Remove the mod's incorrect game-version warning on the supported stable branch.

## 0.2.10 - 2026-09-22

- Clear native hover explicitly after combat pointer parking, including when the display backend ignores cursor warping.
- Keep held pointer gestures and deferred releases from being interrupted by controller input; discard those controller events instead of replaying them later.
- Add shared-code Godot input and hover regressions on Windows and Linux, with headless engine checks in the existing Ubuntu CI job.
- Explain the Windows testing and lack of Steam Deck hardware testing in the Workshop description, and invite player feedback.

## 0.2.9 - 2026-09-21

- Register the three options with RitsuLib's Mod Settings, replacing the BaseLib and ModConfig integrations.
- Preserve saved preferences and localized labels, with native and plugin settings sharing one configuration store.
- Keep the native cursor visible in RitsuLib's settings page.
- Lead the Workshop description with the manual activation requirement and the game's native settings path.

## 0.2.8 - 2026-09-21

- Keep the native cursor on the main-menu home page, pause menu, and settings so touch mode can be disabled with a mouse. Other menu subpages retain touch behavior; opening the pause menu does not move the pointer away.
- Refresh hover after a touchscreen selection opens a preview, preventing covered cards from leaving their tooltips over the new screen.

## 0.2.7 - 2026-09-20

- Use the simple card grid's native confirmation button for touchscreen choices, including event rewards and generated-card selections.
- Confirm ancient gifts before executing the choice; allow holding event options with hover tips to inspect them without selecting on release.
- Preview Crystal Sphere's affected area before confirmation, rechecking the tool, remaining uses, and hidden cell before spending a use.
- Keep the Crystal Sphere preview visible while moving to confirm and prevent overlapping submissions during reveal animations.
- Add 23 engine-free checks for pending confirmation, replacement, cancellation, invalidation, cleanup, and repeated submission.
- Preserve direct shared-event voting; defer a touchscreen reaction-wheel entry point.

## 0.2.6 - 2026-09-20

- Require confirmation before submitting a co-op treasure relic vote in touchscreen mode, including chests with only one available relic.
- Keep unconfirmed choices local and cancel them when the selection becomes invalid or relic distribution begins.
- Publish versioned bilingual Workshop change notes automatically during uploads; reject missing or empty notes.

- Add English and Chinese settings screenshots to the Workshop gallery after the gameplay demonstrations.
- Localize the Workshop title and description, document intended touch devices and remote play, and link the public GitHub repository and issue tracker.

## 0.2.5 - 2026-09-20

- Keep input-setting labels at the native 28-point size and align their tickboxes with the game's settings layout.
- Register optional BaseLib and ModConfig settings, sharing saved preferences and localized labels across all three entry points.
- Add offline checks for settings synchronization, defaults, and optional plugin adapters.
- Add combat, reward, and shop demonstration GIFs, plus a touchscreen cover illustration.
- Add a local Workshop upload script with verified packaging, pinned uploader download, preview mode, and persistent item IDs.

- Add a GitHub Actions build for pushes, pull requests, tags, and manual runs.
- Pin the CI reference-assembly dependency and verify packaged files, versions, embedded resources, and SHA-256 checksums.
- Include the original 845-byte STS1 cursor texture so builds no longer need an STS1 installation or CI secrets.
- Rewrite project documentation in English and keep localized text in i18n resources and fixtures.
- Separate the project overview, build instructions, and release history.
- Organize the initial repository history by implementation and documentation.

## 0.2.4 - 2026-09-20

- Replace the custom yellow touch ring with STS1 PC's original orb texture.
- Match its 32-pixel base size, centered position, press rotation, initial opacity, and frame-based fade formula.
- Follow the pointer during dragging and scrolling without replaying feedback for synthetic confirmation clicks.
- Add cursor timing checks at 30, 60, and 144 Hz and verify the embedded texture hash.

## 0.2.3

- Support targeting allies through both battlefield characters and the left party sidebar.
- Revalidate the native target at release and prevent invalid sidebar entries from selecting objects behind them.
- Add hold-to-preview for special card rewards, including recovered stolen cards, without claiming on release.
- Fall back to the native card inspector when a holder has no alternate-action binding.
- Reuse native relic, power, intent, and teammate detail views.

## 0.2.2

- Add separate confirmation for generic card and relic choices, retaining native skip rules.
- Preserve native deck previews for removal, upgrade, transform, enchantment, and bundle selection.
- Show native insufficient-gold feedback immediately instead of opening purchase confirmation.
- Recheck stock, price, and available gold before submitting a purchase.

## 0.2.1

- Preserve the grab offset and one-to-one pointer movement for untargeted cards; eliminate the jump when crossing the drag threshold.
- Convert viewport coordinates to the card parent's local space and cancel conflicting position tweens.
- Replace the custom confirmation bar with the game's native confirmation button, retaining existing skip and reward controls.
- Localize the three settings in all 16 supported game languages, including live font and language updates.

## 0.2.0

- Add two-step confirmation for card rewards, shop purchases and removal services, and rest-site options.
- Allow dragging lists from child entries while suppressing accidental selection.
- Add optional hold-to-inspect and touch feedback settings.
- Keep selected-card tips visible during inspection and enlarge main-menu touch targets within the available layout.
- Add diagnostics, cleanup on context changes, and noncombat compatibility checks.

## 0.1.1

- Anchor targeted cards at the lower center while aiming, 260 scaled units above the bottom, instead of following the pointer upward.
- Reset the aiming state for each newly selected card.

## 0.1.0

- Introduce the input-settings toggle, drag-to-play, tap-to-inspect, and tap-to-target flows.
- Support cancellation, switching cards, controller handoff, and hover cleanup.
- Preserve native play validation and action submission; scope overrides to card-play controllers owned by the mod.
