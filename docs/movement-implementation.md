# Realistic movement for Quarterback

Cloud Codex implementation brief · Unity project in `Quarterback/` · Run commands from the repository root.

## Assignment

Implement phases 1–5 below. Deliver phases 1–3 together as the first playable checkpoint, measure the results, then add catch and pursuit movement and coverage leverage. **Defer all player differentiation to a future build.** Every receiver uses the same movement settings. Every coverage defender uses the same movement settings. Differences in assignment, posture and current momentum are intentional.

The key play to get right is a receiver breaking across the field against man coverage. The receiver brakes before the break, plants and drives across. The defender briefly continues on the old read, then brakes, redirects and recovers. The quarterback should be able to anticipate that short window. A straight vertical should never trigger the same hesitation.

Read [the game vision](game-vision.md), [first-drive specification](build-handoff.md) and [current build and checks](first-drive.md). Keep the approved game rules. This brief updates movement and route timing. All new numbers below are starting gameplay values for tuning, not measured athlete data. Record any changes and their effect.

## Keep these behaviours stable

- Preserve the ten plays, five receiver assignments, six coverage shells, stationary quarterback and camera, engaged trench pair, controls, visibility rules and automatic run after catch.
- Keep the five-second sack clock, 0.45-second windup and release winning an exact tie. Keep lob, touch and bullet speeds at 18, 25 and 35 yards per second respectively. Preserve arcs, contest rules, drops, scoring, tackles and boundary resolution. Evaluate timing before suggesting changes to these systems.
- Use yards and seconds. Retain the 120 Hz simulation, exact input timestamps and split steps at football events. Handle zero-duration steps. Keep movement independent of render rate and preserve seeded replay. Add no random reaction jitter.
- Keep simulation in plain C# under [Core](../Quarterback/Assets/Drive/Core/). Use Unity presentation for facing and visual feedback. Avoid per-tick allocations, physics-driven route prediction and new asset dependencies. Include Unity metadata for added assets.

## 1. Shared movement and tuning

Start with the current speed limits to isolate acceleration effects. If deep routes consistently develop too late, trial a small shared receiver speed increase separately and report the comparison.

| Situation | Initial limit in yd/s |
| --- | ---: |
| Receiver on route | 7.60 |
| Defender matching in man | 6.85 |
| Defender in zone | 6.30 |
| Defender breaking on nearby pass | 7.00 |
| Defender pursuing after catch | 8.50 |
| Ball carrier running upfield | 7.25 |

Treat these as desired limits. When a situation changes, carry velocity through the transition and approach the new limit smoothly. Do not snap a receiver down to 7.25 at possession.

Use a shared tuning object for top speed, acceleration curve, braking strength, agility, reaction delay and recovery. Pass the settings into the route planner and movement functions explicitly. Keep mutable state such as velocity, facing, stance and pending reactions separate for each moving player. Reset it on play selection and restart. This allows a future build to supply different settings without changing the simulation API. **Do not build ratings, individual profiles, roster data, random variation, progression or attribute UI now.**

### Launch from rest

| Seconds | 0 | 0.20 | 0.40 | 0.60 | 0.80 | 1.00 | 1.40 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fraction of top speed | 0% | 30% | 55% | 73% | 85% | 93% | 100% |

Interpolate between samples and integrate speed over time to get distance. A clear vertical at 7.6 yd/s should cover about 4.40 yards in the first second and 7.33 yards by 1.40 seconds with linear interpolation. Verify against the integrated curve. Use the same launch principle for defenders and stationary catches. Resume acceleration from current speed after a slowdown.

Limit turning as well as speed. Permit tight pivots at low speed and require a wider radius or braking at high speed. One approach is to cap lateral acceleration so the minimum radius grows with speed squared. Handle rest and reversals explicitly. Keep facing separate from travel direction so a defender can backpedal while watching a receiver.

## 2. Plan receiver movement and predict throws

Build a time-based path from [Playbook.cs](../Quarterback/Assets/Drive/Core/Playbook.cs) once per route and field spot. Keep the existing play concepts and start positions. Identify route endings explicitly in the playbook since a short straight hitch and a vertical compressed by the goal line can have similar geometry.

| Change in heading | Example | Speed retained at break | Man reaction delay |
| ---: | --- | ---: | ---: |
| 0° | Straight | 100% | None |
| 30° | Shallow bend | 90% | 0.08 s |
| 45° | Slant or corner | 80% | 0.12 s |
| 90° | Out or dig | 55% | 0.18 s |
| 135° | Comeback | 35% | 0.22 s |
| 160–180° | Curl or reversal | 15% | 0.25 s |

1. Apply field limits first. Remove duplicate points and ignore negligible direction changes. Compute the actual angle between consecutive travel directions and interpolate the table. Treat a smooth bend as one cut.
2. Estimate approach speed without braking. Apply the retention fraction to that speed so a short route cannot gain speed by cutting. Limit speed further if the bend is too tight. Round the corner within the available space, preserving the designed break depth as closely as possible. Use a near-stop and plant for a reversal.
3. Plan braking in advance. For constant braking magnitude `a`, start slowing about `(entrySpeed² - breakSpeed²) / (2a)` yards before the break. A backward pass over distance samples can enforce reachable speeds for closely spaced cuts and stops. A forward pass enforces acceleration from rest and out of each break. Avoid overshooting short segments.
4. Recover with a slightly stronger acceleration after a planned plant. Trial 1.10 times ordinary acceleration and cap at route speed. Avoid instant boosts. Keep braking, turn limits and recovery independently tunable.
5. Expose position and velocity at arbitrary elapsed times from one immutable plan. A cached table with interpolation is suitable. Queries must work out of order, including between ticks and beyond the route end. Invalidate cached plans when the spot or relevant tuning changes.

### Route endings

| Assignment | Behaviour |
| --- | --- |
| Curl | Plant, work back to the designated point, turn towards the QB and settle. |
| Hitch or stick | Brake into the target, face the QB and hold. |
| Vertical | Keep running through available space, then brake before the permitted end-zone limit. |
| Crossing route | Ease down approaching the sideline and stop in bounds. |
| Flat | Settle in the assigned area with space to stay in bounds. |

Maintain the existing eight-yard end-zone depth cap. Keep endpoints predictable and independent of live defenders so automatic lead remains reliable. Derive the play cards, ground art and movement from the same planned geometry, including rounded corners, extended verticals and compressed goal-line routes. Inspect [DriveHud.cs](../Quarterback/Assets/Drive/DriveHud.cs) and [Field.cs](../Quarterback/Assets/Drive/Field.cs) for consumers.

### Automatic lead is part of this phase

In [Game.cs](../Quarterback/Assets/Drive/Core/Game.cs), use the same plan for live positions, launch prediction and catch velocity. Keep the interception-time search. Solve for flight time `t` where `distance(QB, route.At(release + t)) = passSpeed × t`. Check the search bracket still covers every legal target. A future sample must never advance live state or reveal a future cut to defenders. Test throws released before a cut that arrive during braking, through the turn, after recovery and after settling.

## 3. Defensive movement and reaction

In [Defense.cs](../Quarterback/Assets/Drive/Core/Defense.cs), retain assignments and replace instant movement towards the aim point with velocity and facing updates. Man defenders begin with the existing three-yard cushion. Backpedal to protect it, shuffle to mirror lateral movement, then open the hips and sprint when the receiver threatens to run past. Use separate entry and exit thresholds to avoid rapid stance changes. Charge a brief speed loss for the hip turn.

| Movement | Fraction of current forward speed limit |
| --- | ---: |
| Forward sprint | 100% |
| Diagonal run | 95% |
| Lateral shuffle | 70% |
| Backpedal | 60% |

- Start the table delay at the first observable change of direction, never from a future waypoint. For a rounded cut, use the observed turn so far to estimate severity. Count elapsed time from the original onset. Do not restart the timer on every sample or apply a second delay for braking.
- During the delay, extrapolate the previous read and keep moving under the normal movement limits. After the delay, update the aim, brake, turn and recover. A defender already facing the new direction may need very little braking.
- Zone defenders maintain their landmarks and react to threats in their area. Apply cut delay only when actively tracking a breaking receiver. Do not pause an entire zone or transfer a stale reaction to another assignment.
- Preserve the nearby-ball trigger during flight and prioritise pursuit on possession. Cancel obsolete reads, retain physical momentum and avoid stacking artificial waits on top of turn costs.

**First checkpoint:** compare Mesh, Levels and Dagger against man, Slant–Flat against zone, Curl–Flat against both and Four Verticals as a control. Check for a brief separation window, credible recovery and no automatic win on every cut. Inspect whether the existing man speed and slower backpedal let verticals beat coverage too easily.

## 4. Catch momentum and pursuit

Replace the current 0.1-second velocity estimate with the route velocity at arrival. Preserve immediate possession checks, including a catch on the goal line. Steer automatically upfield with the shared acceleration, braking and turning limits.

| Catch | Expected first movement |
| --- | --- |
| Vertical in stride | Carry nearly all forward speed. |
| Slant | Turn gradually upfield. |
| Cross | Continue laterally before turning. |
| Curl | Plant and redirect before accelerating. |
| Stationary | Start from rest. |
| Behind the body | Lose momentum only if an actual reach back can be detected. |

The current automatic lead targets the receiver directly. Do not invent inaccurate throws or apply a random behind-body penalty. If there is no measurable reach offset, document that case as unavailable until catch positioning supports it.

Replace the fixed forward pursuit offset with a bounded estimate of where the defender can meet the runner using relative position, runner velocity and attainable pursuit speed. Recalculate as the runner turns, constrain targets to the field and fall back to direct pursuit when there is no reachable intercept. Protect the sideline where appropriate. Let an overcommitted defender miss through momentum and recover naturally. Keep the existing tackle radius and first-boundary-crossing rules.

## 5. Coverage leverage

Bias the defender's desired position according to assignment and available help. Keep offsets modest and tunable. Preserve the six pre-snap shells, Cover 0 robber, Cover 1 deep middle, zone boundaries and Tampa 2 middle drop. Use deterministic scheme rules shared across players. Document which assignments use each bias.

| Leverage | Protects | Concedes space to |
| --- | --- | --- |
| Inside | Slants and digs | Outs and corners |
| Outside | Outs and corners | Slants and digs |
| Over the top | Deep passes | Underneath routes |
| Underneath | Short passes | Deep passes |

Check mirrored Flood plays for consistent behaviour. A defender must still cover their assignment and must never select leverage from knowledge of an unrevealed route.

## Verification and handoff

Run the existing suite before changes, at the first checkpoint and after phase 5. From the repository root run

```sh
dotnet run --project checks -c Release
python3 checks/project.py
git diff --check
```

Extend [DriveChecks.cs](../Quarterback/Assets/Drive/Editor/DriveChecks.cs), shared by Unity and the .NET harness. Replace the constant-speed `distance / Route.Speed` assertion with independent checks of route geometry, start, break, endpoint and sampled travel timing. Review single large defensive test steps and use realistic fixed ticks for elapsed-time checks. Keep existing rule and replay coverage.

- Verify the launch samples and integrated distance, continuous velocity through phase changes, bounded turning, braking before a cut, stronger slowing for sharper cuts under identical approaches, recovery and a stable final stop. Include short, clipped and zero-length segments.
- Compare man reaction onset to the table within one simulation tick for controlled fixed-angle cuts. Verify continued movement, one reaction per bend, no straight-route delay, reset on a new play, and possession overriding a pending read.
- Verify pass landing against actual receiver position within 0.01 yard in isolated uncontested tests for all three throws. Include fractional release times and goal-line compression. Test stationary, lateral and forward catches, pursuit overshoot, sideline exits and immediate scores.
- Retain all 900 seeded combinations of plays, shells, receivers and pass types and the 30, 59, 60, 90 and 120 fps replays. Compare outcome, spot, down and resolution time across frame rates within each build. Movement changes may alter historical outcomes. Investigate large shifts without forcing old totals.
- Sample additional early and late presses around breaks. Report before/after time to 5, 10 and 20 yards on a vertical, speed at representative breaks, nearest-defender distance at the break and 0.25 and 0.50 seconds later, plus pass outcomes and yards after catch. Identify any routes that no longer offer a useful throw before the deadline. Treat scripted results as diagnostics, not human completion rates.
- Where available, run **Quarterback → Run drive checks** and inspect from the QB camera in Unity. Check foot sliding, turns, readable separation, route art, receiver visibility, goal-line spacing and pursuit. Profile against the existing 60 fps device target. Report any unavailable Unity or hardware checks explicitly.

Update [first-drive.md](first-drive.md) to reflect the implemented behaviour. Return changed files, tuning values and rationale, exact checks and results, before/after measurements, limitations and remaining playtest questions. Leave unrelated systems and future player differentiation untouched.
