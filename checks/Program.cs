using System;
using System.Linq;
using System.Numerics;
using Quarterback;

if (args.Length > 0 && args[0] == "--career") { CareerChecks.Run(); return; }

if (args.Length == 0 || args[0] != "--measure")
{
    ReplayChecks.Run();
    DriveChecks.Run();
    return;
}

// Diagnostic input bypasses visibility, like the regression matrix.
foreach (var (play, receiver, shell, depth) in new[] {
    (0,1,0,4), (8,2,0,10), (9,2,0,12), (5,0,2,3), (6,0,0,10), (6,0,2,10),
    (1,0,0,5), (1,0,0,10), (1,0,0,20) })
{
    var game = new Game(1);
    game.Start();
    game.Select(play,(Coverage)shell);
    game.Snap();
    var route = game.Routes[receiver];
    float time = route.BreakTime;
    if (play == 1)
    {
        float hi = route.Duration;
        for (int i = 0; i < 24; i++)
        {
            float mid = (time+hi)/2;
            if (route.At(mid).Y < 20+depth) time = mid;
            else hi = mid;
        }
    }
    route.Sample(time,out var velocity);
    Console.Write($"{Playbook.Names[play]} #{receiver+1} Cover {shell} {depth} yd {time:F3}s {velocity.Length():F2} yd/s");
    foreach (float offset in new[]{ 0,.25f,.5f,1 })
    {
        game.AdvanceTo(time+offset);
        float gap = game.Defense.Players.Min(v => Vector2.Distance(v,game.Receivers[receiver]));
        Console.Write($"  +{offset:F2}s {gap:F2} yd");
    }
    Console.WriteLine();
}

int plays = args.Contains("--classic") ? 10 : Playbook.Names.Length;
var caught = new bool[plays,5];
int attempts = 0, completions = 0, interceptions = 0, touchdowns = 0;
foreach (double press in new[]{ .25,.85,1.65,2.45,4.55,Gesture.Clock-Gesture.Windup })
{
    int[] outcomes = new int[8];
    double yards = 0;
    int catches = 0;
    for (int p = 0; p < plays; p++)
    for (int c = 0; c < 6; c++)
    for (int r = 0; r < 5; r++)
    for (int k = 0; k < 3; k++)
    {
        var game = new Game(1000*p+100*c+10*r+k);
        game.Start();
        game.Select(p,(Coverage)c);
        game.Snap();
        game.AdvanceTo(press);
        game.Throw.Press(r,1,game.Time,true);
        if (k < 2) game.Throw.Lift(1);
        if (k == 1) game.Throw.Press(r,2,press+.1,true);
        game.AdvanceTo(press+Gesture.Windup);
        // Stop within one tick of possession, before the first running step.
        while (game.State == Phase.Flight && game.Time < 13) game.Advance(.002);
        float catchSpot = Math.Min(100,game.Ball.Y);
        game.AdvanceTo(22);
        if (game.State != Phase.Resolution) throw new Exception("Unresolved play");
        attempts++;
        outcomes[(int)game.Drive.Last]++;
        if (game.Drive.Last < Outcome.Tackle) continue;
        caught[p,r] = true;
        catches++;
        yards += game.Drive.Spot-catchSpot;
    }
    completions += catches;
    interceptions += outcomes[(int)Outcome.Interception];
    touchdowns += outcomes[(int)Outcome.Touchdown];
    Console.WriteLine($"{press:F2}s outcomes in enum order {string.Join(", ",outcomes)}  catches {catches}  YAC {yards/catches:F2}");
}
Console.WriteLine($"{plays} plays: {completions}/{attempts} complete ({100.0*completions/attempts:F2}%), " +
    $"{interceptions} interceptions, {touchdowns} touchdowns");
for (int p = 0; p < plays; p++)
for (int r = 0; r < 5; r++)
    if (!caught[p,r]) Console.WriteLine($"No catch for {Playbook.Names[p]} #{r+1}");
