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

4. Set Game view to landscape and press Play. Try 4:3 and a wide phone aspect. Click **Start Drive**, then a play. Use arrow keys while clicking, or drag the joystick. The top left control switches between motion and joystick when a sensor is available. In joystick mode tap Left or Right to move the pad. Recenter faces downfield.
5. Blue is offense, red is defense. Read the colored routes, blue line of scrimmage and yellow line to gain. Look toward a wideout to bring their number into view. Tap **Snap**. Tap a lit number once for a lob, double tap the same number for touch or hold for a bullet. Try Four Verticals, look left and follow #1 as he goes deep. Release must happen by five seconds. Keep looking around after release to follow the catch and run. Select **Next Play** or **Drive Result**, then **Play Again** after a win or loss.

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

- [ ] Cold-launch offline on a phone and tablet. Check both landscape directions, notch, rounded corners and home indicator. All ten cards, controls and text should fit. No pink geometry, missing players or Console exceptions.
- [ ] Hold naturally, recenter, turn about 45 degrees each way and tilt up and down. Verify direction, approximate one-to-one motion, drift, stable horizon, rotation between landscape sides, resume from background and switching modes without a jump. Test seated and standing.
- [ ] Test pressing a receiver immediately after Snap, left and right pad placement, fallback without a sensor, dragging while throwing with a second finger, tap, double tap, hold, sliding off a held button, and pressing another number during windup. Turn away after committing. The original target stays locked. A very late press should produce a sack.
- [ ] Check that route lines and arrowheads stay attached to the starts and cuts inside each card at both phone and tablet resolutions. Compare each play card to ground art and movement. Check six shells, including two-high versus Tampa's middle drop. For reproducible inspection temporarily pass a specific Coverage enum to game.Select in DriveController.Press, then revert that change. Check numbers against buttons, occlusion, marker and route removal at snap, ball readability, pursuit and the stationary camera.
- [ ] Finish a touchdown drive, lose on downs by waiting four times, check an interception and restart at first and ten on the 20. Try a short catch on fourth. Inspect goal-line routes and sideline spots. Safety logic has a synthetic backed-up test because starting at the 20 makes it hard to reach in normal play.
- [ ] Profile a full drive and repeated restarts on both devices. The target is 60 fps. Check input delay, heat, allocation spikes and readable distant receivers. Record model, OS, orientation, build revision, play, coverage if known, down/spot, receiver, clock at press, gesture, expected and actual result and attach logs or a screen recording for failures.

## Prototype decisions

- One yard per unit. The QB camera represents the seventh offensive player, six yards behind center. The trench pair stays engaged and cannot contest passes. Routes use absolute lateral positions and depths relative to the line, settle at the last waypoint and cap at eight yards into the end zone. Flats angle back two yards. Cards, ground art and movement share the same routes at the current spot, including goal-line adjustments. Downs use fractional spots with distance displayed rounded up.
- Motion uses the Input System's screen-compensated fused attitude relative to a calibration sample. Roll is suppressed and pitch limited to 75 degrees. Switching modes preserves heading. Selecting another play recenters. Joystick is the default without an enabled attitude sensor. A missing or invalid attitude stream triggers joystick fallback after a one-second startup grace period. If the stream recovers, tap the mode button to restore motion.
- A receiver's upper torso must project into the safe viewport. A narrow line-of-sight check approximates blocks by the moving trench pair and all six coverage defenders. It ignores other receivers and partial limb overlaps. Only live presses initiate throws. Each touch is tracked independently. Lifting the first finger counts as release regardless of position. A second press on the locked target still counts offscreen. At exactly 0.45 seconds the gesture closes before new input. Release at exactly five seconds wins the tie. The controller processes queued touch transitions using Input System timestamps before advancing to the frame boundary. Initial eligibility uses the last displayed receiver buttons. The sack clock continues through backgrounding.
- The simulation runs at 120 ticks per second and splits ticks at release, sack or arrival. Input timestamps remain independent of display frames. Passes solve travel time along the actual route at 18/25/35 yards per second for lob/touch/bullet, with progressively lower parabolic arcs. Each defender gets one attempt at closest reachable approach below 2.8 yards. Tight low passes risk interception. Wider or higher contact favors a bat. Uncontested drop chance is 1.5%. Tune in Core/Game.cs. The runner retains momentum briefly while turning upfield. First possession at or beyond either goal line resolves immediately.
- Coverage is uniform random per selection. Zone players react within lateral bands and depth ranges. All six break toward nearby flight and pursue after a catch. This is a fixed-difficulty approximation. Gameplay balance, sensor feel and visual clarity need playtesting.

## Cloud verification

Tested changes on top of `2e88226` on Linux. From the repository root, run with .NET 8 and Python 3

```sh
dotnet run --project checks -c Release
python3 checks/project.py
git diff --check
```

All three passed. The cloud .NET command used `HOME=/tmp/qbhome /tmp/net/dotnet run --project checks -c Release` with SDK 8.0.428. The suite covers rules, timestamped tap and hold sequences, release ties, height, waypoints, occlusion by each coverage defender, shared goal-line routes, deep assignments, Tampa 2 rotation, win/loss/restart and sideline and safety scenarios. The 900 seeded passes (10 plays × 6 shells × 5 targets × 3 gestures at one press time) yielded 8 drops, 181 bats, 109 interceptions, 599 tackles and 3 touchdowns. Each scenario was also replayed at simulated 30, 59, 60, 90 and 120 fps. All 4,500 replays matched the baseline outcome, down, spot and resolution time. These checks exercise the simulation with visibility supplied as true. They do not measure player success rates. The Python check inspects source metadata, scene references, profile, orientation and package versions.

For an additional compatibility check, a temporary .NET Standard 2.1 project referenced UnityEngine.Modules 2021.3.33 from NuGet and compiled Input System 1.14.2 source from the Unity registry. Commands were `cd /tmp/ref && HOME=/tmp/qbhome /tmp/net/dotnet build Input.csproj` followed by `HOME=/tmp/qbhome /tmp/net/dotnet build /tmp/ref/Drive.csproj --no-restore` for the Drive C# files. The runtime check passed with zero warnings or errors. Temporary references were outside the repository. The actual project retains Unity 6000.7.0f1, Input System 6.7.0 and URP 17.7.0.

**Pending locally** — Unity import and compilation with the pinned packages, Editor-only menu, iOS plist callback and Play Mode, shader and scene rendering, IL2CPP stripping and iOS export, Xcode signing/build/install and all physical checks above. No device binary or Xcode project was generated in the cloud.
