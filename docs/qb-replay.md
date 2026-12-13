# QB Replay

Open **QB Replay** on the playbook. Select a play and press **Snap**. Dragging the timeline pauses the play. Two ticks mark the release and reception. Look around with motion, the joystick or arrow keys, even while paused. **Library → Playbook** returns to the same drive. The five included clips are fictional practice plays.

The camera follows the quarterback at a fixed 1.92 yards above the field. It does not estimate gaze. The other 21 actors reuse the drive's procedural models. Positions interpolate linearly in source time. Limbs, facing, blocking posture and the ball's parabolic flight are illustrative. Only completed passes are supported. The camera is the QB, so there is no separate QB body in the view.

## Data evaluation

[Source article](https://www.neilball.org/p/free-nfl-player-tracking-data-for-172-games-including-two-super-bowls) · [Archive listing](https://archive.org/details/american-football-player-tracking-data) · [Competition data](https://www.kaggle.com/competitions/nfl-big-data-bowl-2025/data)

The community archive lists no explicit reuse licence. No raw archive or NFL animation clips are packaged in the app. Verify reuse rights before distributing data. Kaggle's competition listing returned HTTP 401 here. The CSV adapter has synthetic test coverage only.

### Archive results

All 169 downloaded files matched the SHA-1 hashes published by the archive. The scanner detected snaps in 169 distinct game IDs. Captures 134 and 156 had no detected snaps. The [per-capture counts](replay-coverage.csv) include overlapping captures. The totals here remove duplicate game/snap pairs.

| Detected sample | Total | Max gap 300 ms | Max gap 200 ms | Max gap 100 ms |
|---|---:|---:|---:|---:|
| All snaps | 23,805 | 15,367 (64.55%) | 1,413 (5.94%) | 2 |
| Forward passes | 11,611 | 8,040 (69.24%) | 661 (5.69%) | 1 |

At 300 ms the first failures were player count (4,596), missing terminal event (2,944), sampling gap (883), identity (10) or missing boundary frames (5). Treat these as screening results. A 300 ms tolerance is unsuitable for claiming uninterrupted 10 Hz coverage.

### LA at Tampa Bay, 23 January 2022

[Field diagram](replay-sample.svg) · [15 research candidates](replay-candidates.csv)

Capture 45 includes the 44-yard completion. The earliest snap tag is 23:22:08.290 UTC. The flight record starts 2.523 s later and ends at 5.383 s. The tackle is at 6.555 s. All 39 bracketing snapshots contain the same 11 players on each team. The maximum interval is 300 ms. The diagram shows the nearest actual samples. The shortlist ranks passes by flight duration and requires a single QB, one flight, and throw and catch tags within 500 ms of its endpoints. It does not establish a receiver ID or distribution rights.

### Coverage methodology

The denominator is detected snap clusters. Missing stretches of a broadcast can omit entire plays. These percentages cannot establish coverage of the full NFL schedule or even of every snap in the selected games.

* Read the original archive JSON layout, preserving game IDs. Index frame offsets by UTC millisecond. If a timestamp repeats, use its last record. The source's nested play ID repeats, so the local key is game ID and earliest snap timestamp.
* Cluster repeated ball_snap events within three seconds of the first tag. Search up to 25 seconds, stopping before another snap. Flag passing plays using pass_forward. Use the first recognized terminal event such as tackle, out of bounds, touchdown or incomplete pass. This approximates the whistle. A catch alone is insufficient. Sacks without an explicit ending fail.
* Include the last frame at or before the snap through the first frame at or after the ending. Require the same 11 unique IDs per side throughout, numeric yard coordinates within a three-yard boundary margin, and no adjacent interval over 300 ms. The tolerance allows irregular sampling and may hide a missing sample. Report stricter thresholds separately. No gap filling precedes validation.
* Count duplicate game/snap pairs once across captures, preferring complete observations. Failures show the first failed check. Completeness here measures tracking coverage. Editorial selection still needs manual verification of game context, target, direction and timing.
* The 2025 CSV adapter requires grouped game/play rows, timestamps, consecutive frame IDs and intervals of at most 110 ms. It ignores the football row. Run it separately from the archive audit.

## Reproduction

Use Python 3.11+, 7-Zip and a temporary directory outside the Unity project. Keep a few GB free for one expanded capture. Use fresh output directories for new audits. Each existing result file is skipped for resumption.

```sh
python tools/archive_audit.py /data/captures/*.7z --out /tmp/archive-report
python tools/summarize.py /tmp/archive-report /tmp/coverage.csv
7z x -so /data/captures/45.7z > /tmp/45.json
python tools/sample_report.py /tmp/45.json /tmp/sample-results
python tools/shortlist.py /tmp/45.json > /tmp/candidates.csv
python tools/bowl_audit.py /data/bowl/tracking_week_*.csv --out /tmp/bowl-report
python tools/summarize.py /tmp/bowl-report
python -B tools/test_tracking.py
python checks/project.py
dotnet run --project checks
```

The sample analysis JSON includes the raw bracketing timestamps relative to the snap, including a small negative offset. It is separate from the playable clip format.

## Importing a supplied clip

Use `python tools/import_clip.py input.json Quarterback/Assets/Drive/Resources/Replays/MyClip.json`. Let Unity import the JSON and retain its generated metadata. Only import material cleared for the intended use.

* Supply game_id, play_id, a short title and context, direction (left or right along the field's long axis), receiver_id, release, caught and end in seconds from the snap.
* Set slot_ids to 22 unique string IDs ordered QB, five eligible receivers, five blockers, four front defenders and seven other defenders. Use the same IDs in every frame.
* Each entry in frames contains a timestamp and a players array. Each player has player_id, x and y. Use a 120 by 53⅓ yard field including end zones. Samples must run from exactly zero to end. The converter rotates leftward plays 180 degrees and centers the lateral axis.
* The Unity format stores times, stable ids and one flat xy array with 44 floats per frame. The first axis is rightward and the second advances toward the opponent's goal, from the offense's goal at zero. Files are discovered under Resources/Replays when the library opens. A duplicate gameId/playId or invalid clip is skipped.
* Regenerate the practice files with `python tools/practice.py`. Verify device motion, recentering, touch scrubbing, slow playback, background pause and return to the playbook in Unity and on landscape iOS hardware.
