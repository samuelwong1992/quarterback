using System;

namespace Quarterback
{
    public enum Reply { Touchdown, FieldGoal, NoScore, Interception }

    public sealed class Match
    {
        public readonly Team Home, Away;
        public double Remaining { get; private set; } = 300;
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

        public Match(Team home, Team away)
        {
            if (home == away || home == null || away == null) throw new ArgumentException();
            Home = home;
            Away = away;
        }

        internal void BeginDrive() => Kicked = false;
        internal void Tick(double seconds) => Remaining = Math.Max(0,Remaining-seconds);
        public static Reply Simulate(int roll) => roll < 50 ? Reply.Touchdown :
            roll < 80 ? Reply.FieldGoal : roll < 95 ? Reply.NoScore : Reply.Interception;

        internal void Record(Series drive)
        {
            Plays += drive.Plays;
            Attempts += drive.Attempts;
            Completions += drive.Completions;
            Sacks += drive.Sacks;
            Yards += drive.TotalYards;
            Longest = Math.Max(Longest,drive.Longest);
        }

        internal void EndDrive(Series drive, bool kick, Random random)
        {
            Record(drive);
            Drives++;
            Kicked = kick;
            if (kick) FieldGoals++;
            else if (drive.Last == Outcome.Touchdown) Touchdowns++;
            else if (drive.Last == Outcome.Interception) Picks++;

            if (Remaining == 0) return; // No time for an opposing possession.
            LastReply = Simulate(random.Next(100));
            NextSpot = 20;
            switch (LastReply)
            {
                case Reply.Touchdown: AwayTouchdowns++; break;
                case Reply.FieldGoal: AwayFieldGoals++; break;
                case Reply.Interception:
                    AwayPicks++;
                    // Opponent advances from its 20. Mirror the pick into our coordinates.
                    NextSpot = 100-random.Next(20,100);
                    break;
            }
        }
    }
}
