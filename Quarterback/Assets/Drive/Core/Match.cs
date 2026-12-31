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
            Timeouts=2;
            Stopped=false;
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
        public bool SecondHalfKick { get; private set; }
        public int PuntEnd { get; private set; }
        public bool Punted, Missed, GoTwo, Hurry, Stopped;
        public bool Conversion { get; internal set; }
        public string ConversionResult="";
        public int Timeouts=3, Bonus, Safeties;
        public float Lost;
        public Weather Conditions;
        public int Wind;
        public bool Night;
        public Coverage Preferred => (Coverage)((Away.Rush+Away.Protection)%6);
        public int Quarter => Overtime>0 ? 5 : Math.Clamp(5-(int)Math.Ceiling(Remaining/150),1,4);
        public int PeriodClock => (int)Math.Ceiling(Overtime>0 ? Remaining : Remaining-(4-Quarter)*150);
        public string Period => Overtime>0 ? "OT"+Overtime : "Q"+Quarter;
        public double KickOdds(float spot,bool away=false) => Math.Clamp(.97-Math.Pow((100-spot)/50,3)*.8-
            (Conditions==Weather.Wind ? .13 : Conditions==Weather.Rain || Conditions==Weather.Snow ? .06 : 0)
            +((away ? Away : Home).Protection-82)*.002,.08,.99);
        public bool CanTimeout => Timeouts>0 && !Stopped && !Watching && !Conversion && !Finalized;
        public void Timeout()
        {
            if (!CanTimeout) return;
            Timeouts--;
            Stopped=true;
        }
        internal void AfterPlay(Outcome outcome,bool atBreak=false)
        {
            Stopped=outcome!=Outcome.Sack && outcome!=Outcome.Tackle && outcome!=Outcome.Kneel;
            if (outcome==Outcome.Kneel && !atBreak)
            {
                double stop=Overtime>0 ? 0 : Remaining>450 ? 450 : Remaining>420 ? 420 :
                    Remaining>300 ? 300 : Remaining>150 ? 150 : Remaining>120 ? 120 : 0;
                Tick(Math.Min(35,Remaining-stop));
            }
        }
        public int Score => Touchdowns*7 + FieldGoals*3+Bonus;
        public int AwayScore => AwayTouchdowns*7 + AwayFieldGoals*3+Safeties*2;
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

        internal void BeginDrive()
        {
            SecondHalfKick=false;
            Kicked=Punted=Missed=GoTwo=false;
            Stopped=true;
            ConversionResult="";
        }
        void Clock(double next)
        {
            if (Overtime==0 && Remaining>300 && next<=300) Timeouts=3;
            Remaining=Math.Max(0,next);
        }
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
                Clock(Remaining-seconds);
                return;
            }
            elapsed += seconds;
            while (Visible < feed.Count && elapsed >= Playback*Visible/feed.Count)
                Clock(feed[Visible++].clock);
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
            PuntEnd=Math.Min(109,(int)drive.Spot+43);
            if (kick && !Missed) FieldGoals++;
            else if (drive.Last==Outcome.Safety) Safeties++;
            else if (drive.Last == Outcome.Touchdown) Touchdowns++;
            else if (drive.Last == Outcome.Interception) Picks++;

            if (Remaining == 0 || Remaining==300) return;
            OpponentPossession(drive,kick,random,pickSpot);
        }

        internal void ReceiveKickoff(Random random)
        {
            BeginDrive();
            SecondHalfKick=true;
            OpponentPossession(null,false,random,0);
        }

        void OpponentPossession(Series drive,bool kick,Random random,float pickSpot)
        {
            Watching = true;
            elapsed = Visible = 0;
            feed.Clear();
            pending = Reply.NoScore;
            nextSpot = 20;
            double clock = Remaining;
            double floor=Remaining>300 ? 300 : 0;
            int spot = 20;
            if (Punted)
            {
                int end=(int)drive.Spot+random.Next(34,54);
                PuntEnd=Math.Min(109,end);
                spot=end>=100 ? 20 : 100-end;
            }
            else if (Missed) spot=Math.Clamp(107-(int)drive.Spot,20,99);
            else if (drive!=null && !kick && drive.Last != Outcome.Touchdown && drive.Last != Outcome.Safety)
            {
                float turnover = drive.Last == Outcome.Interception ? pickSpot : drive.Spot;
                if (turnover < 100) spot = Math.Clamp(100-(int)Math.Round(turnover),1,99);
            }
            int marker = Math.Min(100,spot+10), down = 1;
            void Add(string description)
            {
                int quarter=Overtime>0 ? 5 : Math.Clamp(5-(int)Math.Ceiling((clock+.00001)/150),1,4);
                int t = (int)Math.Ceiling(quarter==5 ? clock : clock-(4-quarter)*150);
                feed.Add((clock, $"{(quarter==5 ? "OT" : "Q"+quarter)} {t/60}:{t%60:00}    {down} & {marker-spot}    {(spot <= 50 ? "Own "+spot : "Opp "+(100-spot))}    {description}"));
            }
            while (clock > floor)
            {
                bool kickNow = spot >= 70 && (down == 4 || clock-floor <= 10) && Score-AwayScore <= 3;
                bool punt = down == 4 && spot < 70 && (clock-floor > 60 || AwayScore >= Score);
                int duration = kickNow ? 4 : random.Next(4,9);
                if (clock-floor < duration)
                {
                    clock = floor;
                    Add("Time expired");
                    break;
                }
                clock -= duration;
                if (kickNow)
                {
                    bool good=random.NextDouble()<KickOdds(spot,true);
                    if (good) pending=Reply.FieldGoal;
                    else nextSpot=Math.Clamp(107-spot,20,99);
                    Add($"{117-spot}-yard field goal   "+(good ? "+3" : "Missed"));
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
                if (gain != 0) clock = Math.Max(floor,clock-(clock-floor <= 60 ? 5 : random.Next(12,23)));
                if (clock == floor) Add("Time expired");
            }
        }
    }
}
