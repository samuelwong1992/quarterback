using System;
using System.Collections.Generic;

namespace Quarterback
{
    public enum Reply { Touchdown, FieldGoal, NoScore, Interception }

    public sealed class Match
    {
        public readonly Team Home, Away;
        public readonly Career Career;
        public readonly int Week, Season;
        public readonly int[] Receptions = new int[5];
        public readonly Passing OpponentLine = new Passing();
        public int Overtime { get; private set; }
        public bool Started { get; internal set; }
        public bool Finalized { get; internal set; }
        internal bool ExtendTie()
        {
            if (Week<=18 || Remaining>0 || Score!=AwayScore || Watching) return false;
            Started=false;
            Overtime++;
            Remaining=120;
            return true;
        }
        public const int Duration = 600;
        public double Remaining { get; private set; } = Duration;
        public int Touchdowns, FieldGoals, Picks, Drives;
        public int AwayTouchdowns, AwayFieldGoals, AwayPicks;
        public int Plays, Attempts, Completions, Sacks;
        public float Yards, Longest;
        public int Score => Touchdowns*7 + FieldGoals*3;
        public int AwayScore => AwayTouchdowns*7 + AwayFieldGoals*3;
        public Reply LastReply { get; private set; }
        public int NextSpot { get; private set; } = 20;
        public bool Kicked { get; private set; }
        public string Result => Score == AwayScore ? "TIE" : Score > AwayScore ? "VICTORY" : "DEFEAT";

        public Match(Team home, Team away, Career career = null)
        {
            if (home == away || home == null || away == null) throw new ArgumentException();
            Career=career;
            Week=career?.League.Week ?? 0;
            Season=career?.Season ?? 0;
            Home = career==null ? home : career.Club(Array.IndexOf(Team.All,home));
            Away = career==null ? away : career.Club(Array.IndexOf(Team.All,away));
        }

        internal void BeginDrive() => Kicked = false;
        readonly List<(double clock, string text)> feed = new();
        double elapsed;
        Reply pending;
        int nextSpot;
        public int Visible { get; private set; }
        public string Line(int i) => feed[i].text;
        public bool Watching { get; private set; }
        public double Playback => Math.Clamp(feed.Count*.85,4,8);

        internal void Tick(double seconds)
        {
            if (!Watching)
            {
                Remaining = Math.Max(0,Remaining-seconds);
                return;
            }
            elapsed += seconds;
            while (Visible < feed.Count && elapsed >= Playback*Visible/feed.Count)
                Remaining = feed[Visible++].clock;
            if (elapsed < Playback) return;
            Watching = false;
            LastReply = pending;
            NextSpot = nextSpot;
            if (pending == Reply.Touchdown) AwayTouchdowns++;
            if (pending == Reply.FieldGoal) AwayFieldGoals++;
            if (pending == Reply.Interception) AwayPicks++;
        }

        internal void Record(Series drive)
        {
            Plays += drive.Plays;
            Attempts += drive.Attempts;
            Completions += drive.Completions;
            Sacks += drive.Sacks;
            Yards += drive.TotalYards;
            Longest = Math.Max(Longest,drive.Longest);
        }

        internal void EndDrive(Series drive, bool kick, Random random, float pickSpot = 0)
        {
            Record(drive);
            Drives++;
            Kicked = kick;
            if (kick) FieldGoals++;
            else if (drive.Last == Outcome.Touchdown) Touchdowns++;
            else if (drive.Last == Outcome.Interception) Picks++;

            if (Remaining == 0) return; // No time for an opposing possession.
            Watching = true;
            elapsed = Visible = 0;
            feed.Clear();
            pending = Reply.NoScore;
            nextSpot = 20;
            double clock = Remaining;
            int spot = 20;
            if (!kick && drive.Last != Outcome.Touchdown && drive.Last != Outcome.Safety)
            {
                float turnover = drive.Last == Outcome.Interception ? pickSpot : drive.Spot;
                if (turnover < 100) spot = Math.Clamp(100-(int)Math.Round(turnover),1,99);
            }
            int marker = Math.Min(100,spot+10), down = 1;
            void Add(string description)
            {
                int t = (int)Math.Ceiling(clock);
                feed.Add((clock, $"{t/60}:{t%60:00}    {down} & {marker-spot}    {(spot <= 50 ? "Own "+spot : "Opp "+(100-spot))}    {description}"));
            }
            while (clock > 0)
            {
                bool kickNow = spot >= 70 && (down == 4 || clock <= 10) && Score-AwayScore <= 3;
                bool punt = down == 4 && spot < 70 && (clock > 60 || AwayScore >= Score);
                int duration = kickNow ? 4 : random.Next(4,9);
                if (clock < duration)
                {
                    clock = 0;
                    Add("Time expired");
                    break;
                }
                clock -= duration;
                if (kickNow)
                {
                    pending = Reply.FieldGoal;
                    Add($"{117-spot}-yard field goal   +3");
                    break;
                }
                if (punt)
                {
                    nextSpot = spot+43 >= 100 ? 20 : 100-spot-43;
                    Add("Punt");
                    break;
                }
                int i = random.Next(5);
                Ratings wr = Away.Receivers[i], db = Home.Backs[i];
                int roll = random.Next(100);
                OpponentLine.Attempts++;
                if (roll < 3)
                {
                    OpponentLine.Picks++;
                    pending = Reply.Interception;
                    nextSpot = 100-Math.Min(99,spot+random.Next(2,18));
                    Add("Intercepted by "+Home.Defense[i].Substring(Home.Defense[i].IndexOf(' ')+1));
                    break;
                }
                int gain = 0;
                if (roll < 9+(Home.Rush-Away.Protection)/6)
                {
                    OpponentLine.Sacks++;
                    OpponentLine.Attempts--;
                    gain = -Math.Min(spot-1,random.Next(2,8));
                    Add($"Sack for {gain} yards");
                }
                else if (roll < 35+(db.Agility-wr.Agility)/3) Add("Incomplete pass");
                else
                {
                    gain = Math.Clamp(random.Next(3,18)+(wr.Speed-db.Speed+wr.Acceleration-db.Acceleration)/6,1,100-spot);
                    OpponentLine.Completions++;
                    OpponentLine.Yards+=gain;
                    OpponentLine.Longest=Math.Max(OpponentLine.Longest,gain);
                    if (spot+gain==100) OpponentLine.Touchdowns++;
                    Add($"Pass to {Away.Offense[i].Substring(3)}  +{gain} yd"+(spot+gain == 100 ? "   TD +7" : ""));
                }
                spot += gain;
                if (spot == 100) { pending = Reply.Touchdown; break; }
                if (spot >= marker) { down = 1; marker = Math.Min(100,spot+10); }
                else if (++down > 4) { nextSpot = 100-spot; break; }
                // Hurry up inside the last minute. Incompletions stop the clock.
                if (gain != 0) clock = Math.Max(0,clock-(clock <= 60 ? 5 : random.Next(12,23)));
                if (clock == 0) Add("Time expired");
            }
        }
    }
}
