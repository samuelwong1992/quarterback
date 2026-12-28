# Quarterback first drive

## Run in Unity

1. In Unity Hub install **6000.7.0f1** with **iOS Build Support**. Add the repository's `Quarterback/` directory, the one containing Assets, Packages and ProjectSettings. Allow the first package restore and import to finish. Keep URP and the new Input System enabled.
2. Open `Assets/Scenes/SampleScene.unity`. The Main Camera has DriveController. The stadium, teams and UI appear at runtime. Look for missing script, shader or package errors in Console.
3. Choose **Quarterback → Run drive checks** and look for “Passed” in Console. This runs the same simulation suite as the .NET command below. To run it from a Mac shell with the Editor closed, from the repo root use

   ```sh
   /Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity \
     -batchmode -nographics -projectPath "$PWD/Quarterback" \
     -executeMethod Quarterback.DriveChecks.Run -quit -logFile -
   ```

4. Set Game view to landscape and press Play. Try 4:3 and a wide phone aspect. Check that Quick Play shows the yellow helmet and Live It shows the white helmet. Verify that the portraits continue behind the captions on all three cards. Click **Quick Play**, then a play. Use arrow keys while clicking, or drag the joystick. The top left control switches between motion and joystick when a sensor is available. In joystick mode tap Left or Right to move the pad. Recenter faces downfield.
5. Blue is offense, red is defense. Read the colored routes, blue line of scrimmage and yellow line to gain. Look toward a wideout to bring their number into view. Tap **Snap**. Tap a lit number once for a lob, double tap the same number for touch or hold for a bullet. Try Four Verticals, look left and follow #1 as he goes deep. Release before the sack timer expires. The QB drops from three to six yards deep over 1.15 seconds and plants early on a quick throw. Keep looking around after release to follow the catch and run. Select **Next Play** during a drive. After a win or loss, open **Drive Stats** and select **Play Again** to start fresh.

6. From the playbook, tap **Menu** and open [Live It](qb-replay.md). Return through **Library → Menu** after a replay. **Quick Play** resumes the same down and field position during this session. After a completed drive it starts a fresh series.

## Play Game

1. Choose **Play Game**. Tap a team name for the 32-team grid or cycle with the arrows. Selecting the other side's team swaps sides. Confirm both lineups and uniform previews. The five receiver numbers match the pass buttons.
2. Tap **Kick Off**, check the matchup and weather, then tap **Take the Field**. The first snap starts the clock. Regulation has four 2:30 quarters. Each half has three timeouts and a two-minute warning. The opponent receives the second-half kickoff.
3. Open **Clock / Plan** to call timeout, hurry up, spike, kneel or choose to play a two-point conversion after a touchdown. The default extra point is automatic. On fourth down, punt or attempt a field goal from the opponent’s 45 or closer. The kick button shows distance and estimated success.
4. Watch opponent possessions unfold over 4–8 seconds. Incompletions stop the runoff. A live user snap finishes at zero. Opponents need enough time to finish a play. Select **Next Drive** after playback. **Quit Game** preserves a separate Quick Play drive.

## On-field animations

You can snap while players jog into formation. The offense lines up immediately if you do. Set **Hurry Up** to shorten the approach. After a hot route or protection change, watch for the quarterback’s signal and the receiver’s or line’s response.

Pass type, placement, coverage and proximity to the sideline affect the catch animation. A defender can reach for a ball and lose it, or miss a tackle by inches. Blocks, dives, extra tacklers and goal-line reaches illustrate the simulation’s decisions. They do not change the spot, add a penalty or roll for a new outcome.

Tap during a kickoff, field goal, extra point, punt, spike, kneel or sideline break to skip the camera sequence. The first fifth of a second ignores taps so the selection itself cannot skip the sequence. Kick results and time charged to the game clock are the same either way.

## Reading the defense

Tap a numbered receiver before the snap, then pick one of eight hot routes. **Original** restores the playbook route. **Protection** in 11v11 shifts blocking time between lanes. A double team leaves the neighboring blocker more exposed. A sack in a full game costs up to six yards and can give up a safety.

Zone defenders follow the quarterback’s gaze. Look off a safety, then turn back to the intended receiver. **Pump** works once per play and locks the throwing arm for 0.48 seconds. Repeated targets attract extra help. A defender’s response depends on their reaction rating.

## Live It and settings

- In **Live It**, tap **Your Turn** on a replay. Snap, read the defense and tap your receiver. The game projects your pass against the recorded tracks. An open completion earns 60 points, matching the original target earns 20 more and release timing can add 20.
- **Settings** includes credits and the **Game Day** controls for the QB’s gear, sound, announcer, vibration, weather and lighting. Wind affects flight, wet conditions increase drops and bad weather reduces kick odds. Dome games stay dry. Announcer speech uses the iOS system voice.

## Format and career

Open **Settings** and tap **7 v 7** or **11 v 11** to switch formats. The preference persists across launches. In 7v7, the center blocks one defender and the sack timer lasts five seconds. In 11v11, five blockers face five rushers. The timer tracks the first rusher to reach the quarterback. Try both formats with Quick Play, Play Game or Career.

In team selection, SPD controls speed, ACC controls acceleration and AGI controls cuts and changes of direction. OL and DL are pass protection and pass rush grades. These are fictional ratings. Quick Play uses randomly varied athletic profiles and neutral line grades.

Open **Career**, select an empty slot and create a quarterback. Choose your format, preview a team and sign. Play all 17 fixtures yourself. Games save at the final whistle. Quitting before the final whistle leaves that fixture unplayed. See the [Career guide](career.md) for playoffs, upgrades, saves and verification.

## Drive stats

Yards per play includes every snap, including sacks and incompletions. Sacks count as plays but do not count as pass attempts. Air yards measure completed passes from the line of scrimmage to the catch, capped at the goal line. A catch behind the line has negative air yards. Yards after catch (YAC) measure the change in field position from the catch to the final spot. All three per-catch averages use completions. A dash means no attempts or catches qualified for that stat.

## Run in Xcode Simulator on Apple silicon

1. In Unity open **File → Build Profiles**, select **iOS** and choose **Switch Profile** if needed. Wait for compilation to finish.
2. Choose **Quarterback → Export iOS Simulator**. This exports the enabled scenes with the Simulator SDK and ARM64, then restores your previous SDK and simulator architecture.
3. Open `Quarterback/Builds/iOS-Simulator/Unity-iPhone.xcodeproj`. Choose **Unity-iPhone**, select an iPhone or iPad simulator and press **⌘R**. Use the joystick to look around.

Repeat the export after changing Unity assets or scripts. Keep the physical-device export in `Builds/iOS`. Both platforms use ARM64, but switching the Xcode destination alone cannot convert Unity's device libraries to simulator libraries.

## Build and run on iPhone and iPad

Use a Mac with Xcode supported by this Unity version and the device OS. Open Xcode once to install components and add your Apple account in Settings → Accounts. Have a signing team and a connected, trusted device with Developer Mode enabled when required.

1. In Unity open **File → Build Profiles**. Select the existing **iOS** profile in `Assets/Settings/Build Profiles` and choose **Switch Profile**. Install the iOS module through Hub if the target is missing. Verify SampleScene is enabled first in the shared Scene List.
2. Under **Player Settings → iOS** replace `com.example.quarterback` with a unique reverse-DNS bundle identifier owned by your team. Check iPhone + iPad, both landscape orientations only, full screen, Device SDK, IL2CPP and ARM64. The repository targets iOS 16.0 or later. Use a Development Build for profiling.
3. Choose **Build** and select a fresh `Quarterback/Builds/iOS` directory. In the generated `Info.plist` verify that `NSMotionUsageDescription` explains the motion controls. The iOS export callback supplies this if absent. Open the generated `Unity-iPhone.xcodeproj` in Xcode (use the workspace if one was generated). Select the **Unity-iPhone** application target → **Signing & Capabilities**. Enable automatic signing, choose your team and verify the bundle identifier. Resolve any provisioning prompts for each device.
4. Select the Unity-iPhone scheme and the connected iPhone as destination. Choose **Product → Run**. Repeat for the iPad. Re-export after Unity changes. Keep generated output, certificates, provisioning profiles and personal team settings out of source control.

## Device acceptance checklist

- [ ] Cold-launch offline on a phone and tablet. Check both landscape directions, notch, rounded corners and home indicator. Scroll to the last row and back. Test slow drags, flicks and canceled touches. Confirm each tap selects the pictured play, including on partially visible cards. No pink geometry, missing players or Console exceptions.
- [ ] Hold naturally, recenter, turn about 45 degrees each way and tilt up and down. Verify direction, about 48 degrees of horizontal view rotation for a 45 degree turn, unchanged vertical response, drift, stable horizon, rotation between landscape sides, resume from background and switching modes without a jump. Test seated and standing.
- [ ] Test pressing a receiver immediately after Snap, left and right pad placement, fallback without a sensor, dragging while throwing with a second finger, tap, double tap, hold, sliding off a held button, and pressing another number during windup. Turn away after committing. The original target stays locked. A very late press should produce a sack.
- [ ] Check that route lines and arrowheads stay attached to the starts and cuts inside each card at both phone and tablet resolutions. Compare each play card to ground art and movement. Check six shells, including two-high versus Tampa's middle drop. For reproducible inspection temporarily pass a specific Coverage enum to game.Select in DriveController.Press, then revert that change. Check that a receiver behind a defender or teammate remains selectable while in view. Pan offscreen and back. Check edge numbers in a crowd, with the pad on either side. Verify initial throw eligibility and try tapping the margins of all five buttons. Check marker and route removal at snap, ball readability, pursuit and the stationary camera.
- [ ] Hold the ball until the sack. Check the center and his opponent for staggered foot plants and hand contact. Scrub a full 11-on-11 replay, then return to Quick Play and Play Game. Verify both respect the selected formation.
- [ ] Finish a touchdown drive, lose on downs by waiting four times, check an interception and restart at first and ten on the 20. Try a short catch on fourth. Inspect goal-line routes and sideline spots. Safety logic has a synthetic backed-up test because starting at the 20 makes it hard to reach in normal play.
- [ ] Profile a full drive and repeated restarts on both devices. The target is 60 fps. Check input delay, heat, allocation spikes and readable distant receivers. Record model, OS, orientation, build revision, play, coverage if known, down/spot, receiver, clock at press, gesture, expected and actual result and attach logs or a screen recording for failures.

## Prototype decisions

- One yard per unit. The QB starts three yards behind center. Both formats have five receivers and six coverage defenders. Routes use absolute lateral positions and depths relative to the line, settle at the last waypoint and cap at eight yards into the end zone. Flats angle back two yards. Cards, ground art and movement share the same routes at the current spot, including goal-line adjustments. Downs use fractional spots with distance displayed rounded up.
- Motion uses the Input System's screen-compensated fused attitude relative to a calibration sample. Roll is suppressed and pitch limited to 75 degrees. Switching modes preserves heading. Selecting another play recenters. Joystick is the default without an enabled attitude sensor. A missing or invalid attitude stream triggers joystick fallback after a one-second startup grace period. If the stream recovers, tap the mode button to restore motion.
- All five numbered labels remain visible through traffic and pin to the nearest screen edge with a directional arrow when offscreen. Starting a throw requires the actual upper torso inside the safe viewport. Other players can contest the pass without disabling the button. The enlarged 100 × 96 buttons have separate 106 × 112 hit areas in the 540-unit HUD. Only live presses initiate throws. Each touch is tracked independently. Lifting the first finger counts as release regardless of position. A second press on the locked target still counts offscreen. At exactly 0.37 seconds the gesture closes before new input. Release at exactly the sack deadline wins the tie. The controller processes queued touch transitions using Input System timestamps before advancing to the frame boundary. Initial eligibility uses the last displayed receiver buttons. The sack clock continues through backgrounding.
- The simulation runs at 120 ticks per second and splits ticks at release, sack or arrival. Input timestamps remain independent of display frames. Passes solve travel time along the actual route at 18/25/35 yards per second for lob/touch/bullet, with progressively lower parabolic arcs. Each defender gets one attempt at closest reachable approach below 2.8 yards. Tight low passes risk interception. Wider or higher contact favors a bat. Uncontested drop chance is 1.5%. Tune in Core/Game.cs. The runner inherits the planned catch velocity and steers upfield. First possession at or beyond either goal line resolves immediately.
- Coverage is uniform random per selection. Zone players react within lateral bands and depth ranges. All six break toward nearby flight and pursue a bounded intercept after a catch. This is a fixed-difficulty approximation. Gameplay balance, sensor feel and visual clarity need playtesting.

## Play selection and camera

Swipe vertically through one list, or use the mouse wheel or drag in the Editor. Each row offers short, medium and deep reads from left to right. Release to select a card. Swiping or tapping to stop a fast scroll will not call a play. The list keeps its position between downs and resets on a new drive.

Each card fits its own route depths. For example, All Hitch at the 20 displays nine yards of depth. Faint horizontal marks show five-yard intervals. Double arrowheads indicate straight runs continuing beyond the diagram. The full routes remain visible on the field. The display order in `Core/PlayPicker.cs` includes all 51 plays and preserves the original 30 IDs.

Concept references include the [49ers Empty Base Flex](https://huddle.gg/26/playbooks/49ers-off/gun-empty-base-flex/), [Patriots Empty Base Flex](https://huddle.gg/26/playbooks/patriots-off/gun-empty-base-flex/), [Eagles Trips TE](https://huddle.gg/26/playbooks/eagles-off/gun-trips-te/) and [49ers Tight Slot Flip](https://huddle.gg/26/playbooks/49ers-off/gun-tight-slot-flip/) listings. Each play uses original five-receiver assignments with fixed breaks. For example, Hoss pairs outside hitches with two seams and a middle settle. Post Wheel sends the left slot up the sideline behind the wideout’s inside break.

Horizontal motion uses 1.06× yaw changes. A 45° turn moves the view 47.7°. Joystick and keyboard yaw rise from 104 to 110.24°/s at full input. Pitch, field of view, recentering and the 0.37 s throw window are unchanged.

## Field graphics

The stadium uses batched geometry, painted end zones, yard pointers, sideline hashes, pylons and light banks. The Gridiron shader adds turf grain, crowd sections and uniform lighting. The Daylight shader provides the sky. The team models share meshes for pads, helmets, gloves and articulated legs. Travel distance drives the stride and the ball spins in flight. High-contrast outlined route art is rebuilt at selection.

In Unity check both shaders after import, visibility of route art on consecutive plays, shadows and foot contact, and the ball during flight and possession. Profile scrolling, first play setup and sustained 60 fps on both device sizes. The Linux checks cover gestures, order, card scaling and simulation. Standalone HLSL syntax and reference-assembly C# builds cannot validate Unity rendering or device interaction.

## Movement and tuning

Movement uses yards and seconds. In Quick Play, selecting a play rolls separate movement settings for each receiver and defender. Speed varies by up to 6%, braking by 12%, lateral acceleration by 15%, recovery by 18% and reaction delay by 30%. Each profile lasts through the play. Previews use baseline routes. Tests can supply fixed profiles to Game.

- **Launch** uses the brief's 0, 30, 55, 73, 85, 93 and 100 percent samples at 0, .2, .4, .6, .8, 1 and 1.4 s. The integrated targets at 1 and 1.4 s are 4.40 and 7.33 yd. Acceleration resumes at the current speed. Braking is 18 yd/s². Lateral limits are 16 for receivers and 24 for defenders in yd/s². Steering reduces the target speed by the cosine of the turn angle with a 72% floor. A near reversal above 2.8 radians requires planting first.
- **Routes** top out at 7.60 yd/s. At 0/30/45/90/135/160–180 degrees retain 100/90/80/55/35/15 percent of attainable entry speed, subject to curvature. At 175 degrees and above, stop to reverse. Trim up to 1.15 yd or 45% of either adjacent leg for the arc. Brake backward from speed caps and stops, then apply acceleration forward with 1.10× recovery after a plant. Straight samples are at most .12 yd apart. Cubic interpolation provides both position and instantaneous velocity. Cards and ground art draw the same tangent points and sampled bends. Verticals run to the 108 cap, so cards scale to the available depth. Flats stop at x = ±24. Settled receivers turn to the QB at up to 12 rad/s.
- **Lead** searches the same plan without changing player state. The diagonal from the most backed-up QB to the far corner bounds flight time even for a lob. Every pass outruns the receiver, so the expanding ball radius crosses the path once. No reach-back penalty is possible with a centered target.
- **Man** tops out at 7.45 yd/s. Sprint, diagonal, shuffle and backpedal use 100%, 95%, 70% and 60%. Open at less than 2.35 yd of cushion and resume backpedal beyond 3.1. The hip turn scales the desired limit to 55% for .12 s. Shuffle enters beyond .85 yd of lateral offset and exits below .4. Cut delays at the route angles above are 0/.08/.12/.18/.22/.25 s. Project observed angular speed over .32 s while the bend develops, then use the actual angle. Elapsed time counts from first visible turn. Extrapolate the old read during that wait. Changing threats, breaking on nearby flight or gaining possession clears obsolete reads.
- **Leverage** shades Cover 0 matches .45 yd inside with a short robber and Cover 1 matches .40 outside with deep middle help. Zones run at 6.85 yd/s. Underneath defenders, including the robber, shade .70 yd short. Deep halves, thirds, quarters, Cover 1 middle and Tampa's middle drop protect their landmark and favor deeper threats. They aim 1.50 yd over the receiver plus .50 s of observed forward travel capped at 3.80 yd. Lateral aims stay in the assigned band. Ball breaks within seven yards use 7.50 yd/s. Defenders initially aim at the ball. From 8 to 23 yards of ball travel they gradually lead its current flight by up to 0.15 seconds, capped at the catch point. The trigger uses the actual ball position.
- **Possession** smoothly approaches 7.25 yd/s. Pursuit uses 8.60 yd/s and recalculates the first reachable constant-velocity intercept up to 1.50 s ahead. Aim directly at the runner if unreachable. Protect the outside by .35 yd when moving outward within three yards of the sideline. Clamp the intercept to the field. The 1.25 yd tackle radius and first-crossing rules are unchanged.

## Expanded playbook checks

Run `dotnet run --project checks -c Release` for all 51 plays, six coverages, five receivers and three passes. This exercises 4,590 scenarios and 22,950 frame-rate replays. The measurements below describe earlier builds. The checks include isolated automatic lead on double moves at the 20 and 99. Use `dotnet run --project checks -c Release -- --measure` for the expanded sweep or append `--classic` to isolate the original ten.

### Defensive balance

The target of roughly 56% uses the Classic sample from `67d33a0`. Visibility is forced on and each combination is tested at .25, .85, 1.65, 2.45, 4.55 and 4.63 seconds. These scripted throws include heavily covered targets and do not estimate a human completion rate.

| Sample | Prior catches | Current catches |
| --- | --- | --- |
| Classic | 3,466 / 5,400 (64.19%) | 3,034 / 5,400 (56.19%) |
| All 30 plays | 9,715 / 16,200 (59.97%) | 8,769 / 16,200 (54.13%) |

Faster matching and zone coverage alone left Classic near 61%. Leading the moving ball helps defenders arrive in the throwing lane without changing the contest radius, drop chance or throw timing. The effect is strongest on late throws. At 4.63 s Classic touchdowns fell from 129 to 62 per 900 throws. Across the six timings Classic interceptions rose from 964 to 1,203. Check late reads and turnover frequency in device playtesting. The two-play touchdown test now uses seed 11 because seed 3 loses on the first throw under the tighter coverage.

## Historical movement verification and measurements

Baseline was `f6ae04c`. Ran the following from the repository root on Linux with .NET SDK 8.0.428 on PATH and a writable temporary HOME. The first three passed before changes, at the phases 1–3 checkpoint and after phase 5. The fourth now includes the expanded playbook. The baseline used a temporary equivalent harness with the old waypoint time and speed.

```sh
dotnet run --project checks -c Release
python3 checks/project.py
git diff --check
dotnet run --project checks -c Release -- --measure
```

The suite retains the 900 seeded scenarios at 1.65 s and replays each at 30, 59, 60, 90 and 120 fps. All 4,500 matched outcome, spot, down and resolution time exactly within each build. The final suite also checks launch distance, cut severity, stops, clipped paths, reaction timing within one tick, possession, pursuit, mirrored Flood leverage and fractional-time lead within .01 yd for all three throws. The two-play win now uses seed 3 because seed 1 opens with a bat. The safety throw moved later for launch time. The sideline fixture uses a synthetic wide catch since stock flats now brake well inside the sideline. The Python check covers metadata, scene, profile, landscape, Input System and URP. A temporary C# 9 .NET Standard 2.1 project compiling Core and DriveChecks also passed with zero warnings or errors.

**Timing and separation** from the 20. Four Verticals #1 reached 5, 10 and 20 yd in .658, 1.316 and 2.632 s before, then 1.084, 1.751 and 3.067 s after. At 20 yd the nearest Cover 0 defender was 1.81 yd away before and .50 after. Deep throws still develop before the deadline, so receiver speed stayed unchanged. For breaks compare the old waypoint to the new arc midpoint. The three distances are to the nearest defender at the break, +.25 and +.50 s, sampled on the last completed tick. Old speed was 7.60 yd/s throughout.

| Play and receiver | Cover | Time before → after (s) | New speed (yd/s) | Old gaps (yd) | New gaps (yd) |
| --- | --- | --- | --- | --- | --- |
| Mesh #2 | 0 | .526 → 1.060 | 3.48 | .24 / .29 / .47 | 1.70 / 1.00 / .58 |
| Levels #3 | 0 | 1.316 → 1.858 | 4.18 | .82 / .56 / .75 | 1.47 / 1.11 / 1.19 |
| Dagger #3 | 0 | 1.579 → 2.121 | 4.18 | 1.03 / .66 / .84 | 1.36 / 1.24 / 1.04 |
| Slant–Flat #1 | 2 | .395 → .853 | 4.39 | .76 / .99 / 1.28 | 1.31 / 1.79 / 1.82 |
| Curl–Flat #1 | 0 | 1.316 → 1.898 | 2.84 | .82 / .27 / .00 | 1.57 / 2.17 / 2.03 |
| Curl–Flat #1 | 2 | 1.316 → 1.898 | 2.84 | 1.96 / .58 / .63 | 4.42 / 2.91 / 1.15 |

**Initial 0.37 s windup results before the defensive adjustment.** The latest legal press moves to 4.63 s after the snap. The five-second release tie still wins. With the shorter gesture window, the 1.65 s sample produced 628 catches, 9 drops, 139 bats and 124 interceptions, averaging 7.49 YAC. At 4.63 s the sample produced 440 catches including 140 touchdowns, matching the previous last legal press.

**Movement comparison at the original 0.45 s windup.** The historical pass sweep uses all ten plays × six shells × five receivers × three gestures at each press time. Each pair is baseline → final. Catches include touchdowns. YAC is mean signed change in spot from catch to resolution, capped at the goal line. Each play and receiver pairing had a catch somewhere in this sweep. Visibility is forced true, so human success and whether every window is usable still need playtesting.

| Press (s) | Drops | Bats | Picks | Catches | TD | YAC (yd) |
| --- | --- | --- | --- | --- | --- | --- |
| .25 | 11 → 11 | 110 → 100 | 59 → 62 | 720 → 727 | 0 → 0 | 4.61 → 5.99 |
| .85 | 10 → 12 | 166 → 111 | 115 → 92 | 609 → 685 | 0 → 0 | 7.16 → 5.65 |
| 1.65 | 8 → 11 | 181 → 133 | 109 → 125 | 602 → 631 | 3 → 0 | 10.16 → 7.85 |
| 2.45 | 11 → 6 | 164 → 178 | 162 → 185 | 563 → 531 | 33 → 0 | 10.98 → 8.38 |
| 4.55 | 4 → 7 | 294 → 195 | 359 → 258 | 243 → 440 | 40 → 140 | 9.38 → 10.46 |

**Tuning evidence.** At phases 1–3 the standard sample had 9 drops, 158 bats, 109 picks, 622 tackles and 2 touchdowns, averaging 13.22 YAC. A fixed three-yard aim left man defenders too deep after cuts. Shrinking the cushion with observed upfield motion brought them back into the play. On gradual turns, using only the instantaneous angle let the clock outrun the delay, prompting the angular-speed projection. Lowering receiver lateral acceleration from 24 to 16 allowed a lateral catch near the boundary to carry out of bounds.

At 4.55 s extended verticals can run beyond the old 42 yd endpoint. In an initial phases 4–5 trial with 6.85 man speed, deep defenders also chased shallow threats and 246 passes scored. Holding deep landmarks, prioritizing depth and trialing 7.20 man speed reduced that to 215. The final 7.10 with observed deep lead brought it to 140 while keeping short man windows. Mesh closes from 1.70 to .58 yd in half a second. Curl against Cover 0 closes to .42 yd by +1 s. Late verticals remain the main balance risk, especially multiple deep threats against two safeties.

**Pending locally** — Unity 6000.7.0f1 import, Editor checks and QB-camera inspection, iOS export, Xcode, signing and hardware were unavailable. Check both Flood directions, short cuts on the rescaled cards, actual button visibility, foot sliding during backpedal and plants, goal-line spacing, pursuit and the late vertical advantage. Profile 60 fps and allocations on iPhone and iPad using the checklist above. No device binary or Xcode project was generated.
