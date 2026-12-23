# Quarterback career

## First game

Choose **Career** and one of three slots. Tap the name to type it, cycle the number between 1 and 19 and choose a throwing hand. Compare the six passing styles by tapping their names. The eight bars show your starting ratings. Pick either 7v7 or 11v11. The choice stays with the save.

Choose any club and review its receivers, defensive backs and line ratings. **All Teams** returns to the list. **Sign & Start** makes you the starter and opens the home screen. Tap **Play Game** to begin a ten-minute fixture.

The game clock starts on the first snap of regulation and each overtime period. The quarterback drops back automatically and stays planted. There is one difficulty and no injuries. Play every offensive possession yourself. Opponent drives appear as a fast play-by-play feed. The league calculates the other clubs' results when you finish a game.

## Between games

| Tab | What to do |
| --- | --- |
| Home | Check the weekly goal and last result. Scout the next opponent’s coverage, pass rush and defensive backs. The report includes your head-to-head record and playoff results. |
| My QB | Spend points on individual skills. The highlighted price buys one level immediately. |
| Team | Review receiver age, traits, ratings and chemistry. Open News & Contract. |
| Games | Tap a week for all matchups or final scores. Browse the playoffs and your game log. The visitor appears first. |
| League | Start in your own conference, then page through both playoff races, division standings and the league MVP rankings. |
| Stats | Switch between regular season, current playoffs and lifetime passing totals. |
| Legacy | Review seasons, the trophy room, news and all-time legacy rankings. Retirement requires confirmation and preserves the slot for viewing. |

Throw power affects pass velocity. Short, medium and deep accuracy control placement under 10 yards, from 10 to under 20 and at 20 or more. Pressure can increase the miss distance in the final 1.25 seconds before a sack. The pressure rating limits that increase. Catchable passes can still be contested or dropped. Release speed affects the tap, double-tap and hold window. Touch improves the arc of touch passes. Awareness reveals man or zone at 75 and the specific coverage at 85. Throwing hand sets the release side.

Each completion adds one chemistry with the receiver, up to six per game and 99 overall. Chemistry reduces placement error. Every 100 XP gives one upgrade point. A completed game gives 50 XP, a win 100, each passing TD 25 and every 50 passing yards 10. Meeting the displayed goal gives 50. With ten or more attempts, 70% completions earns 40 and avoiding interceptions earns 30. A playoff win adds 150, an MVP award adds 750 and a championship adds 500. Level costs increase from 1 to 12 points. Ratings cap at 99.

## Season rules

Each career has its own saved seed for league results. Each team plays 17 games over 18 weeks, including six division games and a bye. The eight divisions rotate matchups each year. Previous division finish determines same-place opponents. The first season uses roster order as the starting order. The game advances through byes automatically.

The four division winners lead each conference, followed by three wild cards. Ties count as half a win. Seeding uses win percentage, two-way head-to-head, division record for same-division groups, conference record, point differential, points scored and a stable team index. The first seed receives a bye. The next round pairs the highest remaining seed with the lowest. Tied playoff games continue in two-minute periods until someone leads. Regular-season games can end in ties.

Game logs include postseason games. Standings and MVP calculations stop at the end of the regular season. The MVP ranking weighs passing yards, touchdowns, picks, wins and passer rating. The legacy score gives 1,000 per title, 500 per MVP, 10 per win, one per passing TD and one per 100 passing yards.

Your first contract lasts one year. When it expires, re-sign or choose any club through **Free Agency**. A one-year flexible deal preserves your options. A two-year discount improves protection and receiver grades. The highest-paying deal lasts two years and reduces those grades. Earnings are credited at season end. You can retire at any time from the career hub.

Choose one of three incoming receivers each offseason. Compare the player’s age class, trait, speed, acceleration and agility. Burners run faster, technicians cut harder, possession receivers drop fewer passes and runners gain speed after the catch. Red-zone and clutch players accelerate faster near the goal line and late in the game.

Every offseason one receiving role and one defensive back role move between clubs and ratings vary. Returning receivers keep their chemistry. Changing clubs starts a new set of receiver totals. Your own skills and career totals persist. There is no age limit or automatic retirement for the quarterback. Supporting players develop, age and eventually give way to rookies.

Weekly passing honors rank yardage plus 60 per touchdown and minus 50 per interception. Season production determines the offensive award, two All-Pro spots and a rookie honor for a first-year top-eight finish. A championship win with more passing touchdowns than interceptions earns finals MVP. The Hall of Fame requires three titles, three league MVPs or 6,500 legacy points. The legacy table compares your career against cumulative quarterback results for each club. New tracking starts when you load an older save. Earlier contracts, news and rivalry results are unavailable.

## Saves and checks

Version 2 saves live in Unity's persistent data directory as qb-career-1.json through qb-career-3.json. Completed games, upgrades, team decisions and retirement save immediately. Each file keeps its prior generation as a backup. The loader checks schedule and stat references before accepting a save and attempts recovery from an interrupted write or backup if necessary. An unfinished game has no checkpoint. **Quit Game** pauses the clock. Choose **Keep Playing** to return to the playbook or **Leave Game** to discard the unfinished game and return to the hub. A replacement career takes effect when you sign.

On first use, an existing Career1 save imports the team and lifetime totals into the first slot. The old eight-game schedule cannot supply league-wide results, so a fresh 17-game schedule starts in the same season number, or the following season for a completed save. The original preference remains intact.

Run these checks from the repository root.

- `dotnet run --project checks -c Release` runs the play matrix, live QB profiles and 32-team season checks.
- `dotnet run --project checks -c Release -- --career` plays full 7v7 and 11v11 games with scripted inputs and exercises 1,000 seasons with synthetic fixture results and field-based JSON round trips.
- `python checks/project.py` checks Unity metadata, scenes and asset settings.

On device, check the name keypad and team grid on a narrow screen. Test both formats, home and away uniforms, changing a skill, quitting and relaunching an unfinished game, completing a playoff tie and reloading a saved result. Confirm Unity's JSON serializer preserves all three slots across launches.
