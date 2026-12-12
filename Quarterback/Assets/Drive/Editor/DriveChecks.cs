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
            g.Lift(7);
            g.Press(2, 8, .1, true);
            Check(g.Type == Pass.Lob && g.Target == 1, "locked lob");
            g.Press(1, 8, .44, false);
            Check(g.Type == Pass.Touch, "second held offscreen");
            g.Lift(8);
            Check(g.Type == Pass.Touch, "second lifted");
            foreach (double time in new[]{4.549, 4.55, 4.551})
            {
                var game = new Game(1);
                game.Start();
                game.Select(1);
                game.Snap();
                game.Advance(time);
                game.Throw.Press(0, 0, time, true);
                game.Advance(5.001 - time);
                Check(time <= 4.55 ? game.State == Phase.Flight :
                    game.State == Phase.Resolution && game.Drive.Last == Outcome.Sack, "deadline " + time);
            }
            Check(Game.Contest(.1f, 3, 0) == null && Game.Contest(.1f, 2, 0) == Outcome.Interception &&
                Game.Contest(.1f, 2.6f, 0) == Outcome.Batted, "height");
        }

        static void Drives()
        {
            var game = new Game(1);
            Check(game.State == Phase.Menu, "menu");
            game.Start();
            for (int i = 0; i < 2; i++)
            {
                game.Select(1);
                game.Snap();
                game.Advance(3.5);
                game.Throw.Press(0, 1, game.Time, true);
                game.Advance(22);
                Check(game.State == Phase.Resolution, "play result");
                game.Continue();
            }
            Check(game.State == Phase.Result && game.Drive.Last == Outcome.Touchdown, "winning drive");
            game.Start();
            Check(game.State == Phase.Playbook && game.Drive.Spot == 20 && game.Drive.Down == 1, "restart");
            for (int i = 0; i < 4; i++)
            {
                game.Select(0);
                game.Snap();
                game.Advance(5);
                Check(game.Drive.Last == Outcome.Sack && game.Drive.Spot == 20, "sack clock");
                game.Continue();
            }
            Check(game.State == Phase.Result, "losing drive");
            foreach (bool backedUp in new[]{false,true})
            {
                game = new Game(8);
                game.Start();
                if (backedUp) game.Drive.Resolve(Outcome.Tackle, 1);
                game.Select(2, Coverage.Zero);
                game.Snap();
                game.Advance(backedUp ? .5 : 1.5);
                game.Throw.Press(2, 1, game.Time, true);
                game.Advance(22);
                Check(game.Drive.Last == (backedUp ? Outcome.Safety : Outcome.Sideline), "boundary");
            }
        }

        static void VisibilityAndRoutes()
        {
            var g = new Game(1);
            g.Start();
            var original = g.Card(1);
            g.Select(1, Coverage.One);
            Check(ReferenceEquals(original,g.Routes), "card matches movement");
            Check(!g.Screened(0), "defenders beyond target");
            for (int i = 0; i < g.Defense.Players.Length; i++)
            {
                Vector2 position = g.Defense.Players[i];
                g.Defense.Players[i] = Vector2.Lerp(g.QB,g.Receivers[0],.5f);
                Check(g.Screened(0), "occlusion by defender " + i);
                g.Defense.Players[i] = position;
            }
            g.Receivers[0] = g.QB + new Vector2(0,20);
            Check(g.Screened(0), "center screens crossing route");

            g.Drive.Resolve(Outcome.Tackle,99);
            var compressed = g.Card(1);
            Check(compressed != original && compressed[0].At(10).Y == 108, "goal line card");
            g.Select(1, Coverage.Two);
            Check(ReferenceEquals(compressed,g.Routes), "goal line movement matches card");
            g.Snap();
            g.Advance(.3);
            Check(g.Defense.Players[4].Y > 106, "deep responsibility near goal");
            var tampa = new Defense(Coverage.Tampa,20);
            var two = new Defense(Coverage.Two,20);
            foreach (Vector2 player in two.Players)
                Check(Array.IndexOf(tampa.Players,player) >= 0, "two-high disguise");
            Vector2[] empty = Array.Empty<Vector2>();
            tampa.Step(1,empty,Phase.Live,Vector2.Zero,-1);
            two.Step(1,empty,Phase.Live,Vector2.Zero,-1);
            Check(tampa.Players[3].Y > two.Players[3].Y + 2, "Tampa middle drop");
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
                g.AdvanceTo(snap + 4.55);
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

        static string Matrix()
        {
            int[] counts = new int[8];
            int[] rates = { 30, 59, 60, 90, 120 };
            Check(Playbook.Names.Length == 10, "play count");
            for (int p = 0; p < 10; p++)
            {
                foreach (float spot in new[]{20f, 99f})
                {
                    Route[] routes = Playbook.Build(p, spot);
                    Check(routes.Length == 5, "assignments");
                    for (int i = 0; i < 5; i++)
                    {
                        var route = routes[i];
                        Check(route.At(0) == new Vector2(Playbook.Starts[i], spot), "alignment");
                        float distance = 0;
                        Vector2 prev = route.At(0);
                        foreach (var v in route.Points)
                        {
                            distance += Vector2.Distance(prev, v);
                            Check(Math.Abs(v.X) < Game.Side && v.Y <= 109 &&
                                Vector2.Distance(route.At(distance / Route.Speed), v) < .001, "art path");
                            prev = v;
                        }
                    }
                }
                for (int c = 0; c < 6; c++)
                for (int r = 0; r < 5; r++)
                for (int k = 0; k < 3; k++)
                {
                    Game game = Replay(p,c,r,k,0);
                    foreach (int fps in rates)
                    {
                        Game replay = Replay(p,c,r,k,fps);
                        Check(replay.Drive.Last == game.Drive.Last && replay.Drive.Down == game.Drive.Down &&
                              replay.Drive.Spot == game.Drive.Spot && replay.Time == game.Time,
                            $"frame-dependent result for play {p} shell {c} receiver {r} pass {k} fps {fps}");
                    }
                    counts[(int)game.Drive.Last]++;
                }
            }
            return string.Join(", ", counts);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Quarterback/Run drive checks")]
#endif
        public static void Run()
        {
            Rules();
            Throws();
            Drives();
            VisibilityAndRoutes();
            EventTiming();
            string message = "Passed 900 scenarios and 4500 frame-rate replays. Baseline outcomes in enum order: " + Matrix();
#if UNITY_EDITOR
            UnityEngine.Debug.Log(message);
#else
            Console.WriteLine(message);
#endif
        }
    }
}
