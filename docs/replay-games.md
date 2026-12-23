# Game coverage for Live It

These 19 games include the public 2017 sample and 18 archive captures selected for their existing tracking results, volume or playoff interest. The table ranks games by the share of completions that passed the replay checks. [Individual completions and exclusion reasons](replay-game-plays.csv) are listed separately.

| Game | Date | Round | Offensive snaps tracked | Completions tracked | Replay candidates | Away / home candidates | Q1 · Q2 · Q3 · Q4 · OT if played | Source |
|---|---|---|---:|---:|---:|---:|---|---|
| IND at SF | 2021-10-24 | Week 7 | 106/115 | 31/33 | 29/33 (88%) | 14 / 15 | 5 · 3 · 7 · 14 | 12.7z |
| LAC at NYJ | 2023-11-06 | Week 9 | 109/133 | 44/49 | 42/49 (86%) | 12 / 30 | 8 · 12 · 7 · 15 | 127.7z |
| BAL at JAX | 2023-12-17 | Week 15 | 111/130 | 33/39 | 33/39 (85%) | 13 / 20 | 8 · 13 · 7 · 5 | 149.7z |
| GB at LV | 2023-10-09 | Week 5 | 107/121 | 33/38 | 32/38 (84%) | 14 / 18 | 6 · 10 · 8 · 8 | 115.7z |
| DET at KC | 2023-09-07 | Week 1 | 113/132 | 38/43 | 36/43 (84%) | 18 / 18 | 7 · 15 · 9 · 5 | 99.7z |
| KC at LV | 2023-01-07 | Week 18 | 101/123 | 34/40 | 33/40 (82%) | 14 / 19 | 5 · 10 · 5 · 13 | 83.7z |
| LAC at LV | 2023-12-14 | Week 15 | 112/126 | 39/45 | 37/45 (82%) | 18 / 19 | 8 · 10 · 11 · 8 | 145.7z |
| KC at NE | 2017-09-07 | Week 1 | 128/139 | 44/44 | 36/44 (82%) | 23 / 13 | 13 · 10 · 4 · 9 | NFL sample |
| IND at BAL | 2021-10-11 | Week 5 | 102/137 | 50/62 | 49/62 (79%) | 19 / 30 | 8 · 10 · 9 · 16 · 6 | 8.7z |
| DAL at TB | 2023-01-16 | Wild Card | 127/151 | 47/60 | 46/60 (77%) | 18 / 28 | 8 · 12 · 12 · 14 | 91.7z |
| IND at MIN | 2022-12-17 | Week 15 | 128/166 | 40/53 | 40/53 (75%) | 16 / 24 | 6 · 7 · 5 · 14 · 8 | 74.7z |
| TB at ARI | 2022-12-25 | Week 16 | 128/152 | 44/57 | 43/57 (75%) | 26 / 17 | 5 · 12 · 6 · 15 · 5 | 80.7z |
| PIT at MIA | 2022-10-23 | Week 7 | 112/131 | 41/53 | 39/53 (74%) | 23 / 16 | 8 · 10 · 8 · 13 | 58.7z |
| TB at DET | 2024-01-21 | Divisional | 102/132 | 42/56 | 41/56 (73%) | 16 / 25 | 8 · 11 · 9 · 13 | 165.7z |
| SEA at DAL | 2023-11-30 | Week 13 | 121/144 | 42/52 | 38/52 (73%) | 15 / 23 | 11 · 10 · 7 · 10 | 139.7z |
| LAC at JAX | 2023-01-14 | Wild Card | 104/141 | 38/53 | 38/53 (72%) | 19 / 19 | 5 · 10 · 13 · 10 | 87.7z |
| PHI at TB | 2022-01-16 | Wild Card | 114/135 | 38/52 | 37/52 (71%) | 17 / 20 | 9 · 12 · 7 · 9 | 41.7z |
| BUF at KC | 2022-01-23 | Divisional | 92/137 | 42/60 | 42/60 (70%) | 22 / 20 | 10 · 10 · 7 · 11 · 4 | 46.7z |
| SF at KC | 2024-02-11 | Super Bowl LVIII | 108/150 | 39/58 | 38/58 (66%) | 14 / 24 | 8 · 5 · 9 · 8 · 8 | 169.7z |

## Reading the numbers

- The denominators come from [nflverse play-by-play](https://github.com/nflverse/nflverse-data/releases/tag/pbp). Offensive snaps include plays coded as passes, runs, kneels and spikes. Special teams, two-point plays classified separately and nullified plays are outside this comparison.
- The [NFL sample](https://github.com/nfl-football-ops/Big-Data-Bowl/tree/master/Data) uses play IDs and consecutive frames. The [archive captures](https://archive.org/details/american-football-player-tracking-data) use the [game index](https://docs.google.com/spreadsheets/d/1sfC0rqqiwRripWY1qXocJufn2gYDTLW31Nf6PaSr-ko/edit) and nearest snap within four seconds of the play-by-play timestamp. The 22-player check requires the same 11 IDs per side and valid field coordinates from snap through a recorded end event. Extra sideline IDs are ignored. Archive samples can be up to 300 ms apart. A touchdown catch can end a play.
- Replay candidates also need a forward throw and catch in order, matching throwing and receiving jerseys, and no recorded fumble or lateral. The archive check requires the passer to be a QB. This is a screen for potential imports. Flight timing, alignment, individual rendering and reuse rights still need review.
- Kansas City at New England has 44 tracked completions. Four shovel passes use a different throw tag, three lack an explicit catch tag and one includes a fumble. The other 36 pass the standard screen.
- In the CSV, missing means no matched snap, end means no recognized ending, unbracketed means a missing boundary, count or identity means incomplete or inconsistent players, gap means excessive time between samples, timing means missing or out-of-order throw or catch events, and roster means a passer or target mismatch. Only the first failed check is shown.
