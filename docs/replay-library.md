# Live It game library

Choose Super Bowls, Conference Championships, Playoff Classics or Regular Season. Open a game and select a completion in game order. Plays returns to the current list and Games restores the previous scroll position.

The [game manifest](../tools/replay_games.csv) covers the original 30 games, six additions, 12 reserves, 15 more games for quarterback variety, seven conference championships and six Super Bowls. The seven low-coverage games are excluded. The [coverage table](replay-library.csv) compares actual imports with completed passes in nflverse. A play appears once even when both feeds cover it.

| Category | Games | Plays |
|---|---:|---:|
| Super Bowls | 6 | 246 |
| Conference Championships | 7 | 262 |
| Playoff Classics | 16 | 730 |
| Regular Season | 47 | 2,122 |
| Total | 76 | 3,360 |

## iPhone export

With iOS active, choose **Quarterback → Export iOS**. Open `Quarterback/Builds/iOS/Unity-iPhone.xcodeproj`. All games are included offline. Every iOS export reads the same project-level `Quarterback/ReplayLibrary` folder as the Editor. Unity checks the catalog before packaging and the export command checks the resulting Xcode project. A missing source library stops the export with an error. Each game loads on demand.

The Git repository contains a subset of the tracking packs as fallback resources. These are not a separate iPhone build. The full library lives outside Git and needs to be rebuilt or restored when moving to a new machine.

## Data boundaries

The app includes [StatsBomb](https://github.com/hudl/amf-open-data) tracking for private analysis. Keep the app and Xcode export private. The [public data agreement](https://github.com/hudl/amf-open-data/blob/main/LICENSE.pdf) restricts redistribution and commercial use. Other sources include the [tracking archive](https://archive.org/details/american-football-player-tracking-data), [NFL sample](https://github.com/nfl-football-ops/Big-Data-Bowl) and previous project clips.

## Tracking choices

Each row shows two independent labels. **Perfect Data** means all 22 players have samples throughout the retained portion with no detected missing frames. **Interpolated Data** means the importer filled at least one gap between observations. A player missing a shared frame or an interval longer than the feed cadence triggers this label. The archive normally varies between 100 and 300 ms. The NFL sample runs at 10 Hz and StatsBomb uses its declared frame rate. Routine resampling, interpolation to exact event times and visual smoothing do not count as missing frames.

**Full Play** means tracking reaches a recorded ending such as a tackle, score or out-of-bounds event. A touchdown at the catch can qualify. **Partial Play** means the ending is unconfirmed or one of the 22 players lost reliable tracking early. Even a partial play can include a run after the catch.

| Tracking quality | Full Play | Partial Play |
|---|---:|---:|
| Perfect Data | 2,157 | 661 |
| Interpolated Data | 277 | 265 |

The importer keeps 11 consistent IDs on each side and checks passer and receiver jerseys. It records the catch separately from the final frame, with samples every 100 ms and at event boundaries. The archive snap must match play-by-play within four seconds. Short gaps use linear interpolation between observed positions. A gap over 500 ms, or a gap over 300 ms implying more than 13 yards per second, stops playback at the last safe point. A failure before the catch disqualifies the clip. A source frame just beyond the whistle may bracket the final position, but playback stops at the whistle. For video tracking, the last frame within one frame interval of a recorded ending counts as complete.

For overlapping sources, the importer prefers a verified full play, then the longer post-catch window. Archive alternatives stay available for packaging. Original verified clips keep their full sequences and iconic descriptions.

Super Bowl LI has snap-relative player tracks but no matching StatsBomb events. Its 32 local clips are marked **Estimated timing**. The catch estimate uses one downfield crossing of the reported air-yard line. The release estimate uses distance from the moving passer and an assumed 22 yards per second. Neither timestamp is official. The deflected Edelman catch, ambiguous routes and incomplete tracks are excluded. All tracked player positions come from the feed.

## Rebuilding for local analysis

Use Python 3.10 or later and 7-Zip. Supply the following files in a local cache outside the repository.

- [nflverse play-by-play](https://github.com/nflverse/nflverse-data/releases/tag/pbp) as gzip CSV files named 2016.gz through 2023.gz
- Numbered .7z files from the manifest, with 7zz or 7z on PATH or Unity's macOS 7za installed
- NFL sample tracking for game 2017090700 as 2017.csv
- StatsBomb tracking JSON gzip files named as in the manifest under sb/ and event CSV files named sb/events2017.csv through sb/events2022.csv

Run `python3 tools/build_library.py /path/to/cache`. Archive windows are cached under play_windows_v2/ by game ID. Use a fresh cache after changing extraction rules. The ignored Quarterback/ReplayLibrary folder contains index.json, per-game clips and plays.csv with sources, exclusions, quality flags and catch and end times. Run `python3 tools/package_replays.py` to regenerate the bundled subset. Only the original clips, NFL sample and archive sources qualify for packaging.

Run `python3 -m unittest discover tools` and `python3 checks/project.py`. Set REPLAY_LIBRARY to the absolute local output path for `dotnet run --project checks/DriveChecks.csproj`. Run Unity in batch mode with `-executeMethod Quarterback.ReplayLibraryChecks.Run` to validate both catalogs with the Unity asset and JSON loaders.
