using System;
using System.IO;
using System.Numerics;
using System.Text.Json;
using Quarterback;

static class ReplayChecks
{
    static void Require(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
    }

    static void CheckLibrary(string directory, bool packed)
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var index = JsonSerializer.Deserialize<ReplayLibrary>(
            File.ReadAllText(Path.Combine(directory,"index.json")),options);
        Require(index.Valid(),directory);
        var categories = new bool[ReplayLibrary.Categories.Length];
        int total = 0, correct=0;
        foreach (var g in index.games)
        {
            categories[g.category] = true;
            string path = Path.Combine(directory,g.id);
            string json = packed ? ReplayLibrary.Unpack(File.ReadAllBytes(path+".bytes")) :
                File.ReadAllText(path+".json");
            Require(!packed || !json.Contains("StatsBomb"),"private feed in package");
            var game = JsonSerializer.Deserialize<ReplayGameFile>(json,options);
            Require(game.Valid(g),g.id);
            using var doc = JsonDocument.Parse(json);
            int n = 0;
            foreach (var clip in game.plays)
            {
                if (Challenge.Grade(clip,0,0,out _)!=0) throw new Exception("challenge expiration");
                int score=Challenge.Grade(clip,clip.target,clip.release,out string outcome);
                Require(score==0 || score==100,outcome);
                if(score==100) correct++;
                Require(clip.Situation != "OTHER",clip.context);
                var row = doc.RootElement.GetProperty("plays")[n++];
                bool full = row.GetProperty("fullPlay").GetBoolean();
                bool interpolated = row.GetProperty("interpolated").GetBoolean();
                Require(full == !string.IsNullOrEmpty(row.GetProperty("endEvent").GetString()),clip.title);
                string label = (interpolated ? "Interpolated Data" : "Perfect Data")
                    + (full ? " / Full Play" : " / Partial Play");
                Require(clip.TrackingLabel == label,clip.title);
                for (int i=0; i<22; i++)
                    Require(float.IsFinite(clip.At(i,clip.caught).Length()),clip.title);
            }
            total += g.count;
        }
        Console.WriteLine($"Challenge benchmark: {correct} of {total} original throws graded open.");
        Require(correct>0,"no successful original throws");
        Require(Array.TrueForAll(categories,x=>x),"empty replay category");
        Console.WriteLine($"Validated {index.games.Length} games with {total} plays in {directory}.");
    }

    public static void Run()
    {
        CheckLibrary(Path.Combine(AppContext.BaseDirectory,"ReplayGames"),true);
        string local = Environment.GetEnvironmentVariable("REPLAY_LIBRARY");
        if (!string.IsNullOrEmpty(local)) CheckLibrary(local,false);
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory,"Replays"),"*.json");
        Require(files.Length > 0,"Empty replay library");
        foreach (string file in files)
        {
            var c = JsonSerializer.Deserialize<ReplayClip>(File.ReadAllText(file),
                new JsonSerializerOptions { IncludeFields = true });
            Require(c.Valid(),file);
            var views = c.Perspectives();
            Require(views.Length == 6 && views[0] == (0,"QB"),"default replay view");
            var selected = new bool[6];
            foreach (var view in views)
            {
                Require(!selected[view.player],"duplicate replay view");
                selected[view.player] = true;
            }
            for (int i=2; i<views.Length; i++)
                Require(c.At(views[i-1].player,0).X <= c.At(views[i].player,0).X,"snap order");
            Require(c.target < views.Length && selected[c.target],"missing target view " + file);
            Require(c.Situation != "OTHER","unclassified replay " + file);
            Require(c.Offense != null && c.Defense != null && c.Offense != c.Defense, "teams " + file);
            string Code(Team team) => team.Code == "LAR" ? "LA" : team.Code;
            string matchup = c.offenseAway ? $"{Code(c.Offense)} at {Code(c.Defense)}" :
                $"{Code(c.Defense)} at {Code(c.Offense)}";
            Require(c.context.Contains(matchup) || c.title.Contains(matchup), "matchup " + file);
            for (int p=0; p<22; p++)
            {
                Vector2 Row(int i) => new Vector2(c.xy[44*i+2*p],c.xy[44*i+2*p+1]);
                Require(c.At(p,-1)==Row(0) && c.At(p,c.Duration+1)==Row(c.times.Length-1),"clamp");
                for (int i=c.times.Length-1; i>0; i--)
                {
                    Require(c.At(p,c.times[i])==Row(i),"seek");
                    var mid = c.At(p,(c.times[i]+c.times[i-1])/2);
                    Require(Vector2.Distance(mid,(Row(i)+Row(i-1))/2)<.0001f,"interpolate");
                }
            }
            c.times[1] = 0;
            Require(!c.Valid(),"duplicate timestamps");
            c.times[1] = .4f;
            Require(!c.Valid(),"missing frame");
        }
        Console.WriteLine($"Validated {files.Length} replay clips and reverse seeking across 22 slots.");
    }
}
