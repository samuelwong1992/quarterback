using System;
using System.Collections.Generic;
using System.Linq;

namespace Quarterback
{
    [Serializable]
    public sealed class Passing
    {
        public int Attempts, Completions, Touchdowns, Picks, Sacks;
        public float Yards, Longest;
        public float Percent => Attempts == 0 ? 0 : 100f*Completions/Attempts;
        public float Rating
        {
            get
            {
                if (Attempts == 0) return 0;
                float Part(float v) => Math.Clamp(v,0,2.375f);
                return (Part((Percent/100-.3f)*5)+Part((Yards/Attempts-3)*.25f)
                    +Part(20f*Touchdowns/Attempts)+Part(2.375f-25f*Picks/Attempts))*100/6;
            }
        }
        public void Add(Passing line)
        {
            Attempts += line.Attempts;
            Completions += line.Completions;
            Touchdowns += line.Touchdowns;
            Picks += line.Picks;
            Sacks += line.Sacks;
            Yards += line.Yards;
            Longest = Math.Max(Longest,line.Longest);
        }
    }

    [Serializable]
    public sealed class Fixture
    {
        public int Week, Host, Visitor, HomePoints, RoadPoints;
        public bool Played;
        public bool Has(int team) => Host == team || Visitor == team;
        public int Other(int team) => Host == team ? Visitor : Host;
        public int Margin(int team) => (Host == team ? 1 : -1)*(HomePoints-RoadPoints);
        public int Winner => HomePoints > RoadPoints ? Host : Visitor;
        public string Display => Team.All[Visitor].Code + (Played ? $"  {RoadPoints}  -  {HomePoints}  " : "   @   ") + Team.All[Host].Code;
    }

    [Serializable]
    public sealed class Standing
    {
        public int Wins, Losses, Ties, For, Against, DivisionPoints, ConferencePoints;
        public Passing Pass = new Passing();
        public int Played => Wins+Losses+Ties;
        public int Points => 2*Wins+Ties;
        public string Record => $"{Wins}-{Losses}-{Ties}";
        public float Merit => Pass.Yards/25 + Pass.Touchdowns*5 - Pass.Picks*4 + Wins*6 + Pass.Rating*Played/35;
    }

    [Serializable]
    public sealed class League
    {
        // Four teams per division, east, north, south and west in each conference.
        static readonly int[] Clubs = {
            3,19,21,24, 2,6,7,26, 12,13,14,30, 9,15,16,17,
            8,23,25,31, 5,10,11,20, 1,4,22,29, 0,18,27,28
        };
        public static readonly string[] Divisions = {"AFC EAST","AFC NORTH","AFC SOUTH","AFC WEST",
            "NFC EAST","NFC NORTH","NFC SOUTH","NFC WEST"};
        public static int Division(int team) => Array.IndexOf(Clubs,team)/4;
        public static string Round(int week) => week <= 18 ? $"WEEK {week}" :
            week == 19 ? "WILD CARD" : week == 20 ? "DIVISIONAL" : week == 21 ? "CONFERENCE FINAL" : "CHAMPIONSHIP";
        public List<Fixture> Schedule = new List<Fixture>();
        public Standing[] Table = new Standing[32];
        public int[] Seeds = new int[32];
        public int Week = 1, Champion = -1, Mvp = -1, Season, Seed;
        public Fixture Current(int team) => Schedule.Find(f => f.Week == Week && f.Has(team) && !f.Played);

        void Pair(int week,int host,int visitor) =>
            Schedule.Add(new Fixture { Week=week, Host=host, Visitor=visitor });

        public void Build(int season,int[] previous)
        {
            Season = season;
            for (int i=0; i<32; i++) Table[i] = new Standing();
            // Within each division, use last season's finishing order for strength-of-schedule games.
            int[] order = previous ?? Clubs;
            int Club(int div,int index) => order[4*div+(index&3)];
            for (int d=0; d<8; d++)
            for (int i=0; i<4; i++)
            {
                int team = Club(d,i);
                for (int r=1; r<=3; r++)
                {
                    int other = i^r;
                    if (i < other)
                    {
                        Pair(r,team,Club(d,other));
                        Pair(19-r,Club(d,other),team);
                    }
                }
                // Four games vs a rotating division, plus two same-place matchups.
                int mask = 1+(season-1)%3;
                int rival = d^mask;
                if (d < rival)
                    for (int j=0; j<4; j++)
                    {
                        int visitor = Club(rival,i+j);
                        if (j%2 == 0) Pair(4+j,team,visitor);
                        else Pair(4+j,visitor,team);
                    }
                int first = 1+mask%3, second = 1+first%3;
                // Orient the two same-place games around the four-division cycle.
                bool hostFirst = d%4==0 || d%4==mask;
                if (d < (d^first))
                {
                    int other = Club(d^first,i);
                    Pair(8+(d/4),hostFirst ? team : other,hostFirst ? other : team);
                }
                if (d < (d^second))
                {
                    int other = Club(d^second,i);
                    Pair(10,hostFirst ? other : team,hostFirst ? team : other);
                }
                if (d >= 4) continue;
                int opposite = (d+season-1)%4;
                for (int j=0; j<4; j++)
                {
                    int visitor = Club(4+opposite,i+j);
                    if (j%2 == 0) Pair(11+j,team,visitor);
                    else Pair(11+j,visitor,team);
                }
                int extra = Club(4+(opposite+1)%4,i);
                if (season%2 == 1) Pair(15,team,extra);
                else Pair(15,extra,team);
            }
            Schedule = Schedule.OrderBy(f=>f.Week).ToList();
        }

        public int[] Rank(IEnumerable<int> teams)
        {
            // Resolve head-to-head within tied groups, avoiding a non-transitive pairwise sort.
            var result = new List<int>();
            foreach (var group in teams.GroupBy(t=>Table[t].Points/(double)Math.Max(1,Table[t].Played))
                         .OrderByDescending(g=>g.Key))
            {
                var tied = group.ToArray();
                bool division = tied.All(t=>Division(t)==Division(tied[0]));
                int Head(int t) => tied.Length != 2 ? 0 : Schedule.Where(f=>f.Played && f.Week<=18 &&
                    f.Has(tied[0]) && f.Has(tied[1])).Sum(f=>Math.Sign(f.Margin(t)));
                result.AddRange(tied.OrderByDescending(Head)
                    .ThenByDescending(t=>division ? Table[t].DivisionPoints : 0)
                    .ThenByDescending(t=>Table[t].ConferencePoints)
                    .ThenByDescending(t=>Table[t].For-Table[t].Against)
                    .ThenByDescending(t=>Table[t].For).ThenBy(t=>t));
            }
            return result.ToArray();
        }

        public int[] DivisionOrder() => Enumerable.Range(0,8)
            .SelectMany(d=>Rank(Clubs.Skip(d*4).Take(4))).ToArray();

        public int[] Conference(int c)
        {
            var teams = Clubs.Skip(c*16).Take(16).ToArray();
            var winners = teams.GroupBy(Division).Select(g=>Rank(g)[0]).ToArray();
            return Rank(winners).Concat(Rank(teams.Except(winners))).ToArray();
        }

        public int[] Leaders() => Clubs.OrderByDescending(t=>Table[t].Merit).ToArray();

        void Final(Fixture f,int team,int points,int allowed,Passing passing)
        {
            if (team == f.Host) f.HomePoints = points;
            else f.RoadPoints = points;
            if (Week > 18) return;
            var row = Table[team];
            int credit = 1+Math.Sign(points-allowed);
            if (credit==2) row.Wins++;
            else if (credit==1) row.Ties++;
            else row.Losses++;
            row.For += points;
            row.Against += allowed;
            row.Pass.Add(passing);
            int opponent = Division(f.Other(team));
            if (Division(team)==opponent) row.DivisionPoints += credit;
            if (Division(team)/4==opponent/4) row.ConferencePoints += credit;
        }

        // Store the two clubs that exchanged each incoming receiver slot.
        // Each slot stays put for five seasons, then the next class replaces it.
        public int[] Exchanges=new int[5];
        public Team Roster(int id,int support=0)
        {
            var team=Team.ForSeason(id,Season,support);
            if(Season<=1 || Exchanges?.Length!=5) return team;
            for(int i=0;i<5;i++)
            {
                int pair=Exchanges[i];
                if(pair<=0 || pair>=1024) continue;
                int source=id==pair/32 ? pair%32 : id==pair%32 ? pair/32 : -1;
                if(source<0) continue;
                var other=Team.ForSeason(source,Season,support);
                team.Offense[i]=other.Offense[i];
                team.Receivers[i]=other.Receivers[i];
            }
            return team;
        }

        Passing BoxScore(Random rng,int offense,int defense,out int score)
        {
            var team = Roster(offense);
            var rival = Roster(defense);
            float edge = (team.Protection-rival.Rush)*.25f +
                (float)(team.Receivers.Average(r=>r.Speed)-rival.Backs.Average(r=>r.Agility))*.5f;
            var p = new Passing { Attempts=rng.Next(23,44) };
            for (int i=0; i<p.Attempts; i++)
            {
                int roll = rng.Next(100);
                if (roll < 3) p.Picks++;
                else if (roll < 68+edge)
                {
                    p.Completions++;
                    int yards = rng.Next(0,20)+(rng.Next(12)==0 ? rng.Next(10,42) : 0);
                    p.Yards += yards;
                    p.Longest = Math.Max(yards,p.Longest);
                }
            }
            p.Sacks = Math.Clamp(rng.Next(1,5)-(int)(edge/5),0,8);
            p.Touchdowns = Math.Clamp((int)(p.Yards/85)+rng.Next(-1,3)-p.Picks,0,Math.Min(7,p.Completions));
            score = p.Touchdowns*7+rng.Next(4)*3;
            return p;
        }

        void FinishWeek(int user)
        {
            var rng = new Random(unchecked(Seed+Season*1009+Week));
            foreach (var f in Schedule.Where(f=>f.Week==Week && !f.Played))
            {
                if (f.Has(user)) throw new InvalidOperationException("A user game requires a final score.");
                var home = BoxScore(rng,f.Host,f.Visitor,out int a);
                var away = BoxScore(rng,f.Visitor,f.Host,out int b);
                if (Week>18 && a==b) { if (rng.Next(2)==0) a+=3; else b+=3; }
                Final(f,f.Host,a,b,home);
                Final(f,f.Visitor,b,a,away);
                f.Played=true;
            }
            Week++;
            if (Week==19)
            {
                Mvp = Leaders()[0];
                for (int c=0; c<2; c++)
                {
                    int[] seeds = Conference(c);
                    for (int i=0; i<7; i++) Seeds[seeds[i]]=i+1;
                    for (int i=1; i<=3; i++) Pair(19,seeds[i],seeds[7-i]);
                }
            }
            else if (Week==20 || Week==21)
            {
                for (int c=0; c<2; c++)
                {
                    var alive = Schedule.Where(f=>f.Week==Week-1 && Division(f.Host)/4==c)
                        .Select(f=>f.Winner).OrderBy(t=>Seeds[t]).ToList();
                    if (Week==20) alive.Insert(0,Clubs.Single(t=>Seeds[t]==1 && Division(t)/4==c));
                    for (int i=0; i<alive.Count/2; i++) Pair(Week,alive[i],alive[alive.Count-1-i]);
                }
            }
            else if (Week==22)
            {
                var winners = Schedule.Where(f=>f.Week==21).Select(f=>f.Winner).ToArray();
                Pair(22,winners[0],winners[1]);
            }
            else if (Week==23) Champion=Schedule.Last().Winner;
        }

        internal int Complete(int user,Match match,Passing line)
        {
            var before=Table.Select(x=>Career.Production(x.Pass)).ToArray();
            var f = Current(user);
            Final(f,user,match.Score,match.AwayScore,line);
            Final(f,f.Other(user),match.AwayScore,match.Score,match.OpponentLine);
            f.Played=true;
            FinishWeek(user);
            // Grade this week before advancing a possible bye.
            int leader=Enumerable.Range(0,32).OrderByDescending(i=>Career.Production(Table[i].Pass)-before[i]).First();
            while (Champion<0 && Current(user)==null) FinishWeek(user);
            return leader;
        }
    }
}
