using System;
using System.Linq;
using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        static readonly string[] Sections={"HOME","MY QB","TEAM","GAMES","LEAGUE","STATS","LEGACY"};
        static string Code(int team) => Team.All[team].Code;
        static Rect Strip(Rect r,float y,float h=38) => new Rect(r.x+10,r.y+y,r.width-20,h);

        int scoreWeek;
        League rankedLeague;
        int rankedWeek,rankedPage;
        int[] rankedClubs;

        void HubScreen()
        {
            career.RestoreOffice();
            Key(HomeButton,"‹  CAREERS",()=>careerView=CareerView.Slots);
            TextAt(new Rect(130,3,width-260,47),
                $"{Code(career.TeamIndex)}    #{career.Number}   {career.Name}     /     Season {career.Season}",21,Color.white);
            Box(new Rect(width-122,6,110,42),$"{career.Overall} OVR",18,Panel,Accent);
            for (int i=0;i<Sections.Length;i++)
            {
                int choice=i;
                Key(CellAt(i,Sections.Length,59,44),Sections[i],()=>{
                    tab=choice;
                    page=tab==4 ? League.Division(career.TeamIndex)/4 : 0;
                    scoreWeek=0;
                },tab==i);
            }
            switch (tab)
            {
                case 0: HomeScreen(); break;
                case 1: Development(); break;
                case 2: Roster(); break;
                case 3: GamesScreen(); break;
                case 4: StandingsScreen(); break;
                case 5: StatsScreen(); break;
                case 6: HistoryScreen(); break;
            }
        }

        void TeamInfo(Team team,Rect r)
        {
            Rounded(r,Panel,12);
            TextAt(Strip(r,14),League.Divisions[League.Division(selectedTeam)],16,Ice);
            FitTitle(Strip(r,55,61),team.Name.ToUpperInvariant(),29,Color.white);
            int avg=(int)team.Receivers.Average(x=>x.Speed);
            int cuts=(int)team.Backs.Average(x=>x.Agility);
            TextAt(Strip(r,131),$"Receiver speed    {avg}      /      Protection    {team.Protection}",17,Color.white);
            TextAt(Strip(r,178),$"DB agility    {cuts}      /      Pass rush    {team.Rush}",17,Color.white);
            TextAt(Strip(r,240),career.TeamIndex<0 ? "Start immediately as QB1" : "Changing teams resets chemistry",17,Accent);
            TextAt(Strip(r,294),career.TeamIndex<0 ? "One difficulty   •   No injuries" : "Your ratings and career totals carry over",15,Muted);
            TextAt(Strip(r,331),"Every offensive drive is yours",15,Muted);
        }

        void HomeScreen()
        {
            var league=career.League;
            var row=career.RecordRow;
            var fixture=league.Current(career.TeamIndex);
            Rect a=CellAt(0,2,119,320), b=CellAt(1,2,119,320);
            Rounded(a,Panel,13);
            Rounded(b,Panel,13);
            string stage=career.Retired ? "RETIRED" : career.Finished ? "SEASON COMPLETE" : League.Round(league.Week);
            TextAt(Strip(a,9),stage,18,Accent);
            if (career.Finished || career.Retired)
            {
                FitTitle(Strip(a,59,64),career.Retired ? career.Name : career.Result,32,Color.white);
                TextAt(Strip(a,132),career.Finished ? "Champion    "+Team.All[league.Champion].Name :
                    $"{career.Victories} wins   /   {career.Titles} titles",18,Ice);
                TextAt(Strip(a,179),league.Mvp>=0 ? $"League MVP    {Code(league.Mvp)} QB" : "Career closed",16,Muted);
            }
            else
            {
                Team other=career.Club(career.Opponent);
                FitTitle(Strip(a,49,65),fixture.Display,42,Color.white);
                TextAt(Strip(a,114),other.Name+"    "+league.Table[career.Opponent].Record,17,Ice);
                TextAt(Strip(a,165),$"Rush   {other.Rush}      /      Coverage speed   {other.Backs.Average(x=>x.Speed):0}",16,Color.white);
                TextAt(Strip(a,205),other.Rush>career.Club(career.TeamIndex).Protection+6 && career.Eleven
                    ? "Pressure threat   •   Try quick outs" : "Find a matchup before the snap",15,Muted);
            }
            TextAt(Strip(a,257),career.Last=="" ? "Season opener" : career.Last+
                (career.LastXP>0 ? $"    +{career.LastXP} XP" : ""),16,Accent);
            if (career.MetGoal) TextAt(Strip(a,289,22),"Last goal achieved   +50 XP included",12,Accent);
            TextAt(Strip(b,9),"REGULAR SEASON    /    "+row.Record,17,Ice);
            FitTitle(Strip(b,52,64),$"{row.Pass.Yards:0}   YARDS",36,Color.white);
            TextAt(Strip(b,124),$"{row.Pass.Touchdowns} TD     {row.Pass.Picks} INT     {row.Pass.Percent:0.0}% CMP",18,Color.white);
            TextAt(Strip(b,166),$"{row.Pass.Rating:0.0} passer rating    /    {row.Pass.Sacks} sacks",16,Muted);
            TextAt(Strip(b,207),$"{career.Points} upgrade points    •    {career.XP}/100 XP",16,Accent);
            Fill(Strip(b,253,6),Navy);
            var bar=Strip(b,253,6);
            bar.width*=career.XP/100f;
            Fill(bar,Accent);
            TextAt(Strip(b,268),career.Finished || career.Retired ? "Season totals exclude playoffs" :
                career.Objective+"   +50 XP",15,Muted);
            if (career.Retired)
                Key(CellAt(0,1,457,60),"VIEW LEGACY",()=>{tab=6; page=0;},true);
            else if (career.Finished)
            {
                if(career.Years==0) Key(CellAt(0,2,457,60),"FREE AGENCY",()=>{selectedTeam=career.TeamIndex; page=0; careerView=CareerView.Choose;});
                else TextAt(CellAt(0,2,457,60),$"{career.Years} year under contract",17,Ice);
                Key(CellAt(1,2,457,60),career.Years>0 ? "NEXT SEASON" : "RE-SIGN",()=>{
                    selectedTeam=career.TeamIndex;
                    OpenSheet(Sheet.Offers);
                },true);
            }
            else
            {
                Key(CellAt(0,2,457,60),"SCOUT OPPONENT",()=>OpenSheet(Sheet.Scout));
                Key(CellAt(1,2,457,60),"PLAY GAME",()=>{
                    homeIndex=career.TeamIndex;
                    awayIndex=career.Opponent;
                    BeginMatch();
                },true);
            }
        }

        void Development()
        {
            TextAt(CellAt(0,1,112,42),$"{Career.Styles[career.Style]}    /    {(career.LeftHanded ? "Left" : "Right")}-handed    /    {career.Points} points    /    {career.XP} XP",18,Ice);
            for (int i=0;i<8;i++)
            {
                int index=i, current=career.Skills[i], cost=career.Cost(i);
                Rect r=CellAt(i%2,2,163+i/2*73,66);
                Rounded(r,Panel,10);
                LeftLabel(new Rect(r.x+12,r.y+2,r.width-166,38),Career.Attributes[i],16,Color.white);
                Label(new Rect(r.xMax-141,r.y+2,44,38),current.ToString(),19,Ice);
                Fill(new Rect(r.x+12,r.y+45,r.width-120,5),Navy);
                Fill(new Rect(r.x+12,r.y+45,(r.width-120)*current/99,5),Ice);
                Rect buy=new Rect(r.xMax-92,r.y+9,83,48);
                if (cost!=0 && cost<=career.Points && !career.Retired)
                    Key(buy,$"+1   {cost} PT",()=>{ if (career.Upgrade(index)) SaveCareer(); },true);
                else Box(buy,cost==0 ? "MAX" : $"{cost} PT",15,Navy,Muted);
            }
            TextAt(CellAt(0,1,460,30),"100 XP earns 1 point. Tap a highlighted price to buy one rating level.",15,Muted);
            TextAt(CellAt(0,1,492,30),"Awareness 75 reveals man or zone. At 85 you see the coverage.",15,Ice);
        }

        void Roster()
        {
            var team=career.Club(career.TeamIndex);
            TextAt(CellAt(0,1,116,42),$"{team.Name}     /     Protection {team.Protection}     /     Pass rush {team.Rush}",20,Ice);
            Rect head=CellAt(0,1,157,32);
            LeftLabel(new Rect(head.x+12,head.y,150,32),"RECEIVER",14,Muted);
            string[] headings={"SPD","ACC","AGI","CATCHES","CHEM"};
            for (int j=0;j<5;j++)
                TextAt(new Rect(head.x+head.width*(.48f+j*.104f),head.y,head.width*.104f,32),headings[j],14,Muted);
            for (int i=0;i<5;i++)
            {
                Rect r=CellAt(0,1,194+i*52,48);
                Rounded(r,Panel,7);
                LeftLabel(new Rect(r.x+12,r.y,r.width*.46f,48),$"{team.Offense[i]}   /   {Team.Age(career.Season,i)}  {team.Role(i)}",14,colors[i]);
                Ratings wr=team.Receivers[i];
                int[] values={wr.Speed,wr.Acceleration,wr.Agility,career.Catches[i],career.Chemistry[i]};
                for (int j=0;j<5;j++) Label(new Rect(r.x+r.width*(.48f+j*.104f),r.y,r.width*.104f,48),
                    values[j].ToString(),17,j==4 ? Accent : Color.white);
            }
            Key(CellAt(0,1,466,52),"NEWS & CONTRACT",()=>{ desk=0; OpenSheet(Sheet.Press); });
        }

        void Pager(string caption,int count)
        {
            Key(CellAt(0,5,116,42),"‹   PREV",()=>page=(page+count-1)%count);
            TextAt(new Rect(Edge+Span/5,116,Span*.6f,42),caption,18,Ice);
            Key(CellAt(4,5,116,42),"NEXT   ›",()=>page=(page+1)%count);
        }

        void WeeklyScores(League league)
        {
            Key(CellAt(0,5,116,42),"‹  SCHEDULE",()=>scoreWeek=0);
            TextAt(new Rect(Edge+Span/5,116,Span*.6f,42),$"WEEK {scoreWeek}   /   "+(scoreWeek<league.Week ? "FINAL SCORES" : "MATCHUPS"),18,Ice);
            Key(CellAt(4,5,116,42),"NEXT WEEK  ›",()=>scoreWeek=scoreWeek%18+1);
            int i=0;
            foreach (var f in league.Schedule)
            {
                if (f.Week!=scoreWeek) continue;
                Rect r=CellAt(i/8,2,174+i%8*43,39);
                bool ours=f.Has(career.TeamIndex);
                Fill(r,Panel);
                TextAt(r,f.Display,18,ours ? Accent : Color.white);
                i++;
            }
            if (i<16) TextAt(CellAt(1,2,300,64),scoreWeek==8 ? "NFC bye" : "AFC bye",20,Muted);
        }

        void GamesScreen()
        {
            var league=career.League;
            if (scoreWeek!=0) { WeeklyScores(league); return; }
            Pager(page==0 ? "TAP A WEEK FOR LEAGUE SCORES" : page==1 ? "PLAYOFF BRACKET" : "YOUR GAME LOG",3);
            if (page==2)
            {
                var games=league.Schedule.Where(f=>f.Has(career.TeamIndex) && f.Played).ToArray();
                if (games.Length==0) TextAt(CellAt(0,1,270,50),"Complete a game to see your passing line.",17,Muted);
                for (int i=0;i<games.Length;i++)
                {
                    var p=career.GameLog[i];
                    var r=CellAt(i/11,2,171+i%11*32,29);
                    Box(r,$"{Code(games[i].Other(career.TeamIndex))}   {p.Completions}/{p.Attempts}    {p.Yards:0} YD    {p.Touchdowns} TD    {p.Picks} INT",14,Panel,Color.white);
                }
                return;
            }
            if (page==0)
            {
                for (int i=0;i<18;i++)
                {
                    var f=league.Schedule.Find(g=>g.Week==i+1 && g.Has(career.TeamIndex));
                    Rect r=CellAt(i/9,2,170+i%9*39,35);
                    int week=i+1;
                    string result=f==null || !f.Played ? "" : f.Margin(career.TeamIndex)>0 ? "W" :
                        f.Margin(career.TeamIndex)<0 ? "L" : "T";
                    Box(r,$"W{week:00}   {result}   "+(f==null ? "BYE" : f.Display)+"    ›",16,Panel,
                        week==league.Week ? Accent : f==null ? Muted : Color.white);
                    careerButtons.Add((r,()=>scoreWeek=week));
                }
                return;
            }
            var bracket=league.Schedule.Where(f=>f.Week>18).ToArray();
            if (bracket.Length==0) TextAt(CellAt(0,1,275,48),"Seven teams per conference qualify after Week 18.",18,Muted);
            for (int i=0;i<bracket.Length;i++)
            {
                var f=bracket[i];
                Rect r=CellAt(i/7,2,175+i%7*49,45);
                Fill(r,Panel);
                TextAt(r,$"{League.Round(f.Week)}   /   {f.Display}",15,f.Has(career.TeamIndex) ? Accent : Color.white);
            }
        }

        void StandingsScreen()
        {
            var league=career.League;
            bool race=page>=4, divisions=page==2 || page==3;
            int start=page%2*16;
            string conference=page%2==0 ? "AFC" : "NFC";
            Pager(race ? $"MVP RACE   /   {start+1}–{start+16}" : conference+
                (divisions ? "   /   DIVISIONS" : "   /   PLAYOFF SEEDING"),6);
            if (rankedLeague!=league || rankedWeek!=league.Week || rankedPage!=page)
            {
                rankedLeague=league;
                rankedWeek=league.Week;
                rankedPage=page;
                rankedClubs=race ? league.Leaders() : divisions ? league.DivisionOrder() : league.Conference(page);
            }
            TextAt(CellAt(0,1,161,32),race ? "Regular season     •     Team QB    /    Yards    /    TD    /    INT    /    Rating" :
                divisions ? "Division leaders in blue    /    W-L-T    /    Points for and against" :
                "Top 4 division leaders   •   3 wild cards     /     W-L-T     /     Points for and against",15,Muted);
            for (int i=0;i<16;i++)
            {
                int id=rankedClubs[race || divisions ? start+i : i];
                var row=league.Table[id];
                var p=row.Pass;
                Rect r=CellAt(i/8,2,200+i%8*40,36);
                Fill(r,Panel);
                string value=race ? $"{start+i+1}.    {Code(id)}     {p.Yards:0}     {p.Touchdowns}     {p.Picks}     {p.Rating:0.0}" :
                    $"{(divisions ? i%4+1 : i+1)}.   {Code(id)}   {League.Divisions[League.Division(id)].Substring(4)}    {row.Record}    {row.For} / {row.Against}";
                TextAt(r,value,16,id==career.TeamIndex ? Accent : !race && (divisions ? i%4==0 : i<7) ? Ice : Color.white);
            }
        }

        void StatsScreen()
        {
            Pager(new[]{"REGULAR SEASON","POSTSEASON","CAREER • ALL GAMES"}[page],3);
            Passing p=page==0 ? career.RecordRow.Pass : page==1 ? career.Postseason : career.Total;
            string[] labels={"COMP / ATT","COMPLETION %","PASSER RATING","YARDS","TOUCHDOWNS","INTERCEPTIONS","SACKS","LONGEST","YARDS / ATTEMPT"};
            string[] values={$"{p.Completions} / {p.Attempts}",$"{p.Percent:0.0}%",p.Rating.ToString("0.0"),
                p.Yards.ToString("0"),p.Touchdowns.ToString(),p.Picks.ToString(),p.Sacks.ToString(),
                p.Longest.ToString("0"),(p.Yards/Mathf.Max(1,p.Attempts)).ToString("0.0")};
            for (int i=0;i<9;i++)
            {
                Rect r=CellAt(i%3,3,178+i/3*112,103);
                Rounded(r,Panel,10);
                TextAt(Strip(r,7),labels[i],15,Muted);
                FitTitle(Strip(r,40,53),values[i],32,i<3 ? Accent : Color.white);
            }
        }

        void HistoryScreen()
        {
            int count=career.History.Count;
            int pages=Math.Max(1,(count+4)/5);
            Pager($"LEGACY   {career.Legacy}     /     {career.Titles} TITLES     /     {career.Awards} MVP",pages);
            TextAt(CellAt(0,1,168,34),$"{career.Games} games   •   {career.Victories} wins   •   Single-game highs    {career.Best.Yards:0} yards   /   {career.Best.Touchdowns} TD",16,Ice);
            if (count==0) TextAt(CellAt(0,1,274,54),"Completed seasons will appear here.",18,Muted);
            for (int i=0;i<5 && page*5+i<count;i++)
            {
                var year=career.History[count-1-page*5-i];
                Rect r=CellAt(0,1,211+i*47,43);
                Fill(r,Panel);
                TextAt(r,$"S{year.Year}   {Code(year.Club)}   {year.Wins}-{year.Losses}-{year.Ties}    {year.Stats.Yards:0} YD    {year.Result}    /    Champ {Code(year.Champion)}    MVP {Code(year.Mvp)}",16,Color.white);
            }
            Key(CellAt(0,3,469,50),"TROPHY ROOM",()=>OpenSheet(Sheet.Museum));
            Key(CellAt(2,3,469,50),"NEWS",()=>{ desk=0; OpenSheet(Sheet.Press); });
            if (!career.Retired) Key(CellAt(1,3,469,50),"RETIRE QB",()=>careerView=CareerView.Retire);
        }
    }
}
