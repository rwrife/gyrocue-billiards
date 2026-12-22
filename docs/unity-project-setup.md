# Unity Project Setup (Mobile-First)

This repository now includes a Unity-ready baseline scaffold.

## Target Editor Version

- **Unity `2022.3.62f3`**
- Stored in `ProjectSettings/ProjectVersion.txt`

## Adaptive Display Profiles

`AdaptiveDisplayController` classifies the viewport on enable and whenever its pixel
dimensions change. A shorter-to-longer side ratio of at least 0.65 is `Expanded`;
otherwise it is `Compact`. The ratio is orientation- and pixel-density-independent, but
does not measure physical or logical width: small square windows are also `Expanded`.
Invalid transient screen dimensions leave the last valid profile unchanged.

The classifier is a foundation only: no scene currently attaches it, and camera framing,
controls and the expanded side panel are separate follow-up work. Validate the threshold
and resulting layouts on actual devices and resizable windows before shipping.

`PracticeControlLayout.StrokeWidgetInSafeAreaFor` and `ElevationStripInSafeAreaFor` give
profile-aware control rects. `Compact` returns the original percentages unchanged.
`Expanded` keeps the stroke widget about 320 x 128 pt (bottom-centred) and the elevation
strip about 80 x 204 pt (bottom-right thumb zone) instead of scaling them with the larger
display, and never exceeds the compact proportions on small windows. Sizes use iOS logical
points (163 per inch); `PixelsToPoints` converts using `Screen.dpi`, treating an unknown DPI
as points. The HUD and input router do not consume these yet; that wiring, including
relayout on a live fold/unfold, is the follow-up UX slice.

`OrbitCameraFraming` defines the camera tuning for each profile. `Compact` matches today's
practice camera (1.15 m, 50° field of view, 8–72° pitch). `Expanded` is a broadcast-style
wide shot (1.6 m, 58°, 14–72° pitch) so more of the table and room is in frame for the same
aim. `OrbitCameraFramingBlend` eases between them on unscaled time (0.18 s time constant:
about 95% of the way in half a second, exactly on target after about 1.25 s) so a live
unfold or refold glides instead of cutting, and can
reverse midway. `OrbitAimController` and the practice camera do not use it yet; feeding the
current profile in and applying the blended framing is the follow-up UX slice.

## iOS Resizable Windows

The iOS Player setting **Requires Full Screen** is disabled (`uIRequiresFullScreen: 0`)
so the app can use a resizable window instead of requiring a full-screen display. Keep
this setting off to support wider layouts when the available screen space changes, including
on foldable devices. The project-sanity CI check verifies the serialized Player setting.

## Initial Folder Layout

- `Assets/Scenes`
- `Assets/Scripts/Practice` — the 3D practice stack
- `Assets/Scripts/Core`, `Assets/Scripts/Input`, `Assets/Scripts/UI` — the earlier 2D stack
- `Assets/Prefabs`
- `Assets/Tests/EditMode`
- `Assets/Tests/PlayMode`

## Scenes

All three scenes are registered in Build Settings, `Title` first.

- **`Title.unity`** — builds its canvas at runtime and opens `Practice`.
- **`Practice.unity`** — the current focus. `PracticeTableBuilder` builds the 3D table
  from Unity primitives at runtime and wires the whole control rig.
- **`MainTable.unity`** — the earlier 2D prototype, kept for reference.

No scene carries inspector wiring; each is constructed in code, so there are no
serialized references to drift.

## Practice Mode (3D)

The current focus, and the first fully 3D part of the game. Single player, no turns:
pocketed balls stay down, a scratch spots the cue ball, and clearing the rack re-racks it.

`LocalMatchState` provides a separate two-player rules and turn-state foundation. It is not
wired into the practice scene or title screen: match shot collection, ball placement,
messaging, and real-scene end-to-end validation are still required before it is playable.

`PracticeTableBuilder` builds the table at runtime from Unity primitives, in real-world
metres on the XZ plane with the cloth at `y = 0`. Primitives are placeholders for real art.

Drag the table to aim, use the ball-face widget at the bottom to stroke (draw down, slide
up — speed sets power, stopping point sets the tip contact), and the right-hand strip to
raise the cue.

Full detail — table geometry, control mapping, the strike and cloth-contact physics, and
how to run the tests — is in **[practice-mode.md](practice-mode.md)**.

## Notes

- `GameBootstrap` sets baseline runtime defaults for mobile framerate behavior.
- `BootstrapTests` provides a starter edit-mode test using Unity Test Framework.
- `Packages/manifest.json` includes core mobile/input/test dependencies, and both
  `com.unity.modules.physics` (3D, used by practice mode) and `com.unity.modules.physics2d`
  (used by the legacy 2D scene).
- The `CueBall` tag is registered in `ProjectSettings/TagManager.asset`; the 2D pocket
  controller falls back to it when no cue-ball reference is set.

## iOS Signing and TestFlight

The Unity project does not pin an iOS bundle identifier or Apple team. Before the
first upload, the release owner must register an explicit bundle ID under the
intended Apple Developer Program team and create the matching App Store Connect
app record. `com.rwrife.gyrocuebilliards` is a proposed ID, not a registered one;
use the exact registered ID for every upload to that app record.

CI exports an unsigned Xcode project. Sign it on a Mac with Xcode using the
release team's account. Prefer Xcode automatic signing; use manual signing
only if team policy requires it. For manual signing, the release owner supplies
the matching Apple Distribution certificate and private key, and the App Store
distribution provisioning profile for the app's bundle ID and capabilities. Keep
private keys, signing credentials, and provisioning files out of the repository.
Select the team locally in Xcode, not in the checked-in Unity settings.

1. In GitHub Actions, open a **Unity CI** run for the commit being released.
   Confirm **iOS build check** succeeded (not just **iOS build sanity fallback**).
   Download and extract `ios-build-artifacts`. The upload step also runs after
   a failed export; artifact presence alone does not mean the build succeeded.
   Without `UNITY_LICENSE` ([#47](https://github.com/rwrife/gyrocue-billiards/issues/47)),
   the full export is skipped.
2. On the Mac, open `Unity-iPhone.xcodeproj` from the extract, or the Xcode
   workspace if the export includes one for dependencies. On the `Unity-iPhone`
   app target, set the bundle identifier and select the release team under
   **Signing & Capabilities**. Enable **Automatically manage signing** or select
   the team's manual signing assets as appropriate. For a fresh export, repeat
   these local settings.
3. Check the version and give the build a new build number in Xcode before
   archiving. Select the app scheme and a generic iOS device destination (not a
   simulator), then choose **Product > Archive**. In Organizer, validate the
   archive and choose **Distribute App > App Store Connect** to upload it.
4. Verify the expected version and build number appear and finish processing in
   App Store Connect's **TestFlight** tab. Complete any required export-compliance
   information and assign the build to an internal test group. External testing
   may require Beta App Review.

This is a manual release path, not an automated upload. A signed archive and
TestFlight install have not yet been verified; the app icon and launch screen
are tracked in [#58](https://github.com/rwrife/gyrocue-billiards/issues/58).

## Next Recommended Steps

1. Replace the practice-mode primitives with real 3D art (meshes and materials only — the
   layout is derived, not authored).
2. Add practice goals: drills, targets, or a shot clock, so the mode has something to
   practise against.
3. Port match rules to 3D, then retire the 2D `MainTable` stack.
4. Fix the `RemoteSensorInputAdapter` aim mapping before resuming dual-phone work.

## Recently Completed

- Pivoted to 3D: `Assets/Scenes/Practice.unity` plus `Assets/Scripts/Practice/` implement a
  single-player 3D practice table with stroke-based cue control and jump-shot physics.
- Editor upgraded to `2022.3.62f3`; generated `.meta` files and `ProjectSettings` committed.
- `Assets/Scenes/Title.unity` added; opens practice mode.
- `Assets/Scenes/MainTable.unity` scaffold added with camera + table placeholder hierarchy.
- `Assets/Scripts/Core/TableLayoutConstants.cs` added for shared layout sizing and aspect-fit camera math.
- `docs/main-table-scene-layout.md` documents initial coordinates/object layout.
- `Assets/Scripts/Input/TouchAimSwipeController.cs` added for drag-to-aim + swipe-shot controls.
- `Assets/Tests/EditMode/TouchAimSwipeControllerTests.cs` and `TouchShotMathTests.cs` added for touch input behavior coverage.
