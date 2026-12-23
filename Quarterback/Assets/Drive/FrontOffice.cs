using System.Linq;
using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        int desk,recruit;
        void FrontOffice()
        {
            var c=career;
            void Row(int i,string line,bool highlight=false)=>
                TextAt(CellAt(0,1,73+i*47,43),line,highlight ? 19 : 17,highlight ? Accent : Ice);
            if(sheet==Sheet.Offers)
            {
                TitleBar(Team.All[selectedTeam].Name,CloseSheet);
                int slot=(c.Season-1)%5;
                bool locked=c.Years>0;
                Row(0,Team.Age(c.Season+1,slot)==21 ? "Choose your rookie" : "Choose a free agent");
                for(int i=0;i<3;i++)
                {
                    int choice=i;
                    var prospect=Team.ForSeason((selectedTeam+i)%32,c.Season+1);
                    Key(CellAt(i,3,123,52),prospect.Offense[slot],()=>recruit=choice,recruit==i);
                }
                var wr=Team.ForSeason((selectedTeam+recruit)%32,c.Season+1);
                var grade=wr.Receivers[slot];
                TextAt(CellAt(0,1,181,36),$"{wr.Role(slot)}    /    {grade.Speed} speed    {grade.Acceleration} burst    {grade.Agility} agility",17,Ice);
                if(locked)
                {
                    Row(4,$"${c.Annual}M   •   {c.Years} year remaining");
                    Key(CellAt(1,3,355,65),"NEXT SEASON",()=>{
                        c.NextSeason(c.TeamIndex,recruit);
                        SaveCareer();
                        CloseSheet();
                    },true);
                    return;
                }
                TextAt(CellAt(0,1,219,30),"Higher salary leaves less for receivers and protection",15,Muted);
                string[] deals={"Team discount • 2 years","Flexible • 1 year","Top dollar • 2 years"};
                for(int i=0;i<3;i++)
                {
                    int plan=i;
                    var t=Team.ForSeason(selectedTeam,c.Season+1,Career.Support(i));
                    if(recruit!=0) t.Receivers[slot]=Team.ForSeason((selectedTeam+recruit)%32,c.Season+1,Career.Support(i)).Receivers[slot];
                    Key(CellAt(0,1,257+87*i,71),$"{deals[i]}    ${c.Offer(selectedTeam,i)}M / yr    •    OL {t.Protection}    WR speed {t.Receivers.Average(x=>x.Speed):0}",()=>{
                        c.Accept(selectedTeam,plan,recruit);
                        SaveCareer();
                        tab=page=scoreWeek=0;
                        careerView=CareerView.Hub;
                        CloseSheet();
                    });
                }
                return;
            }
            if(sheet==Sheet.Press)
            {
                TitleBar("LEAGUE WIRE",CloseSheet);
                Row(0,$"${c.Annual}M / yr     •     {c.Years} yr left     •     ${c.Earnings}M earned",true);
                if(c.Stories.Count==0) Row(2,"Game reports will appear after your first final.");
                for(int i=0;i<7 && desk+i<c.Stories.Count;i++) Row(i+1,c.Stories[desk+i]);
                if(desk>0) Key(CellAt(0,3,465,50),"NEWER",()=>desk-=7);
                if(desk+7<c.Stories.Count) Key(CellAt(2,3,465,50),"OLDER",()=>desk+=7);
                return;
            }
            if(sheet==Sheet.Museum)
            {
                TitleBar("TROPHY ROOM",CloseSheet);
                Row(0,$"{c.Titles} titles     •     {c.FinalsMvp} finals MVP     •     {c.Awards} league MVP",true);
                Row(1,$"{c.AllPro} All-Pro   /   {c.OffensiveAwards} offense   /   {c.RookieAwards} rookie   /   {c.WeeklyAwards} weekly");
                var seasons=c.History.Select(h=>h.Stats).Append(c.RecordRow.Pass);
                Row(2,$"Best season     {seasons.Max(p=>p.Yards):0} yards    •    {seasons.Max(p=>p.Touchdowns)} TD    •    {seasons.Max(p=>p.Completions)} completions");
                Row(3,c.Hall ? (c.Retired ? "Hall of Fame" : "Hall of Fame eligible") : "Hall of Fame    /    3 titles, 3 MVPs or 6,500 legacy",true);
                Row(4,$"All-time legacy vs club QBs    /    #{1+c.LegacyScores.Count(s=>s>c.Legacy)}    •    {c.Legacy} pts");
                var leaders=Enumerable.Range(0,33).OrderByDescending(i=>i==32 ? c.Legacy : c.LegacyScores[i]).Take(4);
                int place=0;
                foreach(int i in leaders) Row(5+place++,$"{place}.    "+(i==32 ? c.Name+"    "+c.Legacy : Code(i)+"    "+c.LegacyScores[i]),i==32);
                return;
            }
            int id=c.Opponent;
            var team=c.Club(id);
            var rival=c.Series[id]??new SeriesHistory();
            rival.Line??=new Passing();
            TitleBar(team.Name+"   /   "+c.League.Table[id].Record,CloseSheet);
            Row(0,$"Rush {team.Rush}    •    Prefers Cover {(Coverage)((team.Rush+team.Protection)%6)}    •    OL {team.Protection}",true);
            Row(1,team.Rush>c.Club(c.TeamIndex).Protection ? "Rush advantage. Look for a quick slant or hitch." :
                "Protection holds the edge. Try a deep post off a pump fake.");
            for(int i=0;i<5;i++)
            {
                var b=team.Backs[i];
                Row(2+i,$"{team.Defense[i]}    /    {b.Speed} speed    {b.Acceleration} burst    {b.Agility} agility");
            }
            Row(7,$"Series {rival.Record}   •   Playoffs {rival.PlayoffWins}/{rival.PlayoffGames}   •   Streak {rival.Streak:+0;-0;0}",true);
            Row(8,$"{rival.Last}    /    {rival.Line.Yards:0} yd    {rival.Line.Touchdowns} TD    {rival.Line.Picks} INT all time");
        }
    }
}
