using System.Linq;
using System;
using System.Numerics;

namespace Quarterback
{
    public static class DriveChecks
    {
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
        }

        static void LinePlay()
        {
            var positions = new Vector2[2];
            for (int frame=0; frame<=1200; frame++)
            {
                float time = frame/120f;
                for (int i=0; i<positions.Length; i++)
                {
                    Vector2 pos = Pocket.At(i==1,time);
                    Check(pos.Y > 2 && pos.Y < 8,"pocket depth");
                    if (frame>0) Check(Vector2.Distance(pos,positions[i]) < .06f,"continuous line movement");
                    for (int j=0; j<i; j++)
                        Check(Vector2.Distance(pos,positions[j]) > .85f,"line spacing");
                    positions[i] = pos;
                }
            }
            Check(Pocket.At(false,0) == new Vector2(0,6),"center at line of scrimmage");
            Check(Pocket.At(false,1).Y < 6,"center steps back");
        }

        static void FranchiseChecks()
        {
            Check(PlayPicker.Count == 51,"expanded playbook");
            var game = new Game(123) { Eleven = true };
            game.PlayNow();
            game.Select(50);
            game.Snap();
            Check(game.QB.Y == 17,"shotgun depth");
            game.Advance(.6);
            Check(game.QB.Y < 17 && game.QB.Y > 14 && game.Ball == game.QB,"moving pocket");
            game.Advance(.7);
            Check(game.QB.Y == 14 && game.Throw.Limit == game.Rush.Contact,"drop set");
            game.Advance(8);
            Check(game.Time == game.Rush.Contact && game.Drive.Last == Outcome.Sack,"line sack");
            var weak = new PassRush(new Random(10),66,99);
            var strong = new PassRush(new Random(10),99,66);
            Check(strong.Contact > weak.Contact,"protection changes sack time");
            foreach (Protection plan in Enum.GetValues(typeof(Protection)))
            {
                weak.Set(plan);
                Check(Vector2.Distance(weak.At(weak.FirstLane,true,weak.Contact),new Vector2(0,-5.2f))<.001f,
                    "first rusher reaches quarterback under "+plan);
            }
            game.Continue();
            game.Select(30);
            game.Snap();
            game.Advance(game.Rush.Contact-Gesture.Windup-.02);
            game.Throw.Press(0,1,game.Time,true);
            game.Advance(.4);
            Check(game.State == Phase.Flight,"throw beats sack");

            var wide=new Game(12);
            wide.ChooseTeams();
            wide.StartMatch(Team.All[0],Team.All[1]);
            wide.Match.Conditions=Weather.Wind;
            wide.Match.Wind=24;
            wide.Select(1,Coverage.Three);
            wide.Snap();
            wide.Advance(2);
            wide.Throw.Press(0,1,wide.Time,true);
            wide.Throw.Lift(1);
            wide.AdvanceTo(wide.Throw.Release);
            Check(wide.WidePass,"wind carries throw beyond catch guidance");
            wide.Advance(10);
            Check(wide.PlayOutcome==Outcome.OffTarget,"untouched wide pass");
            wide.Continue();
            wide.Select(1);
            Check(!wide.WidePass && wide.PlayOutcome==null,"clear previous miss");

            for (int style=0; style<Career.Styles.Length; style++)
            {
                var player=new Career { LeftHanded=style%2==0 };
                player.SetStyle(style);
                player.Sign(style);
                for (int kind=0; kind<3; kind++)
                {
                    var session=new Game(782+kind) { Eleven=kind!=0 };
                    session.ChooseTeams();
                    session.StartMatch(Team.All[style],Team.All[player.Opponent],player);
                    session.Select(7,Coverage.One);
                    Check(session.Throw.Delay==player.Windup,"release profile");
                    Check(player.Skills.Length==7,"seven QB ratings");
                    session.Snap();
                    session.Advance(1.2);
                    session.Throw.Press(2,1,session.Time,true);
                    if (kind!=2) session.Throw.Lift(1);
                    if (kind==1) session.Throw.Press(2,2,session.Time+.1,true);
                    session.AdvanceTo(session.Throw.Release);
                    Check((int)session.Kind==kind && session.State==Phase.Flight,"career gesture");
                    session.Advance(25);
                    Check(session.State==Phase.Resolution && session.QB.Y==14,"stationary after drop");
                    Check(session.Match.Receptions.Sum()==session.Drive.Completions,"catch accounting");
                    Check(player.Games==0 && player.Total.Attempts==0,"no in-game progress");
                }
            }

            for (int seed=0; seed<32; seed++)
            {
                var career = new Career { Style=seed%6, Season=seed+1 };
                career.Sign(seed);
                var league=career.League;
                Check(league.Schedule.Count==272,"regular fixtures");
                for (int team=0; team<32; team++)
                {
                    var games=league.Schedule.Where(f=>f.Has(team)).ToArray();
                    Check(games.Length==17 && games.Select(f=>f.Week).Distinct().Count()==17,"unique weeks");
                    Check(games.Select(f=>f.Other(team)).Distinct().Count()==14,"opponent rotation");
                    Check(games.Count(f=>f.Host==team) is 8 or 9,"home balance");
                    Check(games.Count(f=>League.Division(f.Other(team))==League.Division(team))==6,"division series");
                }
                while (!career.Finished)
                {
                    var fixture=new Game(seed);
                    fixture.ChooseTeams();
                    fixture.StartMatch(Team.All[seed],Team.All[career.Opponent],career);
                    var m=fixture.Match;
                    fixture.TickMatch(Match.Duration);
                    Check(!career.Record(m) && m.Remaining==Match.Duration,"no idle XP");
                    fixture.Select(0);
                    fixture.TickMatch(Match.Duration);
                    Check(m.Remaining==Match.Duration,"opening read untimed");
                    fixture.Snap();
                    if (league.Week>18)
                    {
                        fixture.TickMatch(Match.Duration);
                        Check(!career.Record(m),"zero clock still has live snap");
                        fixture.Advance(6);
                        Check(m.Overtime==1 && fixture.State==Phase.Playbook,"playoff overtime");
                        fixture.Select(0);
                        fixture.Snap();
                    }
                    if (seed%2==0) m.Touchdowns=6;
                    else m.AwayTouchdowns=4;
                    m.Yards=220;
                    m.Receptions[0]=4;
                    fixture.TickMatch(Match.Duration);
                    fixture.Advance(6);
                    Check(career.Record(m) && !career.Record(m),"record once");
                    Check(career.Games<=21,"bounded playoffs");
                }
                Check(league.Schedule.Count==285 && league.Schedule.All(f=>f.Played),"complete postseason");
                Check(league.Seeds.Count(x=>x!=0)==14 && league.Table.All(t=>t.Played==17),"playoff field");
                Check(career.Titles==(seed%2==0 ? 1 : 0) && career.History.Count==1,"championship");
                Check(career.Total.Yards==career.Games*220 && career.RecordRow.Pass.Yards==3740,"stat split");
                int old=career.Skills[4];
                Check(career.Upgrade(4) && career.Skills[4]==old+1,"upgrade");
                Check(career.Series.Where(x=>x!=null).Sum(x=>x.Wins+x.Ties+x.Losses)==career.Games &&
                    career.Stories.Count==32 && career.Earnings==5 && career.Years==0,"career office");
                Check(career.Offer(seed,0)<career.Offer(seed,2),"contract terms");
                string incoming=Team.ForSeason((seed+1)%32,career.Season+1).Offense[seed%5];
                career.Accept(seed,0,1);
                Check(career.Club(seed).Offense[seed%5]==incoming &&
                    Enumerable.Range(0,32).SelectMany(i=>career.Club(i).Offense).Distinct().Count()==160,"recruit exchange");
                Check(career.Years==2 && career.Investment==8,"contract accepted");
                Check(career.Season==seed+2 && career.GameLog.Count==0 && (career.Chemistry[0]>0)==(seed%5!=0),"offseason");
            }

            for (int seed=0; seed<100; seed++)
            {
                var fixture = new Game(seed);
                fixture.ChooseTeams();
                fixture.StartMatch(Team.All[seed%32],Team.All[(seed+1)%32]);
                fixture.TickMatch(Match.Duration-(seed+1));
                fixture.Drive.Resolve(Outcome.Tackle,70);
                for (int i=0;i<3;i++) fixture.Drive.Resolve(Outcome.Drop);
                fixture.Kick();
                var match=fixture.Match;
                double time = match.Remaining;
                for (int tick=0; tick<81 && match.Watching; tick++)
                {
                    fixture.TickMatch(.1);
                    Check(match.Remaining <= time && match.Remaining >= 0,"clock monotonic");
                    time = match.Remaining;
                }
                Check(!match.Watching && match.Playback >= 4 && match.Playback <= 8,"playback length");
                if (seed < 4) Check(match.AwayScore == 0 && time == 0,"no instant score");
            }
        }

        static void Matches()
        {
            var late = new Game(42);
            late.ChooseTeams();
            late.StartMatch(Team.All[0],Team.All[1]);
            late.Drive.Resolve(Outcome.Tackle,80);
            late.Drive.Resolve(Outcome.Drop);
            late.TickMatch(Match.Duration-5);
            Check(late.Drive.Down==2 && late.Match.Remaining==5 && late.CanKick,"second down with five seconds left");
            late.Kick();
            Check(late.Match.Kicked && late.BetweenDrives && !late.CanKick,"second down kick ends drive");

            var codes = new System.Collections.Generic.HashSet<string>();
            var players = new System.Collections.Generic.HashSet<string>();
            Check(Team.All.Length == 32,"league size");
            foreach (Team team in Team.All)
            {
                Check(codes.Add(team.Code) && team.Name.Length > 0,"team identity");
                foreach (string color in new[]{team.Primary,team.Trim})
                    Check(color.Length == 6 && Convert.ToInt32(color,16) >= 0,"team palette");
                Check(team.Offense.Length == 5 && team.Defense.Length == 5,"lineup size");
                foreach (string name in team.Offense)
                    Check((name.StartsWith("WR ") || name.StartsWith("TE ")) && players.Add(name),"receiver "+name);
                foreach (string name in team.Defense)
                    Check((name.StartsWith("CB ") || name.StartsWith("S ")) && players.Add(name),"defender "+name);
            }
            Team home = Team.All[21], away = Team.All[3];
            var game = new Game(123);
            game.PlayNow();
            Series quick = game.Drive;
            game.Home();
            game.ChooseTeams();
            game.StartMatch(home,away);
            Check(game.Match.Remaining == Match.Duration && game.Drive != quick,"new match");
            Check(game.CanKick && !game.CanPunt,"first down outside former field goal range");
            game.Punt();
            Check(game.State == Phase.Playbook,"early punt rejected");
            game.Kick();
            Check(game.Match.Kicked && game.BetweenDrives,"long field goal attempt");
            game.TickMatch(8);
            game.Continue();
            game.Home();
            Check(game.Drive == quick && game.Match == null,"restore quick drive");

            game.ChooseTeams();
            game.StartMatch(home,away);
            game.Drive.Resolve(Outcome.Tackle,70);
            for (int i=0; i<3; i++)
            {
                Check(game.CanKick && !game.CanPunt,"field goal on early down");
                game.Drive.Resolve(Outcome.Drop);
            }
            Check(game.CanKick && game.CanPunt,"fourth down kick options");
            game.TickMatch(Match.Duration-1);
            game.Kick();
            game.Kick();
            Check(game.Match.Score == (game.Match.Missed ? 0 : 3) && game.BetweenDrives && game.Match.Drives == 1,"single automatic kick");
            game.TickMatch(Match.Duration);
            Check(game.State == Phase.Result && game.Match.AwayScore == 0 && game.Match.Plays == 4 && game.Match.Yards == 50,"no double count at final");
            game.StartMatch(home,away);
            Check(game.Match.Score == 0 && game.Match.Remaining == Match.Duration,"rematch");
            game.Drive.Resolve(Outcome.Tackle,33);
            game.Select(1);
            game.Snap();
            game.TickMatch(Match.Duration-.1);
            Check(game.State == Phase.Live,"time remains");
            game.TickMatch(1);
            Check(game.State == Phase.Live && game.Match.Remaining == 0,"finish the snap at zero");
            game.Advance(10);
            game.TickMatch(1);
            Check(game.Match.Plays == 2 && game.Match.Sacks == 1,"count final sack once");
            Check(game.State == Phase.Result && game.Match.Result == "TIE" && game.Match.Yards == 13,"final partial drive");
            game.Home();
            Check(game.Drive == quick,"preserve quick across rematch");

            game.ChooseTeams();
            game.StartMatch(home,away);
            game.Select(1);
            game.TickMatch(Match.Duration);
            game.Snap();
            Check(game.State == Phase.Result && game.Match.Plays == 0,"no snap after zero");

            game = new Game(4);
            game.ChooseTeams();
            game.StartMatch(home,away);
            game.Drive.Resolve(Outcome.Tackle,99);
            game.Select(1);
            game.Snap();
            game.Throw.Press(0,1,0,true);
            game.Advance(.4);
            Check(game.State == Phase.Flight,"pass in flight");
            game.TickMatch(Match.Duration);
            game.Advance(10);
            Check(game.State == Phase.Result && game.Match.Score == 7 && game.Match.Plays == 2 &&
                game.Match.AwayScore == 0 && game.Match.AwayPicks == 0,"final touchdown without reply");

            bool intercepted = false;
            for (int seed=0; seed<300 && !intercepted; seed++)
            {
                game = new Game(seed);
                game.ChooseTeams();
                game.StartMatch(home,away);
                for (int down=1; down<=4; down++)
                {
                    game.Select(0);
                    game.Snap();
                    game.Advance(6);
                    if (down < 4) game.Continue();
                }
                Match m = game.Match;
                Check(game.BetweenDrives && m.Safeties==1 && m.Sacks == 4 && m.Drives == 1,"downs trigger one reply");
                game.Continue();
                Check(m.Watching && game.BetweenDrives,"no skipping playback");
                game.TickMatch(8);
                Check(!m.Watching && m.Remaining < Match.Duration && m.Visible > 0,"timed reply");
                Check(m.AwayScore == 2+(m.LastReply == Reply.Touchdown ? 7 : m.LastReply == Reply.FieldGoal ? 3 : 0),"safety plus reply");
                intercepted = m.LastReply == Reply.Interception;
                game.Continue();
                Check(game.Drive.Down == 1 && game.Drive.Spot == m.NextSpot &&
                    (intercepted ? m.AwayPicks == 1 && m.NextSpot >= 1 && m.NextSpot <= 99 : m.NextSpot > 0),"next possession");
            }
            Check(intercepted,"simulated takeaway");

            game = new Game(4);
            game.ChooseTeams();
            game.StartMatch(home,away);
            game.Drive.Resolve(Outcome.Tackle,99);
            game.Select(1);
            game.Snap();
            game.Throw.Press(0,1,0,true);
            game.Advance(10);
            Check(game.Match.Score == 7 && game.Match.Touchdowns == 1 && game.BetweenDrives,"automatic seven");
            game.TickMatch(8);
            game.Continue();
            game.Match.Timeout();
            game.Select(1); game.Snap(); game.TickMatch(Match.Duration); game.Advance(6);
            Check(game.Match.Plays == 3 && game.Match.Yards == 80 && game.Match.Drives == 1,"aggregate across possessions");
            Check(game.Match.Result == (game.Match.AwayScore == 7 ? "TIE" : "VICTORY"),"winner");
        }

        static void Rules()
        {
            var corner = new Vector2(Game.Side - .01f, 99.98f);
            Check(Game.LimitRun(corner,corner + new Vector2(.04f,.03f)).Y < 100, "sideline first");
            Check(Game.LimitRun(corner,corner + new Vector2(.015f,.05f)).Y > 100, "goal first");
            Series s = new Series();
            Check(s.Spot == 20 && s.Down == 1 && s.Marker == 30, "start");
            s.Resolve(Outcome.Sack);
            Check(s.Spot == 20 && s.Down == 2, "zero yard sack");
            s.Resolve(Outcome.Sideline, 17);
            Check(s.Marker == 30 && s.Spot == 17 && s.Down == 3, "loss");
            s.Resolve(Outcome.Tackle, 30);
            Check(s.Down == 1 && s.Marker == 40, "conversion");
            s.Resolve(Outcome.Sideline, 96);
            Check(s.Marker == 100 && s.Down == 1, "goal to go");
            s.Resolve(Outcome.Tackle, 100);
            Check(s.Last == Outcome.Touchdown && s.Over, "score");
            foreach (var failure in new[]{ Outcome.Drop, Outcome.Batted, Outcome.Sack, Outcome.Tackle, Outcome.Sideline })
            {
                s = new Series();
                for (int i = 0; i < 3; i++) s.Resolve(Outcome.Drop);
                Check(!s.Over && s.Down == 4, "fourth");
                s.Resolve(failure, 29.99f);
                Check(s.Over && s.Marker == 30, "downs " + failure);
            }
            s = new Series();
            s.Resolve(Outcome.Tackle, 0);
            Check(s.Over && s.Last == Outcome.Safety, "safety");
            s = new Series();
            s.Resolve(Outcome.Interception);
            Check(s.Over, "pick");
        }

        static void Throws()
        {
            var g = new Gesture();
            g.Press(1, 7, 0, false);
            Check(g.Target == -1, "hidden");
            g.Press(1, 7, 0, true);
            g.Lift(8);
            Check(g.Type == Pass.Bullet, "continuous hold");
            Check(g.Release == .37, "370 ms windup");
            g.Lift(7);
            g.Press(2, 8, .1, true);
            Check(g.Type == Pass.Lob && g.Target == 1, "locked lob");
            g.Press(1, 8, .369, false);
            Check(g.Type == Pass.Touch, "second held offscreen");
            g.Lift(8);
            Check(g.Type == Pass.Touch, "second lifted");
            foreach (double time in new[]{4.629, 4.63, 4.631})
            {
                var game = new Game(1);
                game.Start();
                game.Select(1);
                game.Snap();
                game.Advance(time);
                game.Throw.Press(0, 0, time, true);
                game.Advance(5.001 - time);
                Check(time <= 4.63 ? game.State == Phase.Flight :
                    game.State == Phase.Resolution && game.Drive.Last == Outcome.Sack, "deadline " + time);
            }
            Vector2 target = new Vector2(0,36);
            Vector2 shortBall = new Vector2(0,7);
            Check(Game.ProjectFlight(Vector2.Zero,shortBall,target,2) == shortBall, "short pass stays direct");
            Check(Math.Abs(Game.ProjectFlight(Vector2.Zero,new Vector2(0,24),target,2).Y-26.7f) < .001f,
                "read developing flight");
            Check(Game.ProjectFlight(Vector2.Zero,new Vector2(0,35),target,2) == target,
                "no lead past catch");
            Check(Game.Contest(.1f, 3, 0) == null && Game.Contest(.1f, 2, 0) == Outcome.Interception &&
                Game.Contest(.1f, 2.6f, 0) == Outcome.Batted, "height");
        }

        static void Drives()
        {
            var stats = new Series();
            stats.Resolve(Outcome.Sack);
            stats.Resolve(Outcome.Drop);
            stats.Resolve(Outcome.Tackle,32,18);
            stats.Resolve(Outcome.Sideline,40,38);
            Check(stats.Plays == 4 && stats.Attempts == 3 && stats.Completions == 2 &&
                stats.Sacks == 1 && stats.Longest == 12, "pass and play counts");
            Check(stats.TotalYards == 20 && stats.YardsPerPlay == 5 && stats.AirYards == 4 &&
                stats.AverageAir == 2 && stats.Yac == 16 && stats.AverageYac == 8, "drive yardage split");
            stats.Resolve(Outcome.Tackle,105,103);
            Check(stats.TotalYards == 80 && stats.AirYards == 64 && stats.Yac == 16, "end zone cap");
            stats = new Series();
            stats.Resolve(Outcome.Interception);
            Check(stats.Attempts == 1 && stats.Completions == 0 && stats.AverageYac == 0 &&
                stats.AverageAir == 0, "interception counts as attempt");

            var game = new Game(11, Movement.Receiver, Movement.Coverage);
            Check(game.State == Phase.Menu, "menu");
            game.LiveIt();
            Check(game.State == Phase.LiveIt && game.Drive == null, "direct replay entry");
            game.Home();
            game.PlayNow();
            Check(game.State == Phase.Playbook && game.CanResume, "direct drive entry");
            for (int i = 0; i < 2; i++)
            {
                game.Select(1);
                game.Snap();
                game.Advance(3.95 - Gesture.Windup);
                game.Throw.Press(0, 1, game.Time, true);
                game.Advance(22);
                Check(game.State == Phase.Resolution, "play result");
                game.Continue();
            }
            Check(game.State == Phase.Result && game.Drive.Last == Outcome.Touchdown, "winning drive");
            Check(game.Drive.Plays == 2 && game.Drive.Completions == 2 &&
                Math.Abs(game.Drive.TotalYards-80) < .001f && game.Drive.AirYards > 0,
                "winning drive stats");
            game.Home();
            Check(!game.CanResume, "completed drive cannot resume");
            game.PlayNow();
            Check(game.State == Phase.Playbook && game.Drive.Spot == 20 && game.Drive.Down == 1, "restart");
            for (int i = 0; i < 4; i++)
            {
                game.Select(0);
                game.Snap();
                game.Advance(5);
                Check(game.Drive.Last == Outcome.Sack && game.Drive.Spot == 20, "sack clock");
                game.Continue();
                if (i == 0)
                {
                    game.Home();
                    game.LiveIt();
                    Check(game.State == Phase.LiveIt, "switch via menu");
                    game.Home();
                    game.PlayNow();
                    Check(game.State == Phase.Playbook && game.Drive.Down == 2, "resume after replay");
                }
            }
            Check(game.State == Phase.Result, "losing drive");
            Check(game.Drive.Plays == 4 && game.Drive.Sacks == 4 && game.Drive.Attempts == 0 &&
                game.Drive.TotalYards == 0, "restart resets stats and menu preserves them");
            foreach (bool backedUp in new[]{false,true})
            {
                game = new Game(8);
                game.Start();
                if (backedUp) game.Drive.Resolve(Outcome.Tackle, 1);
                game.Select(2, Coverage.Zero);
                // Stock flats now brake at x=24. Force a catch closer to the boundary.
                if (!backedUp)
                    game.Routes[2] = new Route(Movement.Receiver, Ending.Flat, 20, 19, new Vector2(26.16f, 0));
                game.Snap();
                game.Advance((backedUp ? 1.65 : .468) - Gesture.Windup);
                game.Throw.Press(2, 1, game.Time, true);
                game.Advance(22);
                Check(game.Drive.Last == (backedUp ? Outcome.Safety : Outcome.Sideline),
                    "boundary " + backedUp + game.Drive.Last + game.Ball);
            }
        }

        static void VisibilityAndRoutes()
        {
            var g = new Game(1);
            g.Start();
            var original = g.Card(1);
            g.Select(1, Coverage.One);
            Check(original[0].At(0) == g.Routes[0].At(0), "card matches movement");
            // A defender in the throwing lane can contest the ball, but cannot veto the press.
            g.Defense.Players[0] = Vector2.Lerp(g.QB,g.Receivers[0],.5f);
            g.Throw.Press(0,1,0,true);
            Check(g.Throw.Target == 0, "in-view target through traffic");

            g.Drive.Resolve(Outcome.Tackle,99);
            var compressed = g.Card(1);
            Check(compressed != original && compressed[0].At(10).Y == 108, "goal line card");
            g.Select(1, Coverage.Two);
            Check(compressed[0].At(10) == g.Routes[0].At(10), "goal line movement matches card");
            g.Snap();
            g.Advance(.3);
            Check(g.Defense.Players[4].Y > 106, "deep responsibility near goal");
            var tampa = new Defense(Coverage.Tampa,20,Movement.Coverage);
            var two = new Defense(Coverage.Two,20,Movement.Coverage);
            foreach (Vector2 player in two.Players)
                Check(Array.IndexOf(tampa.Players,player) >= 0, "two-high disguise");
            Vector2[] empty = Array.Empty<Vector2>();
            for (int tick = 0; tick < 180; tick++)
            {
                tampa.Step(1f/120,empty,empty,Phase.Live,Vector2.Zero,-1);
                two.Step(1f/120,empty,empty,Phase.Live,Vector2.Zero,-1);
            }
            Check(tampa.Players[3].Y > two.Players[3].Y + 2, "Tampa middle drop");
        }

        static void MovementChecks()
        {
            var tuning = Movement.Receiver;
            var straight = Playbook.Build(1,20,tuning)[0];
            float[] samples = { 0,.2f,.4f,.6f,.8f,1,1.4f };
            float[] speeds = { 0,.3f,.55f,.73f,.85f,.93f,1 };
            float distance = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                if (i > 0) distance += (samples[i]-samples[i-1])*(speeds[i]+speeds[i-1])*3.8f;
                var point = straight.Sample(samples[i],out var velocity);
                Check(Math.Abs(point.Y-20-distance) < .006f &&
                    Math.Abs(velocity.Y-7.6f*speeds[i]) < .025f, "integrated launch " + samples[i]);
            }
            Check(straight.At(20).Y == 108 && straight.At(7).Y > 62, "extended vertical");
            float previous = 8;
            foreach (float degrees in new[]{ 30f,45,90,135,160,180 })
            {
                float a = degrees*MathF.PI/180;
                var route = new Route(tuning,Ending.Cross,20,0,new Vector2(0,12),
                    new Vector2(10*MathF.Sin(a),12+10*MathF.Cos(a)));
                float t = route.BreakTime;
                var cut = route.Sample(t,out var speed);
                route.Sample(t-.6f,out var approach);
                route.Sample(t+.7f,out var exit);
                Check(cut.Y >= 30.8f && cut.Y <= 32.01f && speed.Length() < previous &&
                    approach.Length() > speed.Length() && exit.Length() > speed.Length(), "plant " + degrees);
                previous = speed.Length();
                Check(route.At(100) == route.Points[route.Points.Count-1] && route.At(t) == cut,
                    "order independent");
            }
            foreach (var (play, receiver) in new[] { (5,0), (5,3), (12,0), (12,1), (17,0), (18,4), (28,4) })
            {
                var slant = Playbook.Build(play,20,tuning)[receiver];
                var points = slant.Points;
                int arrow = slant.DiagramPointCount-1;
                Vector2 direction = Vector2.Normalize(points[arrow]-points[arrow-1]);
                float time = slant.BreakTime;
                while (time < slant.Duration && slant.At(time).Y < points[arrow].Y)
                    time += .001f;
                Vector2 beyond = slant.Sample(time+.5f,out var velocity);
                Check(Vector2.Dot(velocity,direction) > tuning.Speed*.9f &&
                    Vector2.Dot(beyond-points[arrow],direction) > 3, "run through slant " + play);
            }
            var shortRoute = new Route(tuning,Ending.Curl,99,0,Vector2.Zero,
                new Vector2(0,.03f),new Vector2(0,.03f),Vector2.Zero);
            Check(shortRoute.Duration > 0 && shortRoute.Duration < 1 &&
                shortRoute.At(1) == new Vector2(0,99), "short reversal");
            var empty = new Route(tuning,Ending.Hitch,108,0,new Vector2(0,4));
            Check(empty.Duration == 0 && empty.At(1).Y == 108, "clipped duplicate");

            const float dt = 1f/120;
            Vector2 forward = Vector2.UnitY*7;
            Check(tuning.Steer(forward,Vector2.UnitX,7,0) == forward, "zero tick");
            var turn = tuning.Steer(forward,Vector2.UnitX,7,dt);
            Check(Math.Abs(Movement.Angle(forward,turn))*7 <= tuning.Lateral*dt+.0001f &&
                turn.Y >= 7-tuning.Brake*dt-.01f, "turn limit");
            foreach (var (angle,delay) in new[]{ (0,0f),(30,.08f),(45,.12f),(90,.18f),(135,.22f),(160,.25f),(180,.25f) })
            {
                var back = new Defense.Back();
                back.ClearRead();
                Vector2 pos = Vector2.Zero;
                back.Read(0,pos,forward,dt,tuning);
                float a = angle*MathF.PI/180;
                var velocity = new Vector2(MathF.Sin(a),MathF.Cos(a))*7;
                int ticks = 0;
                for (int i = 0; i < 45; i++)
                {
                    pos += velocity*dt;
                    var read = back.Read(0,pos,velocity,dt,tuning);
                    if (!back.Waiting) continue;
                    Check(read.Y > 0 && read.X == 0, "continued prior read");
                    ticks++;
                }
                Check(Math.Abs(ticks*dt-delay) <= dt && back.Reactions == (angle == 0 ? 0 : 1),
                    "reaction " + angle);
            }
            var g = new Game(12);
            g.Start();
            g.Select(8,Coverage.Zero);
            g.Snap();
            g.Advance(1.7);
            Check(g.Defense.Backs[2].Waiting && g.Defense.Backs[2].Velocity.Y > 4,
                "carry the old read through a rounded cut");
            g.Advance(.8);
            Check(!g.Defense.Backs[2].Waiting && g.Defense.Backs[2].Reactions == 1 && g.Defense.Backs[0].Reactions == 0,
                "one read per bend");
            g.Select(8,Coverage.One);
            Check(g.Defense.Backs[2].Reactions == 0 && g.Defense.Backs[2].Velocity == Vector2.Zero,
                "fresh defense");
        }

        static double PressForArrival(Game game, double arrival, Vector2 point, float speed)
        {
            double release = arrival;
            for (int i=0; i<12; i++)
                release = arrival-Vector2.Distance(game.DropPosition(release),point)/speed;
            return release-Gesture.Windup;
        }

        static void Lead()
        {
            foreach (Pass pass in new[]{ Pass.Lob, Pass.Touch, Pass.Bullet })
            foreach (float spot in new[]{ 20f,99f })
            foreach (float offset in new[]{ -.40f, 0, .65f, 1.7f })
            {
                var g = new Game(12);
                g.Start();
                if (spot > 20) g.Drive.Resolve(Outcome.Tackle,spot);
                g.Select(offset > 1 ? 7 : 8,Coverage.One);
                for (int i = 0; i < 6; i++) g.Defense.Players[i] = new Vector2(0, -100);
                var route = g.Routes[2];
                float speed = pass == Pass.Lob ? 18 : pass == Pass.Touch ? 25 : 35;
                // Choose a desired arrival independently and solve backwards for the input.
                double arrival = route.BreakTime+offset+.000137;
                double press = PressForArrival(g,arrival,route.At((float)arrival),speed);
                Check(press > 0 && press < 4.63, "legal press");
                g.Snap();
                g.Advance(press);
                g.Throw.Press(2,1,g.Time,true);
                if (pass != Pass.Bullet) g.Throw.Lift(1);
                if (pass == Pass.Touch) g.Throw.Press(2,2,g.Time+.1,true);
                g.AdvanceTo(arrival+.0001);
                Check((g.State == Phase.Run || g.Drive.Last == Outcome.Touchdown) &&
                    Vector2.Distance(g.Ball,g.Receivers[2]) < .01f &&
                    Vector2.Distance(g.Ball,route.At((float)arrival)) < .01f, "lead " + pass + offset);
                if (spot == 99) Check(g.Drive.Last == Outcome.Touchdown, "immediate score");
            }

            // Wide curl gives the ball enough flight time to cross the entire plant and stop.
            var curl = new Game(12);
            curl.Start();
            curl.Select(6,Coverage.Zero);
            for (int i = 0; i < 6; i++) curl.Defense.Players[i] = new Vector2(0,-100);
            curl.Snap();
            curl.AdvanceTo(1.5623 - Gesture.Windup);
            curl.Throw.Press(0,1,curl.Time,true);
            curl.Throw.Lift(1);
            Route plan = curl.Routes[0];
            double end = curl.Throw.Release+Vector2.Distance(curl.DropPosition(curl.Throw.Release),plan.At(10))/18;
            curl.AdvanceTo(end+.0001);
            Check(curl.Throw.Release < plan.BreakTime && end > plan.Duration &&
                curl.State == Phase.Run && Vector2.Distance(curl.Ball,plan.At(10)) < .01f,
                "anticipate curl settlement");
        }

        static void DoubleMoveLead()
        {
            foreach (var (play,target) in new[]{ (15,2),(23,2),(24,1),(26,1),(28,3) })
            foreach (float spot in new[]{ 20f,99f })
            {
                var game = new Game(12);
                game.Start();
                if (spot != 20) game.Drive.Resolve(Outcome.Tackle,spot);
                game.Select(play,Coverage.Two);
                for (int i = 0; i < 6; i++) game.Defense.Players[i] = new Vector2(0,-100);
                game.Snap();
                game.AdvanceTo(1.0317);
                game.Throw.Press(target,1,game.Time,true);
                game.Throw.Lift(1);
                game.AdvanceTo(game.Throw.Release);
                while (game.State == Phase.Flight && game.Time < 8) game.Advance(.0005);
                Check(game.State == Phase.Run || game.Drive.Last == Outcome.Touchdown, "double move catch");
                var receiver = game.Routes[target].At((float)game.Time);
                Check(Vector2.Distance(game.Ball,receiver) < .01f, "double move lead " + Playbook.Names[play]);
            }
        }

        static void CatchAndPursuit()
        {
            const float dt = 1f/120;
            foreach (var (play,target) in new[]{ (1,0),(8,2),(5,2),(6,0),(5,0) })
            {
                var g = new Game(12);
                g.Start();
                g.Select(play,Coverage.One);
                for (int i = 0; i < 6; i++) g.Defense.Players[i] = new Vector2(0,-100);
                Route route = g.Routes[target];
                float t = play == 6 ? route.BreakTime+.3f : 2.75f;
                Vector2 point = route.Sample(t,out var incoming);
                double press = PressForArrival(g,t,point,35);
                g.Snap();
                g.AdvanceTo(press);
                g.Throw.Press(target,1,g.Time,true);
                g.AdvanceTo(t+.0001);
                Check(g.State == Phase.Run && Vector2.Distance(incoming,g.Velocities[target]) < .002f,
                    "catch velocity " + play);
                g.Advance(dt);
                var velocity = g.Velocities[target];
                if (incoming == Vector2.Zero)
                    Check(velocity.Y > 0 && velocity.Y < .1f, "stationary launch");
                else if (play == 1)
                    Check(velocity.Y > 7.25f && velocity.Y < incoming.Y, "vertical carry");
                else Check(Math.Sign(incoming.X) == Math.Sign(velocity.X) && Math.Abs(velocity.X) > 1,
                    "lateral carry");
                g.Advance(1);
                Check(g.Velocities[target].Y > 4, "upfield recovery");
            }

            var defense = new Defense(Coverage.Zero,20,Movement.Coverage);
            var positions = (Vector2[])defense.Players.Clone();
            var velocities = new Vector2[6];
            velocities[0] = Vector2.UnitY*6;
            defense.Step(dt,positions,velocities,Phase.Live,Vector2.Zero,-1);
            velocities[0] = Vector2.UnitX*6;
            defense.Step(dt,positions,velocities,Phase.Live,Vector2.Zero,-1);
            Check(defense.Backs[0].Waiting, "pending read");
            var changed = defense.Backs[0];
            changed.Read(1,positions[1],velocities[1],dt,Movement.Coverage);
            Check(!changed.Waiting && changed.Assignment == 1, "new assignment clears delay");
            defense.Possession();
            Check(!defense.Backs[0].Waiting && defense.Backs[0].Assignment == -1, "possession overrides read");
            var runner = new Vector2(0,40);
            Check(Defense.Intercept(Vector2.Zero,runner,Vector2.UnitY*9,8.5f) == runner,
                "unreachable intercept");
            Check(Defense.Intercept(Vector2.Zero,runner,Vector2.UnitY*7,8.5f).Y == 50.5f,
                "bounded lead");
            Check(Defense.Intercept(Vector2.Zero,new Vector2(26,40),Vector2.UnitX*7,8.5f).X == Game.Side,
                "sideline pursuit");
            positions[0] = runner;
            velocities[0] = Vector2.Zero;
            defense.Players[0] = runner+Vector2.UnitX*1.3f;
            defense.Backs[0].Velocity = Vector2.UnitX*8;
            defense.Step(dt,positions,velocities,Phase.Run,runner,0);
            Check(defense.Players[0].X > 1.3f, "overrun");
            for (int i = 0; i < 150; i++) defense.Step(dt,positions,velocities,Phase.Run,runner,0);
            Check(Vector2.Distance(defense.Players[0],runner) < 1.25f, "pursuit recovery");
        }

        static void BreakVariation()
        {
            var game = new Game(42);
            game.Start();
            int faster = 0, tight = 0;
            for (int i = 0; i < 100; i++)
            {
                game.Select(8, Coverage.Zero);
                game.Snap();
                game.Advance(game.Routes[2].BreakTime + .2);
                if (game.Defense.Backs[2].Velocity.Length() > game.Velocities[2].Length()) faster++;
                game.Advance(.2);
                if (Vector2.Distance(game.Defense.Players[2], game.Receivers[2]) < 1.5f) tight++;
            }
            Check(tight > 10 && tight < 90, "cut can be covered or open");
            Check(faster > 10 && faster < 90, "either player can win out of a break");
        }

        static void Leverage()
        {
            foreach (Coverage shell in new[]{ Coverage.Zero,Coverage.One })
            {
                var right = new Game(5, Movement.Receiver, Movement.Coverage);
                var left = new Game(5, Movement.Receiver, Movement.Coverage);
                right.Start();
                left.Start();
                right.Select(2,shell);
                left.Select(3,shell);
                right.Snap();
                left.Snap();
                right.Advance(1);
                left.Advance(1);
                float bias = right.Defense.Players[4].X-20;
                Check(shell == Coverage.Zero ? bias < 0 : bias > 0,"help leverage");
                Check(Math.Abs(bias+left.Defense.Players[0].X+20) < .001f, "mirrored Flood leverage");
            }
        }

        static void EventTiming()
        {
            const double snap = 32000.125;
            foreach (Pass kind in new[] {Pass.Lob, Pass.Touch, Pass.Bullet})
            {
                var g = new Game(1);
                g.Start();
                g.Select(1);
                g.Snap(snap);
                g.AdvanceTo(snap + 4.63);
                g.Throw.Press(0,1,g.Time,true);
                // A frame spanning the deadline contains a lift and possibly a second tap.
                g.AdvanceTo(snap + 4.99);
                if (kind != Pass.Bullet) g.Throw.Lift(1);
                g.AdvanceTo(snap + 4.999);
                if (kind == Pass.Touch) g.Throw.Press(0,2,g.Time,false);
                g.AdvanceTo(snap + 5.01);
                Check(g.State == Phase.Flight && g.Kind == kind, "timestamped " + kind);
            }
        }

        static Game Replay(int play, int shell, int receiver, int kind, int fps)
        {
            var game = new Game(1000*play + 100*shell + 10*receiver + kind);
            game.Start();
            game.Select(play, (Coverage)shell);
            Check(game.Defense.Players.Length == 6, "coverage count");
            game.Snap();

            // Zero fps advances directly between input events. Otherwise insert
            // display frames without moving the press, lift or second tap.
            int frame = 1;
            void Until(double time)
            {
                while (frame < time * fps && game.State != Phase.Resolution)
                    game.AdvanceTo(frame++ / (double)fps);
                game.AdvanceTo(time);
            }

            Until(1.65);
            game.Throw.Press(receiver, 1, game.Time, true);
            if (kind < 2)
            {
                Until(1.70);
                game.Throw.Lift(1);
            }
            if (kind == 1)
            {
                Until(1.75);
                game.Throw.Press(receiver, 1, game.Time, true);
            }
            Until(22);
            Check(game.State == Phase.Resolution && (int)game.Kind == kind,
                $"play {play} shell {shell} receiver {receiver} pass {kind} fps {fps}");
            return game;
        }

        static void Picker()
        {
            Check(PlayPicker.Count == Playbook.Names.Length && PlayPicker.Count%3 == 0, "complete rows");
            bool[] seen = new bool[PlayPicker.Count];
            for (int slot = 0; slot < PlayPicker.Count; slot++)
            {
                int play = PlayPicker.PlayAt(slot);
                Check(!seen[play], "duplicate play card");
                seen[play] = true;
                foreach (float spot in new[]{ 1f,20,80,99 })
                {
                    Route[] routes = Playbook.Build(play,spot,Movement.Receiver);
                    float depth = PlayPicker.Depth(routes,spot);
                    Check(depth >= 8 && depth <= 108-spot, "card depth");
                    foreach (var route in routes)
                    {
                        var points = route.Points;
                        for (int i = 0; i < route.DiagramPointCount-1; i++)
                            Check(points[i].Y-spot <= depth, "break inside card");
                    }
                    if (play == 10 || play == 7) Check(depth <= 10, "short read fills card");
                }
            }
            var matchPicker = PlayPicker.CreateScroll(true);
            Check(matchPicker.Top+matchPicker.Height==540,"match picker fits screen");
            matchPicker.Pointer(0,20,90,0,true,false,false);
            Check(!matchPicker.Pointer(0,20,90,.1,false,true,false),"control row cannot select a play");
            matchPicker.Scroll(5000);
            Check(matchPicker.Offset+matchPicker.Height==PlayPicker.Count/PlayPicker.Columns*PlayPicker.RowHeight,
                "match picker reaches last row");
            var picker = PlayPicker.CreateScroll();
            Check(!picker.Pointer(0,20,300,0,true,false,false), "wait for release");
            Check(picker.Pointer(0,22,302,.1,false,true,false), "tap selects");
            picker.Pointer(1,20,400,.2,true,false,false);
            picker.Pointer(1,20,200,.4,false,false,false);
            Check(!picker.Pointer(1,20,200,.41,false,true,false) && picker.Offset == 200, "drag scrolls");
            picker.Tick(.05f);
            Check(picker.Offset > 200, "scroll momentum");
            picker.Pointer(2,20,220,.5,true,false,false);
            Check(!picker.Pointer(2,20,220,.51,false,true,false), "stop fling without selection");
            picker.Pointer(3,20,220,.6,true,false,false);
            Check(!picker.Pointer(3,20,220,.61,false,true,true), "canceled tap");
            picker.Scroll(5000);
            Check(picker.Offset == PlayPicker.MaxScroll, "last row");
            picker.Scroll(-5000);
            Check(picker.Offset == 0, "first row");

            var list = new VerticalScroll(72,468);
            list.SetContentHeight(52*94);
            list.Scroll(10000);
            Check(list.Offset == 52*94-468, "last replay visible");
            list.Cancel();
            Check(list.Pointer(-2,100,500,1,true,true,false), "tap last replay");
            Check(list.Offset == list.MaxScroll, "retain replay position");
            Check(!list.Pointer(1,100,40,2,true,true,false), "ignore replay header");
            list.SetContentHeight(2*94);
            Check(list.Offset == 0 && list.MaxScroll == 0, "short replay list");
        }

        static string Matrix()
        {
            int[] counts = new int[8];
            int[] rates = { 30, 59, 60, 90, 120 };
            for (int p = 0; p < Playbook.Names.Length; p++)
            {
                Check(Array.IndexOf(Playbook.Names,Playbook.Names[p]) == p, "unique play name");
                foreach (float spot in new[]{20f, 99f})
                {
                    Route[] routes = Playbook.Build(p, spot, Movement.Receiver);
                    Check(routes.Length == 5, "assignments");
                    for (int i = 0; i < 5; i++)
                    {
                        var route = routes[i];
                        Check(route.At(0) == new Vector2(Playbook.Starts[i], spot), "alignment");
                        float time = 0;
                        foreach (var v in route.Points)
                        {
                            while (time < route.Duration && Vector2.Distance(route.At(time),v) > .01f)
                                time += .001f;
                            Check(Math.Abs(v.X) < Game.Side && v.Y <= 108 &&
                                Vector2.Distance(route.At(time),v) <= .01f, "art path");
                        }
                        Check(route.Sample(route.Duration+1,out var stop) == route.Points[route.Points.Count-1]
                            && stop == Vector2.Zero, "settled");
                    }
                }
                for (int c = 0; c < 6; c++)
                for (int r = 0; r < 5; r++)
                for (int k = 0; k < 3; k++)
                {
                    Game game = Replay(p,c,r,k,0);
                    Check(game.PlayOutcome == game.Drive.Last, "on-field outcome");
                    Check(game.Drive.Last == Outcome.Tackle
                        ? game.Tackler >= 0 && Vector2.Distance(game.Ball, game.Defense.Players[game.Tackler]) <= 1.25f
                        : game.Tackler == -1, "tackle contact");
                    bool contested = game.Drive.Last == Outcome.Interception || game.Drive.Last == Outcome.Batted;
                    Check(contested
                        ? game.ContestDefender >= 0 &&
                          game.ContestDefender < game.Defense.Players.Length
                        : game.ContestDefender == -1, "defensive animation selection");
                    foreach (int fps in rates)
                    {
                        Game replay = Replay(p,c,r,k,fps);
                        Check(replay.Reception==game.Reception && replay.Challenger==game.Challenger &&
                            replay.Converted==game.Converted && replay.StoppedOnDowns==game.StoppedOnDowns &&
                            replay.MissedPick.SequenceEqual(game.MissedPick) && replay.MissedTackle.SequenceEqual(game.MissedTackle),
                            "frame-dependent motion cues");
                        Check(replay.ContestDefender == game.ContestDefender && replay.PlayOutcome == game.PlayOutcome && replay.Tackler == game.Tackler &&
                              replay.Drive.Last == game.Drive.Last && replay.Drive.Down == game.Drive.Down &&
                              replay.Drive.Spot == game.Drive.Spot && replay.Time == game.Time,
                            $"frame-dependent result for play {p} shell {c} receiver {r} pass {k} fps {fps}");
                    }
                    counts[(int)game.Drive.Last]++;
                }
            }
            return string.Join(", ", counts);
        }

        static void MotionCues()
        {
            Vector2 fast=Vector2.UnitY*7;
            CatchMove Move(float x, Vector2 offset,Vector2 velocity,bool cover=false,Pass type=Pass.Touch) =>
                Game.CatchFor(new Vector2(x,38),offset,velocity,18,type,cover);
            Check(Move(0,Vector2.Zero,fast)==CatchMove.Shoulder,"deep shoulder");
            Check(Move(0,-Vector2.UnitY*.4f,fast)==CatchMove.Turn,"back shoulder");
            Check(Move(0,Vector2.Zero,fast,true)==CatchMove.Duel,"jump ball");
            Check(Move(0,Vector2.Zero,Vector2.UnitX*7,false,Pass.Bullet)==CatchMove.Dive,"diving cross");
            Check(Move(-26,Vector2.Zero,fast,true)==CatchMove.Toes,"boundary priority");
            Check(Move(0,Vector2.Zero,Vector2.Zero)==CatchMove.Normal,"ordinary catch");

            var game=new Game(456);
            game.Start();
            for(int down=1;down<=4;down++)
            {
                game.Select(1);
                Check(!game.StoppedOnDowns && !game.Converted && game.Challenger<0 &&
                    game.MissedTackle.All(double.IsNegativeInfinity) && game.MissedPick.All(double.IsNegativeInfinity),
                    "clear prior animation cues");
                game.Snap();
                game.Advance(6);
                Check(game.StoppedOnDowns==(down==4),"fourth down defensive celebration");
                game.Continue();
            }
        }

        static void Experience()
        {
            var g=new Game(43){Eleven=true,Tracking=true};
            g.Start();
            g.Select(1,Coverage.Three);
            double balanced=g.Throw.Limit;
            g.Adjust(Protection.DoubleLeft);
            Check(g.Throw.Limit==g.Rush.Contact && g.Throw.Limit!=balanced,"double team changes protection");
            for(int i=1;i<=8;i++)
            {
                g.Change(1,(Hot)i);
                Check(g.Routes[1].Duration>0 && g.Assignment(1)==(Hot)i,"route change");
            }
            g.Snap();
            g.LookX=-1;
            g.Pump();
            g.Throw.Press(1,1,0,true);
            Check(g.Faking && g.Throw.Target<0,"fake locks arm");
            g.Advance(.18);
            Check(g.Defense.Backs.Any(b=>b.BitOnFake),"zone defender bites on fake");
            g.Advance(.42);
            Check(!g.Defense.Backs.Any(b=>b.BitOnFake),"defenders recover after fake");
            g.Throw.Press(1,1,g.Time,true);
            g.Advance(25);
            Vector2[] Look(float gaze)
            {
                var x=new Game(432){Tracking=true,LookX=gaze};
                x.Start(); x.Select(3,Coverage.Three); x.Snap(); x.Advance(1.4);
                return x.Defense.Players;
            }
            Check(!Look(-1).SequenceEqual(Look(1)),"eyes move zone defenders");
            g=new Game(4);
            g.ChooseTeams(); g.StartMatch(Team.All[21],Team.All[3]);
            var m=g.Match;
            Check(m.Quarter==1 && m.PeriodClock==150,"opening quarter");
            double clear=m.KickOdds(55);
            m.Conditions=Weather.Wind;
            Check(m.KickOdds(55)<clear,"weather kick penalty");
            g.ClockPlay(true);
            Check(m.Stopped && g.Drive.Down==2 && g.Drive.Attempts==1,"spike");
            g.Continue(); g.ClockPlay(false);
            m.Timeout(); m.Timeout();
            Check(m.Timeouts==2 && m.Stopped && g.Drive.Spot==19,"kneel and single timeout");
            g.Continue(); g.Select(1); g.Snap(); g.TickMatch(400,true);
            g.Advance(7);
            Check(m.Remaining==300 && m.Timeouts==3 && m.Quarter==3,"halftime");
            g.SecondHalf();
            Check(m.SecondHalfKick && m.Watching && m.Plays==3 && g.BetweenDrives,"halftime kickoff");
            g.TickMatch(8); g.Continue();
            Check(!m.SecondHalfKick && g.Drive.Down==1 && m.Remaining<300,"second half drive");
            for(int i=0;i<3;i++) {g.ClockPlay(true); g.Continue();}
            g.Punt();
            Check(g.BetweenDrives && m.Punted && m.Watching,"punt possession");
            Check(m.PuntEnd>=Math.Min(109,(int)g.Drive.Spot+34) && m.PuntEnd<=Math.Min(109,(int)g.Drive.Spot+53),"punt follows simulated kick");
            g=new Game(4);
            g.ChooseTeams(); g.StartMatch(Team.All[21],Team.All[3]);
            g.Match.GoTwo=true;
            g.Drive.Resolve(Outcome.Tackle,99);
            g.Select(1); g.Snap(); g.Throw.Press(0,1,0,true); g.TickMatch(Match.Duration); g.Advance(10);
            Check(g.Match.Conversion && g.Drive.Spot==98 && g.State==Phase.Playbook,"untimed conversion");
            Check(!g.CanKick && !g.CanPunt,"no kicks on two-point try");
            g.Select(0); g.Snap(); g.Advance(6);
            Check(g.Match.Score==6 && g.State==Phase.Result && g.Match.Attempts==2,"missed try excluded");
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Quarterback/Run drive checks")]
#endif
        public static void Run()
        {
            Rules();
            MotionCues();
            Experience();
            LinePlay();
            Matches();
            FranchiseChecks();
            Picker();
            MovementChecks();
            Lead();
            DoubleMoveLead();
            CatchAndPursuit();
            BreakVariation();
            Leverage();
            Throws();
            Drives();
            VisibilityAndRoutes();
            EventTiming();
            int scenarios = Playbook.Names.Length * 6 * 5 * 3;
            string message = $"Passed {scenarios} scenarios and {scenarios * 5} frame-rate replays. Baseline outcomes in enum order: " + Matrix();
#if UNITY_EDITOR
            UnityEngine.Debug.Log(message);
#else
            Console.WriteLine(message);
#endif
        }
    }
}
