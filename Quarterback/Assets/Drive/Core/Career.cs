using System;
using System.Collections.Generic;
using System.Linq;

namespace Quarterback
{
    [Serializable]
    public sealed class SeasonSummary
    {
        public int Year, Club, Champion, Mvp, Wins, Losses, Ties;
        public Passing Stats;
        public string Result;
    }

    [Serializable]
    public sealed partial class Career
    {
        public static readonly string[] Styles = {"Field General","Gunslinger","Precision Passer",
            "Quick Release","Pocket Commander","Balanced"};
        public static readonly string[] Attributes = {"Throw power","Short accuracy","Medium accuracy",
            "Deep accuracy","Release speed","Under pressure","Touch"};
        static readonly int[,] Initial = {
            {76,80,82,72,77,78,79}, {92,72,76,85,75,70,69},
            {74,88,85,73,76,75,87}, {76,86,78,69,91,81,76},
            {82,77,81,77,72,90,73}, {80,79,79,76,78,77,78}
        };
        public int Version = 2, TeamIndex = -1, Season = 1, Number = 12, Style = 5;
        public string Name = "Rookie", Last = "", Result = "";
        public bool LeftHanded, Retired, Eleven = true;
        public int Games, Victories, Titles, Awards, XP, Points, LastXP, XPTenths;
        public int[] Skills = new int[Attributes.Length], Chemistry = new int[5], Catches = new int[5];
        public Passing Total = new Passing(), Postseason = new Passing(), Best = new Passing();
        public List<Passing> GameLog = new List<Passing>();
        public List<SeasonSummary> History = new List<SeasonSummary>();
        public League League = new League();
        public bool Finished => League.Champion >= 0;
        public int Opponent => League.Current(TeamIndex)?.Other(TeamIndex) ?? -1;
        public int Overall => (Skills.Sum()+Skills.Length/2)/Skills.Length;
        [NonSerialized] Team[] rosters;
        public Team Club(int team)
        {
            rosters ??= new Team[32];
            return rosters[team] ??= League.Roster(team,team==TeamIndex ? Investment : 0);
        }
        public int WeeklyTarget => (League.Week-1)%3;
        public string Objective => WeeklyTarget switch
        {
            0 => "Throw 2 touchdowns",
            1 => "Pass for 250 yards",
            _ => "Win without a pick"
        };
        public bool MetGoal;
        public bool Road => !Finished && League.Current(TeamIndex).Visitor==TeamIndex;
        public Standing RecordRow => League.Table[TeamIndex];
        public int Legacy => Titles*1000+Awards*500+Victories*10+Total.Touchdowns+(int)(Total.Yards/100);
        public int Accuracy(float depth) => Skills[depth<10 ? 1 : depth<20 ? 2 : 3];
        public double Windup => .37-(Skills[4]-80)*.0045;
        public float Velocity => 1+(Skills[0]-80)*.008f;

        // JsonUtility can return a partially populated object even when the JSON parses.
        // Reject broken cross-references before a menu indexes a roster or game log.
        public bool IsValidSave()
        {
            bool ClubId(int id) => id>=0 && id<Team.All.Length;
            if (Version!=2 || !ClubId(TeamIndex) || Season<1 || Style<0 || Style>=Styles.Length ||
                string.IsNullOrWhiteSpace(Name) || Skills?.Length!=Attributes.Length || Skills.Any(x=>x<1 || x>99) ||
                Catches?.Length!=5 || Chemistry?.Length!=5 || Chemistry.Any(x=>x<0 || x>99) ||
                Total==null || Postseason==null || Best==null || GameLog==null || GameLog.Any(p=>p==null) ||
                History==null || History.Any(h=>h==null || h.Stats==null || !ClubId(h.Club) ||
                    !ClubId(h.Mvp) || !ClubId(h.Champion))) return false;

            var l=League;
            if (l==null || l.Season!=Season || l.Week<1 || l.Week>23 || l.Schedule==null ||
                l.Table?.Length!=32 || l.Seeds?.Length!=32 || l.Table.Any(t=>t?.Pass==null) ||
                (l.Week>18 ? !ClubId(l.Mvp) : l.Mvp!=-1) ||
                (l.Week==23 ? !ClubId(l.Champion) : l.Champion!=-1)) return false;

            var booked=new bool[23,32];
            int logged=0;
            foreach (var f in l.Schedule)
            {
                if (f==null || f.Week<1 || f.Week>22 || !ClubId(f.Host) || !ClubId(f.Visitor) ||
                    f.Host==f.Visitor || booked[f.Week,f.Host] || booked[f.Week,f.Visitor] ||
                    f.Played!=(f.Week<l.Week) || (f.Week>18 && f.Week>l.Week)) return false;
                booked[f.Week,f.Host]=booked[f.Week,f.Visitor]=true;
                if (f.Played && f.Has(TeamIndex)) logged++;
            }
            int expected = l.Week<=18 ? 272 : l.Week==19 ? 278 : l.Week==20 ? 282 : l.Week==21 ? 284 : 285;
            return l.Schedule.Count==expected && logged==GameLog.Count && (Finished || Opponent>=0);
        }

        public void SetStyle(int style)
        {
            if (TeamIndex>=0) return;
            Style=style;
            for (int i=0; i<Skills.Length; i++) Skills[i]=Initial[style,i];
        }

        public void Sign(int team)
        {
            if (TeamIndex>=0 || team<0 || team>=Team.All.Length) throw new InvalidOperationException();
            SetStyle(Style);
            TeamIndex=team;
            League.Build(Season,null);
        }

        public int Cost(int index)
        {
            int value=Skills[index];
            return value>=99 ? 0 : value>=95 ? 12 : value>=90 ? 8 : value>=85 ? 5 : value>=80 ? 3 : value>=70 ? 2 : 1;
        }

        public bool Upgrade(int index)
        {
            int cost=Cost(index);
            if (Retired || cost==0 || Points<cost) return false;
            Points-=cost;
            Skills[index]++;
            return true;
        }

        public bool Record(Match match)
        {
            if (Retired || Finished || !match.Finalized || match.Remaining>0 || match.Watching || match.Career!=this ||
                match.Season!=Season || match.Week!=League.Week || match.Home.Code!=Team.All[TeamIndex].Code ||
                match.Away.Code!=Team.All[Opponent].Code || (League.Week>18 && match.Score==match.AwayScore)) return false;
            var line = new Passing { Attempts=match.Attempts, Completions=match.Completions, Picks=match.Picks,
                Touchdowns=match.Touchdowns, Sacks=match.Sacks, Yards=match.Yards, Longest=match.Longest };
            int week=League.Week;
            bool win=match.Score>match.AwayScore;
            Last=$"{match.Home.Code} {match.Score} - {match.AwayScore} {match.Away.Code}";
            MetGoal=WeeklyTarget switch
            {
                0 => line.Touchdowns>=2,
                1 => line.Yards>=250,
                _ => win && line.Picks==0
            };
            int opponent=Opponent;
            int leader=League.Complete(TeamIndex,match,line);
            Chronicle(opponent,week,line,match,leader);
            Games++;
            if (win) Victories++;
            Total.Add(line);
            GameLog.Add(line);
            if (week>18) Postseason.Add(line);
            Best.Yards=Math.Max(Best.Yards,line.Yards);
            Best.Touchdowns=Math.Max(Best.Touchdowns,line.Touchdowns);
            Best.Completions=Math.Max(Best.Completions,line.Completions);
            for (int i=0; i<5; i++)
            {
                Catches[i]+=match.Receptions[i];
                Chemistry[i]=Math.Min(99,Chemistry[i]+Math.Min(6,match.Receptions[i]));
            }
            LastXP=50+(MetGoal ? 50 : 0)+(win ? 100 : 0)+25*line.Touchdowns+10*Math.Max(0,(int)line.Yards/50)
                +(line.Attempts>=10 && line.Percent>=70 ? 40 : 0)+(line.Attempts>=10 && line.Picks==0 ? 30 : 0)
                +(win && week>18 ? 150 : 0);
            if (week<=18 && League.Week>18 && League.Mvp==TeamIndex) { Awards++; LastXP+=750; }
            if (Finished)
            {
                if (League.Champion==TeamIndex) { Titles++; LastXP+=500; Result="Champions"; }
                else Result=week<=18 ? "Missed playoffs" : "Out in "+Quarterback.League.Round(week).ToLowerInvariant();
                History.Add(new SeasonSummary { Year=Season, Club=TeamIndex, Champion=League.Champion,
                    Mvp=League.Mvp, Wins=RecordRow.Wins, Losses=RecordRow.Losses, Ties=RecordRow.Ties,
                    Stats=RecordRow.Pass, Result=Result });
            }
            // Carry half points forward so odd touchdown totals never lose XP.
            int tenths=LastXP*7+XPTenths;
            LastXP=tenths/10;
            XPTenths=tenths%10;
            XP+=LastXP;
            Points+=XP/100;
            XP%=100;
            return true;
        }

        public void NextSeason(int team,int recruit=0)
        {
            if (!Finished || Retired || recruit<0 || recruit>2 || team<0 || team>=32) return;
            RestoreOffice();
            int incoming=(Season-1)%5;
            var exchanges=League.Exchanges?.Length==5 ? (int[])League.Exchanges.Clone() : new int[5];
            exchanges[incoming]=recruit==0 ? 0 : team*32+(team+recruit)%32;
            string outgoing=Club(team).Offense[incoming];
            if (team!=TeamIndex)
            {
                TeamIndex=team;
                Array.Clear(Chemistry,0,5);
                Array.Clear(Catches,0,5);
            }
            else
            {
                int departed=(Season-1)%5;
                Chemistry[departed]=Catches[departed]=0;
            }
            rosters=null;
            MetGoal=false;
            int[] order=League.DivisionOrder();
            Season++;
            League=new League { Seed=League.Seed, Exchanges=exchanges };
            League.Build(Season,order);
            var club=Club(team);
            bool draft=Team.Age(Season,incoming)==21;
            Publish($"{club.Code}   {outgoing} {(draft ? "retires" : "leaves")}   •   {(draft ? "Drafted" : "Signed")} {club.Offense[incoming]}");
            Publish($"{club.Code}   New defender {club.Defense[incoming]}   •   OL {club.Protection} / Rush {club.Rush}");
            GameLog.Clear();
            Postseason=new Passing();
            Result=Last="";
            LastXP=0;
        }
    }
}
