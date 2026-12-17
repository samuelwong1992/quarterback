# Live It game library

Choose Super Bowls, Conference Championships, Playoff Classics or Regular Season. Open a game and select a completion in game order. Plays returns to the current list and Games restores the previous scroll position.

The [game manifest](../tools/replay_games.csv) covers the original 30 games, six additions, 12 reserves, 15 more games for quarterback variety, seven conference championships and six Super Bowls. The seven low-coverage games are excluded. The [coverage table](replay-library.csv) compares actual imports with completed passes in nflverse. A play appears once even when both feeds cover it.

| Category | Local games | Local plays | Bundled games | Bundled plays |
|---|---:|---:|---:|---:|
| Super Bowls | 6 | 246 | 2 | 89 |
| Conference Championships | 7 | 262 | 4 | 142 |
| Playoff Classics | 16 | 729 | 14 | 621 |
| Regular Season | 47 | 2,121 | 39 | 1,705 |
| Total | 76 | 3,358 | 59 | 2,557 |

## Data boundaries

The local research library includes [StatsBomb](https://github.com/statsbomb/amf-open-data) tracking. Keep it out of Git and builds. The [public data agreement](https://github.com/statsbomb/amf-open-data/blob/main/LICENSE.pdf) restricts redistribution and commercial use. The bundled library uses the [tracking archive](https://archive.org/details/american-football-player-tracking-data), [NFL sample](https://github.com/nfl-football-ops/Big-Data-Bowl) and previous project clips. Confirm rights before external release. A free download does not establish commercial rights.

The Editor checks the project-level ReplayLibrary folder. A player can read a separately supplied library from Application.persistentDataPath/ReplayLibrary. Without a local index, the browser loads the bundled index. Each game is loaded on demand.

## Tracking choices

The importer requires 11 stable IDs on each side, a matching passer and receiver, and coordinates bracketing the snap and catch. It samples at 100 ms plus the exact end. Gaps over 500 ms are rejected. For intervals over 300 ms the maximum implied speed is 13 yards per second. Positions between samples use linear interpolation. The source timestamp for archive snaps must be within four seconds of the play-by-play record. Existing matched clips retain their original timing, post-catch movement and iconic descriptions.

Super Bowl LI has snap-relative player tracks but no matching StatsBomb events. Its 32 local clips are marked **Estimated timing**. The catch estimate uses one downfield crossing of the reported air-yard line. The release estimate uses distance from the moving passer and an assumed 22 yards per second. Neither timestamp is official. The deflected Edelman catch, ambiguous routes and incomplete tracks are excluded. All tracked player positions come from the feed.

## Rebuilding for local analysis

Use Python 3.10 or later and 7-Zip. Supply the following files in a local cache outside the repository.

- [nflverse play-by-play](https://github.com/nflverse/nflverse-data/releases/tag/pbp) as gzip CSV files named 2016.gz through 2023.gz
- Numbered .7z files from the manifest, with 7zz or 7z on PATH or Unity's macOS 7za installed
- NFL sample tracking for game 2017090700 as 2017.csv
- StatsBomb tracking JSON gzip files named as in the manifest under sb/ and event CSV files named sb/events2017.csv through sb/events2022.csv

Run `python3 tools/build_library.py /path/to/cache`. Archive windows are cached under catch/ by game ID. Use a fresh cache after changing extraction rules. The ignored Quarterback/ReplayLibrary folder contains index.json, per-game clips and plays.csv with source and exclusions. Run `python3 tools/package_replays.py` to regenerate the bundled subset. Only the original clips, NFL sample and archive sources qualify for packaging.

Run `python3 -m unittest discover tools` and `python3 checks/project.py`. Set REPLAY_LIBRARY to the absolute local output path for `dotnet run --project checks/DriveChecks.csproj`. Run Unity in batch mode with `-executeMethod Quarterback.ReplayLibraryChecks.Run` to validate both catalogs with the Unity asset and JSON loaders.
