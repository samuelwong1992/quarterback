using System;
using System.Linq;
using System.Collections.Generic;

namespace Quarterback
{
    [Serializable]
    public sealed class SeriesHistory
    {
        public int Wins,Losses,Ties,PlayoffWins,PlayoffGames,Streak;
        public Passing Line=new Passing();
        public string Last;
        public string Record=>$"{Wins}-{Losses}-{Ties}";
    }

    public sealed partial class Career
    {
        public int Annual=5, Years=1, Investment, Earnings;
        public int WeeklyAwards, RookieAwards, OffensiveAwards, AllPro, FinalsMvp;
        public List<string> Stories=new List<string>();
        public SeriesHistory[] Series=new SeriesHistory[32];
        public int[] LegacyScores=new int[32];

        public void RestoreOffice()
        {
            Stories??=new List<string>();
            if(Series?.Length!=32) Series=new SeriesHistory[32];
            if(LegacyScores?.Length!=32) LegacyScores=new int[32];
        }

        public int Offer(int team,int plan)
        {
            int market=10+(Overall-70)+Math.Min(10,Titles*2+Awards)+
                (17-League.Table[team].Wins)/3;
            return Math.Max(2,market+(plan==0 ? -8 : plan==1 ? 0 : 7));
        }

        public static int Support(int plan)=>plan==0 ? 8 : plan==1 ? 0 : -6;

        public void Accept(int team,int plan,int recruit=0)
        {
            if(!Finished || Retired || Years>0 || plan<0 || plan>2 || recruit<0 || recruit>2 || team<0 || team>=32) return;
            Annual=Offer(team,plan);
            Years=plan==1 ? 1 : 2;
            Investment=Support(plan);
            NextSeason(team,recruit);
            Publish($"{Name} signs with {Team.All[team].Code} for ${Annual*Years}M over {Years} yr");
        }

        public bool Hall=>Titles>=3 || Awards>=3 || Legacy>=6500;
        public static float Production(Passing p)=>p.Yards+60*p.Touchdowns-50*p.Picks;
        void Publish(string text)
        {
            Stories.Insert(0,$"S{Season}   {text}");
            if(Stories.Count>32) Stories.RemoveAt(32);
        }

        void Chronicle(int opponent,int week,Passing line,Match m,int top)
        {
            RestoreOffice();
            var r=Series[opponent]??=new SeriesHistory();
            int result=m.Score.CompareTo(m.AwayScore);
            if(result>0) r.Wins++;
            else if(result<0) r.Losses++;
            else r.Ties++;
            if(week>18) { r.PlayoffGames++; if(result>0) r.PlayoffWins++; }
            r.Streak=Math.Sign(r.Streak)==result ? r.Streak+result : result;
            r.Line??=new Passing();
            r.Last=Last;
            r.Line.Add(line);
            string angle=Math.Abs(r.Streak)>=3 ? $"{Math.Abs(r.Streak)} straight {(result>0 ? "wins" : "losses")} vs {m.Away.Code}" :
                line.Yards>Best.Yards ? $"New personal best • {line.Yards:0} yd" :
                result>0 && m.Score-m.AwayScore<=3 ? "Narrow escape" : $"{line.Touchdowns} TD / {line.Picks} INT";
            Publish($"{Quarterback.League.Round(week)}   {Last}    {angle}");
            var table=League.Table;
            if(week<=18)
            {
                if(top==TeamIndex && line.Attempts>0) WeeklyAwards++;
                Publish($"Week {week} passing honors   •   {(top==TeamIndex ? Name : Team.All[top].Name)}");
                if(League.Week>18)
                {
                    int rank=table.Count(t=>Production(t.Pass)>Production(RecordRow.Pass));
                    if(rank==0) OffensiveAwards++;
                    if(rank<2) AllPro++;
                    if(Season==1 && rank<8) RookieAwards++;
                    Publish($"League MVP   •   {(League.Mvp==TeamIndex ? Name : Team.All[League.Mvp].Name)}");
                }
            }
            if(!Finished) return;
            Earnings+=Annual;
            Years=Math.Max(0,Years-1);
            if(League.Champion==TeamIndex && line.Touchdowns>line.Picks) FinalsMvp++;
            Publish($"{Team.All[League.Champion].Name} win the championship");
            for(int i=0;i<32;i++)
            {
                if(i==TeamIndex) continue;
                var t=table[i];
                LegacyScores[i]+=t.Wins*10+t.Pass.Touchdowns+(int)(t.Pass.Yards/100)
                    +(League.Champion==i ? 1000 : 0)+(League.Mvp==i ? 500 : 0);
            }
        }
    }
}
