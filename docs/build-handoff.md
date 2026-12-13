# First playable drive: cloud-agent handoff

Status: working implementation specification. Read [game-vision.md](game-vision.md) first for the approved product decisions. The concrete values below are starting implementation choices for the prototype, not claims about real NFL player performance. Tune them for readability and fairness while preserving the approved vision. If this document conflicts with an approved product decision in the vision, follow the vision and report the conflict.

## Deliverable

Build an offline, single-player Unity game in `Quarterback/` for landscape iPhone and iPad. A player can start a drive at their own 20, repeatedly select passing plays, read and play against randomly chosen coverage, and win with a touchdown or lose on an interception, safety, or turnover on downs. Include Play Again. Use readable placeholder 3D figures, field markings, and a ball; no tutorial, audio, account, online service, or polished assets are required. Android is a future possibility, not a release target.

Use the repository's Unity version and existing Universal Render Pipeline and Input System. Keep gameplay logic separate from device input and presentation where practical. Commit source assets and `.meta` files, project settings and package manifests; do not commit generated Unity caches or Xcode builds. Do not require paid assets or services. Use original visual assets.

## Field and drive

Use a 100-yard field with 10-yard end zones and recognizable yard markings, sidelines, line of scrimmage and pre-snap first-down marker. Represent field position consistently; 1 Unity unit per yard is a convenient starting point. Begin on the offense's 20, first and 10. A new series requires 10 yards or the goal line, whichever comes first. On each play, spot the ball at the end of the run; a first down resets the down and distance. Incompletions and bat-downs consume a down with no gain. Sacks consume a down with no loss. Fourth-down failure, including sack or an incomplete or short completion, loses. A safety loses; crossing the opponent's goal line with possession wins. No game clock, penalties, field goals, punts, or defensive possession are needed. Show the outcome clearly before restarting or returning to play selection.

## State and interface

Implement explicit menu, play selection, pre-snap, live play, pass flight, play resolution, and drive result states. The menu offers Quick Play for drives, Live It for first-person replays and Play Game for five-minute team matches. The result screen offers Play Again and Menu. Show 30 named play cards in a scrollable three-column list with original top-down route diagrams. Diagrams and ground route art must derive from the same assignments as receiver movement. At pre-snap show down and distance, field position, first-down marker, numbered receiver indicators, and route art. Hide down/distance, field position, first-down marker, and route art at the snap; during the play show receiver indicators and the five-second countdown, plus required interaction controls. Provide a snap control and recenter control; place receiver controls 1–2 lower left and 3–5 lower right. Avoid overlapping controls and respect landscape safe areas on iPhone and iPad.

The quarterback is stationary; the camera stays in the quarterback's position throughout, including after a catch. Receiver numbers over their heads match their buttons. A button lights and is enabled when the receiver’s torso projects inside the safe viewport, even when another player crosses the sightline. An enabled initial press commits to that receiver even if they later leave view. Make the target and outcome legible.

## Input and throwing

Support motion-based window-like camera look: turning left/right rotates the view approximately one-to-one, and tilting up/down moves the view vertically. Recenter makes the current orientation face downfield. Support selectable joystick look, including in the Editor and as a fallback when motion is unavailable; default joystick position above the left receiver buttons and offer a right-side option. Preserve simultaneous look and throwing touches. Account for landscape orientation and avoid camera jumps when recentering or changing modes. Verify actual sensor behavior on hardware; Editor simulation is not proof of device behavior.

At the snap start a five-second clock. On a valid receiver-button press, lock the target and start a 0.37-second throwing motion. At release time: a first press held continuously is a bullet; if released then pressed a second time within the window it is a touch pass, regardless of whether the second press is held at release; otherwise it is a lob. A second press must be on the same target. If the clock expires before release, resolve a sack; a press is not an exemption. Lock out unrelated receiver selections during the motion. Treat release and clock expiry at exactly the same instant consistently and document the boundary.

Automatically lead the moving receiver. Make lobs high and slow, bullets low and fast, and touch passes intermediate. Check the ball's trajectory against defenders, including ball height when crossing them. Defender proximity and appropriate throw choice influence interceptions, bat-downs and catches; open receivers should catch reliably, with only rare random drops. Use modest, tunable randomness and seeded tests where applicable. After a catch, the receiver automatically runs toward the end zone until tackled, out of bounds or scoring; defenders pursue. Keep the ball, result, and player movement understandable from the QB's view.

## Proposed route assignments

These prototype assignments implement the owner's approved concepts; adjust coordinates to preserve the concept, field boundaries and five-second timing. Receiver numbers are stable from left to right at alignment: 1 wide left, 2 left slot, 3 inside right, 4 right slot, 5 wide right. Center is stationary on the line, with the quarterback behind. All depths below are yards beyond the line of scrimmage. Routes terminate or settle in bounds and adapt near the goal line. Slant, drag, dig, post and corner directions are relative to the initial alignment.

| Play | 1 | 2 | 3 | 4 | 5 |
| --- | --- | --- | --- | --- | --- |
| Mesh | Go | Shallow cross right at 4 | Shallow cross left at 5 | Corner right at 10 | Flat right |
| Four Verticals | Go | Seam | Shallow outlet left | Seam | Go |
| Flood Right | Go | Deep cross right at 12 | Flat right | Out right at 10 | Go |
| Flood Left | Go | Out left at 10 | Flat left | Deep cross left at 12 | Go |
| Smash | Hitch at 5 | Corner left at 10 | Drag right at 5 | Seam | Go |
| Slant–Flat | Slant inside at 3 | Flat left | Hitch at 6 | Slant inside at 3 | Flat right |
| Curl–Flat | Curl at 10 | Flat left | Hitch at 6 | Flat right | Curl at 10 |
| Stick | Go | Out left at 5 | Stick/settle at 6 | Flat right | Go |
| Levels | Go | Shallow cross right at 4 | Dig left at 10 | Dig left at 6 | Go |
| Dagger | Go | Seam | Dig left at 12 | Flat right | Go |

Define shared route primitives and concrete waypoint distances in project data; use the same data for movement and both route displays. Ensure receiver 3's intended direction is explicit in the data. No official team playbook, logos, or copyrighted game art are needed. Concept references: [NFL passing concepts](https://static.www.nfl.com/image/upload/league/xwpfbjs30lspyrub9mdv.pdf), [passing concepts reference](https://openplayfootball.com/learn/passing-concepts).

## Defense

Exactly seven defenders: one stays engaged with the center, using simple placeholder trench animation or movement; six cover. There is no rusher. Randomly select one of the six approved coverages per play. Use the assignments and recognizable pre-snap shells in [game-vision.md](game-vision.md). Give zone defenders actual spatial responsibilities and the ability to react to receivers and the ball; man defenders track their assigned receiver. Adapt zone positions to the field and goal line. Cover 2 and Tampa 2 should start in similar two-high shells but diverge after the snap. In Cover 0, five match receivers and the sixth plays an underneath robber; in Cover 1, five match and one protects deep middle. The scheme must affect coverage behavior, not just labels or starting positions.

## Verification and handoff

Add focused automated tests for drive rules, especially first downs, end-zone and sideline results, interceptions, fourth-down failure, and zero-yard sacks; throw gesture classification and the release/clock boundary; and consistent play data. Exercise all 30 plays and six coverages in the Editor where available. Verify the project compiles and use available Unity test/build tooling; record exact commands and results. If the cloud environment lacks Unity, Xcode, signing credentials, or a physical device, do not claim those checks passed.

Provide a local runbook for opening the project, choosing the iOS build profile, generating the Xcode project, setting bundle identifier and signing team, and building to iPhone/iPad. Include a physical-device checklist for motion axes, recentering, touch gestures and multitouch, landscape safe areas, frame rate/readability, and an end-to-end drive. Document any remaining gaps or assumptions and how to reproduce failures. Do not commit signing credentials or generated Xcode output.
