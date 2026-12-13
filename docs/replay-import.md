# Selected QB replays

Imported 45 of 56 picks. The game lists each clip by its selector number. The [In game view](replay-selector.html#in-game) uses the same order.

The [NFL 2017 sample](https://github.com/nfl-football-ops/Big-Data-Bowl/tree/master/Data) uses 100 ms frames and pass and catch tags. For the [community archive](https://archive.org/details/american-football-player-tracking-data), the source column identifies the capture. Matches use the [nflverse](https://github.com/nflverse/nflverse-data/releases/tag/pbp) play time, teams and jerseys. The JSON uses the game ID and play-by-play play ID.

Each imported play retains 11 consistent IDs on each side through the first terminal event, including touchdown catches. Extra sideline IDs are ignored. Source intervals are at most 300 ms. Only the snap and end positions are interpolated between bracketing samples during conversion. Archive flight timestamps drive the throw. For #94 the catch tag marks possession after the deflection. The game draws one illustrative arc and does not reproduce the deflection.

## Not imported

| Pick | Play | Source | Reason |
|---|---|---|---|
| #2 | Justin Herbert → J. Palmer | 39.7z | Tracking stops before the throw. No catch or end event. |
| #15 | Josh Allen → G. Davis | 46.7z | A 7.1 s gap spans the snap and touchdown. |
| #28 | Kenny Pickett → N. Harris | 81.7z | One Steelers player disappears just before the touchdown tag. |
| #52 | Matthew Stafford → P. Nacua | 161.7z | Two Detroit players disappear before the touchdown. |
| #54 | C.J. Stroud → B. Jordan | 159.7z | Four player tracks are incomplete during the run after the catch. |
| #55 | Tua Tagovailoa → T. Hill | 160.7z | Three player tracks are incomplete before the touchdown. |
| #65 | Jake Browning → T. Higgins | 146.7z | Two player tracks are incomplete near the sideline. |
| #133 | Jalen Hurts → D. Smith | 93.7z | No player snapshots in the play window. |
| #198 | Trevor Lawrence → Z. Jones | 92.7z | A Chiefs player is missing from the sample bracketing the out-of-bounds tag. |
| #251 | Lamar Jackson → N. Agholor | 167.7z | A Chiefs player disappears just before the out-of-bounds tag. |
| #262 | Brock Purdy → G. Kittle | 95.7z | A 49ers player disappears before the catch. |

## Imported

| Pick | Play | Date | Source | Play ID | Frames | Duration |
|---|---|---|---|---|---:|---:|
| #1 | Patrick Mahomes → T. Kelce | 2022-01-23 | 46.7z | 4120 | 31 | 5.003 s |
| #4 | Jalen Hurts → A. Brown | 2023-02-12 | 98.7z | 995 | 44 | 7.237 s |
| #5 | Drew Lock → J. Smith-Njigba | 2023-12-18 | 150.7z | 3997 | 29 | 4.827 s |
| #6 | Josh Allen → G. Davis | 2022-01-23 | 46.7z | 3626 | 30 | 4.878 s |
| #7 | Baker Mayfield → V. Jefferson | 2022-12-08 | 70.7z | 3782 | 27 | 4.705 s |
| #8 | Joe Burrow → J. Chase | 2023-01-29 | 97.7z | 3141 | 46 | 7.819 s |
| #11 | Lamar Jackson → Z. Flowers | 2024-01-28 | 167.7z | 588 | 58 | 10.067 s |
| #12 | Trevor Lawrence → Z. Jones | 2023-01-14 | 87.7z | 3194 | 36 | 6.147 s |
| #13 | Josh Allen → G. Davis | 2022-01-23 | 46.7z | 2638 | 52 | 9.056 s |
| #17 | Patrick Mahomes → T. Kelce | 2022-01-23 | 46.7z | 4427 | 25 | 4.161 s |
| #24 | Tom Brady → R. White | 2022-12-05 | 69.7z | 4092 | 34 | 5.355 s |
| #25 | Tom Brady → C. Brate | 2023-01-16 | 91.7z | 4128 | 25 | 3.992 s |
| #27 | Aaron Rodgers → D. Adams | 2021-09-26 | 2.7z | 4284 | 31 | 5.181 s |
| #29 | Lamar Jackson → M. Brown | 2021-10-11 | 8.7z | 4401 | 21 | 3.457 s |
| #32 | Kirk Cousins → D. Cook | 2022-12-17 | 74.7z | 4464 | 73 | 12.815 s |
| #40 | Brock Purdy → J. Jennings | 2024-02-11 | 169.7z | 3203 | 32 | 5.555 s |
| #45 | Joe Burrow → T. Higgins | 2023-01-29 | 97.7z | 2350 | 27 | 4.285 s |
| #47 | Brock Purdy → G. Kittle | 2024-01-20 | 164.7z | 1252 | 37 | 6.148 s |
| #51 | Jared Goff → S. LaPorta | 2024-01-14 | 161.7z | 1332 | 24 | 3.993 s |
| #53 | Jordan Love → L. Musgrave | 2024-01-14 | 161.7z | 3235 | 54 | 9.110 s |
| #60 | Aaron Rodgers → A. Jones | 2022-01-22 | 44.7z | 1703 | 71 | 12.615 s |
| #64 | Kirk Cousins → J. Addison | 2023-10-23 | 121.7z | 1790 | 54 | 9.437 s |
| #71 | Geno Smith → D. Metcalf | 2023-11-30 | 139.7z | 501 | 55 | 9.641 s |
| #94 | Brock Purdy → B. Aiyuk | 2024-01-28 | 168.7z | 2740 | 49 | 8.257 s |
| #107 | Tom Brady → M. Evans | 2022-10-27 | 60.7z | 3015 | 50 | 8.337 s |
| #185 | Tom Brady → R. Gronkowski | 2021-11-22 | 23.7z | 1418 | 53 | 9.151 s |
| #319 | Joe Burrow → J. Chase | 2023-01-22 | 94.7z | 182 | 41 | 7.127 s |
| #338 | Tom Brady → M. Evans | 2022-01-16 | 41.7z | 2844 | 41 | 7.382 s |
| #365 | Justin Fields → D. Moore | 2023-10-05 | 113.7z | 3918 | 53 | 9.693 s |
| #430 | Baker Mayfield → M. Evans | 2024-01-21 | 165.7z | 3932 | 23 | 3.822 s |
| #438 | Lamar Jackson → I. Likely | 2024-01-20 | 163.7z | 2937 | 30 | 5.164 s |
| #459 | Cooper Rush → A. Cooper | 2021-10-31 | 15.7z | 4225 | 21 | 3.516 s |
| #477 | Ben Roethlisberger → J. Washington | 2022-01-16 | 43.7z | 3664 | 25 | 4.052 s |
| #524 | Jared Goff → J. Reynolds | 2024-01-21 | 165.7z | 1044 | 24 | 3.952 s |
| #827 | Tom Brady → B. Cooks | 2017-09-07 | NFL 2017 | 160 | 50 | 4.900 s |
| #837 | Tom Brady → D. Amendola | 2017-09-07 | NFL 2017 | 1025 | 63 | 6.200 s |
| #840 | Tom Brady → R. Gronkowski | 2017-09-07 | NFL 2017 | 1464 | 67 | 6.600 s |
| #852 | Tom Brady → D. Amendola | 2017-09-07 | NFL 2017 | 3081 | 67 | 6.600 s |
| #853 | Alex Smith → K. Hunt | 2017-09-07 | NFL 2017 | 3725 | 116 | 11.500 s |
| #855 | Tom Brady → C. Hogan | 2017-09-07 | NFL 2017 | 3800 | 43 | 4.200 s |
| #873 | Patrick Mahomes → T. Kelce | 2023-02-12 | 98.7z | 751 | 37 | 6.111 s |
| #888 | Jalen Hurts → D. Goedert | 2023-02-12 | 98.7z | 2553 | 34 | 5.522 s |
| #898 | Brock Purdy → B. Aiyuk | 2024-02-11 | 169.7z | 286 | 30 | 5.113 s |
| #902 | Brock Purdy → R. McCloud | 2024-02-11 | 169.7z | 783 | 41 | 6.828 s |
| #916 | Patrick Mahomes → J. Watson | 2024-02-11 | 169.7z | 3396 | 35 | 5.730 s |
