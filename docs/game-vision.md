# Quarterback: game vision

Status: discovery in progress. This document records the owner's vision, not a complete build specification. Open questions must be resolved before treating it as a handoff for an autonomous build.

## Concept

A casual, arcade-style iOS game in which the player experiences American football through the eyes of a quarterback. The player holds a phone in landscape orientation in front of them and rotates their body to look around, using the phone as a viewport into the 3D game world. Device motion, including the gyroscope and accelerometer, drives the view.

Turning left or right changes the view by roughly the same amount; tilting the phone up or down looks up or down. A recenter control makes the current phone position face straight downfield, supporting seated or standing play. Calibration details and fallback controls are still open.

The game takes strong inspiration from Madden's football and pre-snap play presentation, adapted to a first-person perspective. Quick Play is one offensive drive. Play Game is a ten-minute team match.

## Teams and drive

- Select 7v7 or 11v11 from the main menu. Both formats have a quarterback, five eligible receivers and six coverage defenders. Each side has one lineman in 7v7 or five in 11v11.
- The objective is to advance 80 yards down the field using NFL-style downs and first downs. A touchdown wins the drive. An interception or failure to convert on fourth down loses the game, including an incomplete pass or a catch tackled short of the first-down marker.
- An incomplete pass, including a drop or bat-down, consumes a down and leaves the ball at the previous line of scrimmage. A sack consumes a down with no yardage loss; a fourth-down sack loses the drive. Receivers can catch behind the line and lose yards; a safety in their own end zone ends the drive as a loss.
- Quick Play has no game clock, penalties, field goals, or punts. The five-second sack clock applies in 7v7.
- Receivers run routes and defenders play defense. In seven-on-seven play one defender engages the center while six defenders cover. In 11v11, five pass rushers work against five blockers. The first rusher to reach the quarterback sets the sack deadline.

## Play Game

The roster in `Core/Teams.cs` gives each of the 32 parody teams five all-time receivers or tight ends and five defensive backs. The QB, center, sixth coverage player and defender over the center complete the seven-on-seven formations. Team selection changes names, uniforms, speed, acceleration, agility and line strength.

A touchdown scores six with a default automatic extra point or a playable two-point attempt. A field goal can be attempted on any down from any field position. Punts are available on fourth down. See [game management](first-drive.md#play-game). Opponent possessions advance play by play over four to eight seconds of playback. Each play consumes game time and the opponent needs enough time to finish a play. A user snap in progress at zero finishes before the final score. Equal scores stand as a tie.

[Career](career.md) lets you create a stationary pocket passer, select your club and play every scheduled game. Each 17-game regular season includes one bye. Seven teams per conference qualify. Postseason ties go to overtime. Only the player decides when to retire. Quitting an unfinished game leaves the fixture at kickoff.

## Play loop

1. Select an offensive play from a playbook of 51 passing plays in one scrollable list with short, medium and deep reads in each row using a Madden-inspired play selection screen. Full games weight six defensive coverages according to opponent tendencies and recent targets.
2. Players line up. The defense aligns as it would in the selected coverage. Before the snap, look around to read the defense; illuminated route art on the ground shows the receivers' intended routes. Route art disappears at the snap.
3. Choose when to snap the ball.
4. Look around for an open receiver while routes and defensive coverage develop.
5. Select a receiver to throw before the sack deadline. If time expires before a throw, the quarterback is sacked. Full games apply a six-yard loss with a safety at the goal line. After a catch, the receiver automatically turns toward the end zone and runs until tackled, out of bounds, or scoring; the view stays at the quarterback.
6. Apply the play result and continue the drive or end it in a win or loss.
7. At the end of the drive, offer a restart.

The quarterback drops back three yards over 1.15 seconds after the snap and stops at release. The first milestone is a simple playable game; basic colored 3D figures and a clearly marked field are sufficient if the players, routes, and ball are easy to distinguish. Polished assets can come later.

## Screens and HUD

- The main menu offers Quick Play for an 80-yard drive, Live It for first-person replays, Play Game for team matches and Career for season play. The drive summary shows passing and yardage stats with Play Again and Menu controls.
- The initial version is offline and single-player, with no account or login. No tutorial or audio is required initially; both can be added later.
- Support landscape layouts on both iPhone and iPad. Android is a potential future platform, not a first-version deliverable; avoid unnecessary platform lock-in.
- Before the snap, show down and distance, field position, a first-down marker on the field, and receiver indicators, alongside the route art and necessary controls.
- During the play, show only the receiver indicators and countdown to sack as gameplay information, alongside the controls needed to play. Hide the pre-snap down, distance, field position, first-down marker, and route art.
- Use one fixed difficulty for the first version.

## Fallback look controls

Players can select motion or an on-screen joystick-like look control, including on devices with motion sensors. The joystick is also the fallback when motion is unavailable and supports testing in the Unity Editor. Place it above the receiver buttons on the left by default, with an option to move it to the right. Precise activation and layout behavior remain to be specified.

## Passing controls

- Five receiver buttons: 1 and 2 at bottom left, 3, 4, and 5 at bottom right.
- Each receiver has a visible number above their head matching their button.
- A receiver’s button lights up when their torso is inside the safe viewport, even through traffic. Offscreen targets are disabled.
- A throw releases 0.37 seconds after the initial press of a receiver button. If the first press is held continuously for the entire window, it is a bullet. If the first press is released and the button is pressed a second time during the window, it is a touch pass, even if the second press is still held at release. If the first press is released and there is no second press in the window, it is a lob. If the sack clock reaches zero before the ball is released, the quarterback is sacked instead. Other input edge cases remain to be specified.
- Throw type determines ball speed and trajectory arc. Catch, interception, and bat-down outcomes depend on defender proximity and whether the selected throw is appropriate. When the ball passes over a defender, its height factors into whether that defender can intercept or bat it down. Exact calculations and balancing remain open.
- Use a small amount of randomness. Open NFL-level receivers should rarely drop catchable passes; coverage and throw choice should matter more than random drops.
- Aim automatically leads the selected moving receiver. The player's skill is reading the field and choosing the receiver and throw, not manually aiming.
- A valid initial press commits the throw to that receiver even if they leave the viewport during the 0.37-second throwing motion; the sack clock still applies until release.

## Football research: candidates, not final playbook

The 51-play list includes the 10 original passing plays: Mesh, Four Verticals, Flood Right, Flood Left, Smash, Slant–Flat, Curl–Flat, Stick, Levels, and Dagger. Each has five receiver routes. The play-card diagram and on-field art use the same assignments. Cards scale to each play and indicate longer runs with double arrowheads. See the [NFL passing concepts guide](https://static.www.nfl.com/image/upload/league/xwpfbjs30lspyrub9mdv.pdf) and [route and concept descriptions](https://thelatethirds.com/football-room/understanding-football-speech/).

The approved initial set has six coverages, each adapted to the game's six coverage defenders (the seventh is engaged with the center):

| Coverage | Proposed assignments | Pre-snap look |
| --- | --- | --- |
| Cover 0 man | Five defenders match receivers; one plays an underneath robber zone. No deep safety. | Defenders near receivers, with no deep safety. |
| Cover 1 man | Five defenders match receivers; one guards the deep middle. | One deep safety and five defenders near receivers. |
| Cover 2 zone | Two deep halves; four underneath zones. | Two deep safeties and four underneath defenders. |
| Tampa 2 | Two deep halves; one defender drops into the deep middle; three play underneath zones. | Two deep safeties and four underneath defenders; the middle defender drops after the snap. |
| Cover 3 zone | Three deep thirds; three underneath zones. | One deep middle safety, with outside defenders positioned to drop into deep thirds. |
| Cover 4 zone | Four deep quarters; two underneath zones. | Four defenders aligned deep, with two underneath. |

These are simplified game adaptations, not complete 11-player assignments. In particular, Cover 0 here uses a free underneath defender because there are six coverage defenders and five receivers. Cover 2 and Tampa 2 share a two-high look but differ after the snap. Sources: [football coverage diagrams](https://proplayvision.com/football-coverage-diagrams.html), [7-on-7 coverage diagrams](https://truemethodflag.com/playbook/defensive-coverages), and [Tampa 2 assignments](https://440fb.com/learn/coverages/tampa-2).

Madden's pre-play presentation includes play art and receiver indicators; see [EA's game manual](https://eaassets-a.akamaihd.net/eahelp/manuals/madden-nfl-25-manuals_Microsoft%20XBOX360.pdf). Its play-selection presentation uses labeled play diagrams in boxes; see the [Madden NFL 98 manual](https://www.videogamemanual.com/snes/Madden%20NFL%2098%20%28USA%29.pdf). The approved approach uses named play cards with top-down diagrams of all five routes, inspired by Madden but with original visuals. Exact layout remains to be designed.

## Open decisions

- Exact first playable milestone and acceptance criteria.
- Remaining NFL edge cases and explicit win/loss presentation.
- Detailed catch, bat-down, interception, and pass outcome calculations.
- Exact offensive playbook and implementation details for the six coverages.
- Motion calibration, recentering, accessibility, and fallback control details.
- UI layout, any progression beyond restarting, and target device requirements.
- Cloud-agent build, test, and acceptance criteria.

## Cloud handoff expectations

Deliver a Unity project and whatever configuration and instructions are needed to build and run on a physical device, including generating the iOS Xcode project and configuring signing. The cloud agent should run automated tests where possible and provide a clear local device-validation checklist when it cannot access Unity's graphical editor or a physical device. It must report checks it could not run rather than claim they passed.
