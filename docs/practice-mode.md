# Practice Mode (3D)

Practice mode is the project's current focus and the first fully 3D part of the game.
It is single player: there are no turns and no opponent.

`Assets/Scenes/Practice.unity` holds one component, `PracticeTableBuilder`, which
constructs the entire table at runtime. Nothing is wired in the inspector, so there are
no serialized references to drift.

## Graphics status

The table sits in the centre of a **man-cave room** — brick and wood-panelled walls,
a bar with stools and bottle shelves, a fireplace, neon signs, a TV, a dartboard,
game machines and shelves of memorabilia — with dramatic warm lighting from pendant
spots over the table, a fireplace glow, and coloured neon washes. Drag anywhere on
the table to orbit the camera and take the room in.

**The room is a fixed scene asset, not code.** Every wall, prop and light is a plain
GameObject under `ManCaveRoom` in `Practice.unity`, using material assets from
`Assets/Materials/ManCave/` — select, move, re-light or replace any of it in the Unity
editor without touching a script. Objects standing in for store purchases are grouped
under `PH_*` parents; the full shopping list mapping each placeholder to the asset to
buy is in [man-cave-asset-list.md](man-cave-asset-list.md).

Only the gameplay surfaces stay code-built (`PracticeTableBuilder`): playfield, cushions,
pockets, balls and cue, because their dimensions are load-bearing for physics. The
builder's `createLighting` flag is off in this scene so the room's authored lights and
ambient win.

## Table geometry

Real-world metres, laid out on the **XZ plane with the cloth at `y = 0`**:

| | |
|---|---|
| Playfield | 2.54 m x 1.27 m (9-foot) |
| Ball | 57.15 mm diameter, 0.17 kg |
| Cushion | 50 mm thick, 37.5 mm tall |
| Pockets | 60 mm corners, 65 mm sides |

Real units matter: Unity's default gravity is then already correct for jump shots, with
no scaling fudge anywhere in the physics.

The scene sets a **5 ms fixed timestep**. Balls this small moving this fast will
otherwise tunnel straight through a 50 mm rail in a single 20 ms step.

Long rails are split at the side pockets and short rails span between the corners, so
every pocket mouth stays open.

## Controls

One drag does one thing, decided by where it starts (`PracticeInputRouter`). Mouse and
touch travel the same path, so the editor plays like the phone.

### Aim — drag the table

Dragging anywhere outside the two widgets swings the camera around the cue ball
(`OrbitAimController`). Where the camera looks is where the shot goes, so framing and
aiming are one gesture. Pitch is clamped to 8-72 degrees.

### Stroke — the widget at the bottom is the cue ball

`CueStrokeGesture` reads the widget in **ball-face coordinates**: `(0, 0)` is dead
centre of the cue ball, `y = +1` and `y = -1` are its top and bottom edges, and below
`y = -1` is backswing room.

1. **Draw down** below the ball to pull the cue back.
2. **Slide up** to deliver.

Two things are read from that upward slide:

- **How fast you slide sets the power.** Speed is measured from the deepest point of the
  draw, so a stutter mid-pull does not count as the start of the delivery.
- **Where you stop sets the tip contact point.** Stopping high on the face follows,
  stopping low draws, stopping off to one side puts english on the ball.

A stroke needs a real backswing and a real delivery to fire — a pull-back alone does
nothing, and neither does a slow nudge.

### Elevation — the strip on the right

Raises the butt of the cue from level to 70 degrees.

## Shot physics

`CueStrikeMath` converts a stroke into cue-ball motion. It is a playable approximation
rather than a full contact simulation, but the relationships it encodes are the real
ones.

**Spin from the tip offset.** The tip lands at point `p` on the ball face and the
resulting angular velocity is the solid-sphere result:

```
w = (p x v) * 5 / (2 * r^2)
```

A maximum-height hit therefore spins the ball *faster* than a natural roll — real
overspin — while a low hit spins it backwards against its direction of travel. Offset
left or right gives english about the vertical axis.

**Miscue.** Past half a ball radius from centre the tip slides off: power drops to 35%
and all spin is lost.

**Jump shots.** An elevated cue trades horizontal speed (`cos`) for downward tip speed
(`sin`). That downward component drives the ball into the slate, which rebounds it —
but only when striking *above* centre. High tip plus steep cue plus power lifts the ball
off the cloth; the same cue below centre scoops it forward with no lift at all, which is
what happens on a real table.

**Cloth contact.** `ClothContactMotion` supplies what PhysX will not. While the contact
patch at the bottom of the ball is sliding, friction acts on the ball's velocity *and*
its spin — that coupling is what actually turns backspin into draw rather than
decoration. Once the patch stops sliding the ball rolls under rolling resistance alone,
and spin about the vertical axis is preserved separately, because that is english, not
roll.

## Session loop

`PracticeSessionController`:

- Pocketed object balls stay down.
- A scratch increments a counter and spots the cue ball back on the head half. There is
  no ball-in-hand, because there is no opponent to give it to.
- Clearing the rack re-racks it.
- Input is locked while balls are moving and unlocks once the table settles.
- Pause freezes the table and rejects both touch and remote strokes until resume.
- Restart creates a clean practice session: full rack, cue ball spotted, and shots,
  pocketed balls, scratches, and last-miscue state reset.

`PracticeShellController` builds a safe-area-aware PAUSE button and overlay at runtime.
The overlay offers resume, restart practice, and return to title; it deliberately does
not pretend practice has a win/loss replay state. A terminal replay surface belongs to
the future 3D local-match mode when that mode consumes the existing 8-ball rules core.

All runtime canvases and the touch hit regions use `Screen.safeArea`. The stroke widget
and elevation strip are defined inside the safe-area viewport, so the visual widgets and
input routing stay aligned around notches and home indicators.

## Optional feedback and accessibility

`PracticeFeedbackController` generates six short clips at runtime, so cue strike,
ball-to-ball contact, cushion contact, pocketing, miscue, and jump-shot landing feedback
remain source-controlled without binary audio assets. Cue-strike volume follows the
original `CueStrokeSample.Power01`; contact and landing cues use lower mix ceilings and
per-cue debounce windows so a break does not become a wall of sound. The same events
can produce a brief low-alpha color pulse behind the controls as nonessential visual
feedback.

A clean cue strike also offsets the orbit camera briefly in its view plane. Harder
strokes shake more, while camera rotation, aim, and ball physics stay unchanged.
Reduced feedback suppresses the shake and clears it immediately if already active.

The pause surface persists three local toggles: sound, haptics, and reduced feedback.
Haptics are requested only for stroke release, pocketing, miscues, and clearing the rack
on supported iOS and Android players. Unity's portable `Handheld.Vibrate()` cannot vary
strength, so `PracticeHapticRamp` ranks moments by pulse count: a normal stroke or pocket
plays one pulse, a hard stroke (power at least 0.8) or a miscue plays two, and clearing the
rack plays three. `PracticeHapticSequencer` spaces pulses 0.18 s apart on unscaled time, lets
a more important moment extend the pending pattern instead of stacking another one, and
rate-limits rapid pocket bursts. Pausing, disabling the controller, or turning haptics off
drops any pending pulses. Reduced feedback immediately suppresses haptics and opts out of
nonessential visual feedback while retaining the user's stored haptics preference for
when reduced mode is turned off. Editor and unsupported-device paths remain no-op safe.

During a shot, hard ball-to-ball impacts and fast pockets briefly slow the table.
The effect uses unscaled time and a cooldown, so rapid contacts cannot keep the
table slowed. Pausing, restarting, or enabling reduced feedback clears it.

The runtime-built balls now carry stable `BallIdentity` numbers and use the standard
`EightBallRack` order. A `CueBallContactTracker` records the first object-ball contact for
each stroke. Practice deliberately ignores match turns and terminal results, but shares
those physical identity/contact hooks with the 3D local-match rules described in
[eight-ball-rules.md](eight-ball-rules.md).

`BallTrackerSnapshot` and `ShotHistoryLog` are the data for the planned iPhone Duo side
panel (issue #55). A snapshot lists the solids, stripes and 8 still on the table from any
on-table query (`EightBallRules.IsBallOnTable` today, active practice balls later), what a
grouped player still needs, and whether they are on the 8. The log keeps the last eight
strokes newest-first with one-line summaries such as `3: sank 2, 11 · scratch`. Practice
does not record strokes into it or show a panel yet; that wiring and the expanded-only
panel follow in later PRs.

## Tests

- **EditMode** — `CueStrikeMathTests`, `CueStrokeGestureTests`, `PracticeTableLayoutTests`,
  `PracticeControlLayoutTests`, `SafeAreaLayoutTests`, `GameFlowStateTests`,
  `PracticeFeedbackSettingsTests`, `EightBallRulesTests`, and `BallTrackerModelTests` cover the pure strike
  physics, stroke state machine, table and safe-area layout, title/start/pause/resume/
  restart transitions, feedback persistence/mix/shake decay/debounce/landing transitions,
  haptic pulse ramp and spacing, numbered rack, group assignment, foul/terminal outcomes,
  reset, first-contact capture, and the ball-tracker/shot-history data.
- **PlayMode** — `PracticeTablePlayTests` loads the real scene and checks that it builds,
  including all feedback reporters and generated cues; that feedback settings persist
  and reduced mode suppresses haptics and camera shake; that a hard stroke plays a spaced
  two-pulse haptic pattern and pausing drops pending pulses; that pause rejects shots and
  restart resets the full session; that a shot settles without balls escaping the table;
  that a draw shot pulls the cue ball back behind the contact point; that an elevated
  high strike clears a full ball radius and lands again; and that a scratch spots the cue ball.

Run them headlessly (the editor holds a lock on the project, so use a copy):

```bash
cp -R Assets Packages ProjectSettings /tmp/gyrocue-test/
/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity \
  -batchmode -runTests -testPlatform PlayMode \
  -projectPath /tmp/gyrocue-test \
  -testResults /tmp/gyrocue-test/results.xml \
  -logFile /tmp/gyrocue-test/log.txt -nographics
```
