using System;
using System.Linq;
using System.Text.Json;
using Quarterback;

static class CareerChecks
{
    static void Require(bool ok,string reason)
    {
        if (!ok) throw new Exception(reason);
    }

    // Exercise the same public fields as the Unity serializer, with no computed properties.
    static readonly JsonSerializerOptions Fields = new JsonSerializerOptions {
        IncludeFields=true, IgnoreReadOnlyProperties=true
    };

    static Career Reload(Career career)
    {
        var loaded=JsonSerializer.Deserialize<Career>(JsonSerializer.Serialize(career,Fields),Fields);
        Require(loaded.IsValidSave(),"invalid save round trip");
        return loaded;
    }

    static string OpeningScores(int seed)
    {
        var player=new Career();
        player.League.Seed=seed;
        player.Sign(3);
        player=Reload(player);
        var g=new Game(91);
        g.ChooseTeams();
        g.StartMatch(Team.All[3],Team.All[player.Opponent],player);
        g.Select(0);
        g.Snap();
        g.TickMatch(600);
        g.Advance(6);
        Require(player.Record(g.Match),"opening result");
        Require(player.LastXP==35 && player.XP==35,"completed game XP");
        return string.Join("|",player.League.Schedule.Where(f=>f.Played).Select(f=>f.Display));
    }

    // Feed input through the game clock, playbook, gesture and opponent playback
    // without assigning scores or box-score fields directly.
    static void PlayFixture(bool eleven)
    {
        var player=new Career { Eleven=eleven };
        player.Sign(21);
        var game=new Game(510) { Eleven=eleven };
        game.ChooseTeams();
        game.StartMatch(Team.All[21],Team.All[player.Opponent],player);
        var match=game.Match;
        int snaps=0, replies=0;
        for (int step=0;step<10000 && game.State!=Phase.Result;step++)
        {
            switch (game.State)
            {
                case Phase.Playbook:
                    game.TickMatch(4);
                    if (game.State==Phase.Result) break;
                    if (game.CanKick && game.Drive.Down==4 && game.Drive.Spot>=55) game.Kick();
                    else game.Select(snaps%PlayPicker.Count);
                    break;
                case Phase.Ready:
                    game.Snap();
                    snaps++;
                    break;
                case Phase.Live:
                    if (game.Time>=1.25 && game.Throw.Target<0)
                        game.Throw.Press(snaps%5,1,game.Time,true);
                    goto case Phase.Flight;
                case Phase.Flight:
                case Phase.Run:
                    game.TickMatch(.25);
                    game.Advance(.25);
                    break;
                case Phase.Resolution:
                    if (match.Watching) { game.TickMatch(8); replies++; }
                    else game.Continue();
                    break;
                default: throw new Exception("unexpected live game state");
            }
        }
        Require(game.State==Phase.Result && replies>0 && snaps==match.Plays,"full game clock");
        Require(match.Completions==match.Receptions.Sum() && match.Attempts==snaps-match.Sacks,"snap counts");
        Require(player.Record(match) && !player.Record(match),"one result per final");
        player=Reload(player);
        Require(player.RecordRow.For==match.Score && player.RecordRow.Against==match.AwayScore &&
                player.Total.Attempts==match.Attempts && player.Total.Yards==match.Yards,"saved box score");
        Console.WriteLine($"Passed {(eleven ? 11 : 7)}v{(eleven ? 11 : 7)} career game with {snaps} snaps and {replies} opponent possessions.");
    }

    public static void Run()
    {
        PlayFixture(false);
        PlayFixture(true);
        var scores=OpeningScores(510);
        Require(scores==OpeningScores(510) && scores!=OpeningScores(112),"league seed");
        var rng = new Random(732);
        var career = new Career();
        career.SetStyle(3);
        career.Sign(21);
        var broken=Reload(career);
        broken.Style=Career.Styles.Length;
        Require(!broken.IsValidSave(),"invalid style accepted");
        broken=Reload(career);
        broken.League.Schedule.RemoveAt(0);
        Require(!broken.IsValidSave(),"missing fixture accepted");
        broken=Reload(career);
        broken.GameLog.Add(new Passing());
        Require(!broken.IsValidSave(),"orphaned log accepted");
        int games=0, titles=0;
        for (int year=1;year<=1000;year++)
        {
            if (year%10==0) career=Reload(career);
            var clubs=Enumerable.Range(0,32).Select(career.Club).ToArray();
            Require(clubs.SelectMany(c=>c.Offense).Distinct().Count()==160,"duplicate receiver");
            Require(clubs.SelectMany(c=>c.Defense).Distinct().Count()==160,"duplicate DB");
            int played=0;
            while (!career.Finished)
            {
                var game=new Game(rng.Next());
                int user=career.TeamIndex;
                int opponent=career.Opponent;
                game.ChooseTeams();
                game.StartMatch(Team.All[user],Team.All[opponent],career);
                var match=game.Match;
                Require(match.Home.Code==clubs[user].Code && opponent!=user,"team mismatch");
                match.Touchdowns=rng.Next(7);
                match.AwayTouchdowns=rng.Next(7);
                match.Yards=100+rng.Next(300);
                match.Attempts=30;
                match.Completions=20;
                game.Select(0);
                game.Snap();
                game.TickMatch(Match.Duration);
                game.Advance(6);
                if (match.Overtime>0)
                {
                    match.FieldGoals++;
                    game.Select(0);
                    game.Snap();
                    game.TickMatch(120);
                    game.Advance(6);
                }
                Require(game.State==Phase.Result && career.Record(match),"failed to commit");
                if (year<=10) Require(career.IsValidSave(),"invalid post-game save");
                games++;
                played++;
                Require(played<=21 && career.Games==games,"extra game");
                if (played==9 && year<=10) career=Reload(career);
            }
            var league=career.League;
            Require(league.Table.All(t=>t.Played==17) && league.Schedule.Count==285,"schedule");
            Require(league.Table.Sum(t=>t.For)==league.Table.Sum(t=>t.Against),"score imbalance");
            Require(league.Schedule.Count(f=>f.Has(career.TeamIndex))==played,"skipped fixture");
            Require(league.Schedule.Where(f=>f.Week>18).All(f=>f.HomePoints!=f.RoadPoints),"playoff tie");
            if (league.Champion==career.TeamIndex) titles++;
            Require(career.Titles==titles && career.History.Count==year,"history");
            career.NextSeason(year%4==0 ? rng.Next(32) : career.TeamIndex);
        }
        career=Reload(career);
        Require(career.Season==1001 && career.Total.Attempts==games*30,"save round trip");
        Console.WriteLine($"Passed 1,000 seasons, {games} fixture results, {titles} titles and field serialization.");
    }
}
