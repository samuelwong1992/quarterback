using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        bool? pickingAway;
        int homeIndex = 21, awayIndex = 3;
        Rect StartButton => new Rect(Mid-142,466,284,60);
        Rect TeamPanel(bool away)
        {
            float w = Mathf.Min(470,Mid-22);
            return new Rect(away ? Mid+6 : Mid-w-6,62,w,390);
        }

        Rect CycleButton(bool away, int direction)
        {
            Rect panel = TeamPanel(away);
            return new Rect(direction < 0 ? panel.x : panel.xMax-48,94,48,58);
        }

        Rect TeamName(bool away)
        {
            Rect r = TeamPanel(away);
            return new Rect(r.x+48,94,r.width-96,58);
        }

        Rect TeamChoice(int i)
        {
            float w = Mathf.Min(252,(width-24)/4);
            return new Rect(Mid+(i%4-2)*w+3,61+(i/4)*58,w-6,52);
        }

        void TeamGrid()
        {
            Box(HomeButton,"BACK",16,Panel,Color.white);
            Heading(new Rect(0,3,width,50),pickingAway.Value ? "OPPONENT" : "YOUR TEAM",35,Color.white);
            for (int i=0; i<Team.All.Length; i++)
            {
                Rect r = TeamChoice(i);
                Team team = Team.All[i];
                ColorUtility.TryParseHtmlString("#"+team.Primary,out Color primary);
                ColorUtility.TryParseHtmlString("#"+team.Trim,out Color trim);
                bool selected = i == (pickingAway.Value ? awayIndex : homeIndex);
                Fill(r,selected ? Accent : Panel);
                Fill(new Rect(r.x,r.y,7,r.height),primary);
                Fill(new Rect(r.x+7,r.y,4,r.height),trim);
                FitTitle(new Rect(r.x+12,r.y,r.width-14,r.height),team.Name.ToUpperInvariant(),21,selected ? Navy : Color.white);
            }
        }

        void FitTitle(Rect area, string text, int size, Color color)
        {
            display.fontSize = size;
            float needed = display.CalcSize(new GUIContent(text)).x;
            if (needed > area.width) size = Mathf.FloorToInt(size*area.width/needed);
            Heading(area,text,size,color);
        }

        void TeamInput(Vector2 p)
        {
            if (inCareer) { CareerInput(p); return; }
            if (pickingAway.HasValue)
            {
                if (HomeButton.Contains(p)) { pickingAway = null; return; }
                for (int i=0; i<Team.All.Length; i++)
                {
                    if (!TeamChoice(i).Contains(p)) continue;
                    if (i == (pickingAway.Value ? homeIndex : awayIndex))
                        (homeIndex,awayIndex) = (awayIndex,homeIndex);
                    else if (pickingAway.Value) awayIndex = i;
                    else homeIndex = i;
                    pickingAway = null;
                    return;
                }
                return;
            }
            if (HomeButton.Contains(p)) game.Home();
            else if (TeamName(p.x > Mid).Contains(p)) pickingAway = p.x > Mid;
            else if (StartButton.Contains(p)) BeginMatch();
            else
            {
                for (int direction=-1; direction<=1; direction+=2)
                {
                    bool away = p.x > Mid;
                    if (!CycleButton(away,direction).Contains(p)) continue;
                    int next = away ? awayIndex : homeIndex;
                    do next = (next+direction+Team.All.Length)%Team.All.Length;
                    while (next == (away ? homeIndex : awayIndex));
                    if (away) awayIndex = next;
                    else homeIndex = next;
                }
            }
        }

        void BeginMatch()
        {
            matchPicker.Cancel();
            matchPicker.Scroll(-matchPicker.Offset);
            if (inCareer) game.Eleven=career.Eleven;
            game.StartMatch(Team.All[homeIndex],Team.All[awayIndex],inCareer ? career : null);
            field.SetUniforms(game.Match);
            Kickoff();
        }

        void TeamSelect()
        {
            if (pickingAway.HasValue) { TeamGrid(); return; }
            if (inCareer) { CareerScreen(); return; }
            BackToMenu();
            Heading(new Rect(0,3,width,50),"CHOOSE TEAMS",36,Color.white);
            Lineup(false,Team.All[homeIndex]);
            Lineup(true,Team.All[awayIndex]);
            Box(StartButton,$"KICK OFF    /    {Match.Duration/60}:00",22,Accent,Navy);
        }

        void Lineup(bool away, Team team)
        {
            Rect r = TeamPanel(away);
            ColorUtility.TryParseHtmlString("#"+team.Primary,out Color primary);
            ColorUtility.TryParseHtmlString("#"+team.Trim,out Color trim);
            Color ink = away ? Ice : Accent;
            Fill(r,Panel);
            Fill(new Rect(r.x,r.y,r.width,4),ink);
            Label(new Rect(r.x,68,r.width,26),away ? "OPPONENT" : "YOUR TEAM",15,ink);
            if (!inCareer) for (int dir=-1; dir<=1; dir+=2)
            {
                Rect button = CycleButton(away,dir);
                Fill(button,Navy);
                Chevron(button.center+Vector2.right*dir*4,dir,ink);
            }
            Rect name = TeamName(away);
            Fill(name,Navy);
            FitTitle(new Rect(name.x,94,name.width,37),team.Name.ToUpperInvariant(),23,Color.white);
            Label(new Rect(name.x,127,name.width,22),inCareer ? (career.TeamIndex == selectedTeam ? "SIGNED" : team.Code) : "ALL TEAMS",12,ink);
            // Jersey swatch uses the same shirt, helmet and pants as the field.
            float x = r.x+12;
            Fill(new Rect(x,161,58,66),Muted);
            Fill(new Rect(x+1,162,56,64),Navy);
            Color shirt = away ? Color.white : primary;
            Rounded(new Rect(x+19,166,20,18),primary,8);
            Fill(new Rect(x+8,186,42,12),shirt);
            Fill(new Rect(x+15,186,28,24),shirt);
            Fill(new Rect(x+15,210,28,10),trim);
            Fill(new Rect(x+24,190,10,3),trim);
            Fill(new Rect(x,235,58,9),primary);
            Fill(new Rect(x,244,58,6),trim);
            Heading(new Rect(x,252,58,36),team.Code,25,Color.white);
            void Bar(int y,string title,int rating)
            {
                Label(new Rect(x,y,58,20),title+" "+rating,11,ink);
                Fill(new Rect(x,y+21,58,5),Navy);
                Fill(new Rect(x,y+21,.58f*rating,5),ink);
            }
            Bar(302,"OL",team.Protection);
            Bar(338,"DL",team.Rush);
            for (int side=0; side<2; side++)
            {
                float y = 154+side*147;
                string[] names = side == 0 ? team.Offense : team.Defense;
                LeftLabel(new Rect(x+70,y,r.width-90,24),side == 0 ? "OFFENSE" : "DEFENSE",14,ink);
                float stats = r.xMax-99;
                Label(new Rect(stats,y,96,24),"SPD   ACC   AGI",12,ink);
                for (int i=0; i<5; i++)
                {
                    float row = y+24+i*24;
                    string player = names[i];
                    int split = player.IndexOf(' ');
                    string role = player.Substring(0,split);
                    LeftLabel(new Rect(x+70,row,56,24),side == 0 ? Numbers[i]+" "+role : role,
                        14,side == 0 ? colors[i] : Muted);
                    string fullName = player.Substring(split+1);
                    font.fontSize = 15;
                    Ratings grade = side == 0 ? team.Receivers[i] : team.Backs[i];
                    void Attribute(int column,int value)
                    {
                        float start = stats+column*32;
                        Label(new Rect(start,row,30,18),value.ToString(),12,Color.white);
                        Fill(new Rect(start+1,row+18,28,3),Navy);
                        Fill(new Rect(start+1,row+18,.28f*value,3),ink);
                    }
                    Attribute(0,grade.Speed);
                    Attribute(1,grade.Acceleration);
                    Attribute(2,grade.Agility);
                    float available = stats-x-121;
                    float needed = font.CalcSize(new GUIContent(fullName)).x;
                    int size = needed > available ? Mathf.FloorToInt(15*available/needed) : 15;
                    LeftLabel(new Rect(x+119,row,available,24),fullName,size,Color.white);
                }
            }
        }

        string MatchScore()
        {
            Match m = game.Match;
            int t=m.PeriodClock;
            return $"{m.Home.Code} {m.Score}  {m.Period} {t/60}:{t%60:00}  {m.Away.Code} {m.AwayScore}";
        }

        void DriveRecap()
        {
            Match m = game.Match;
            string title = m.SecondHalfKick ? "SECOND HALF KICKOFF" : m.Punted ? "PUNT" : m.Missed ? "MISSED FIELD GOAL" :
                m.ConversionResult!="" ? m.ConversionResult : m.Kicked ? "FIELD GOAL  +3" : game.Drive.Last switch
            {
                Outcome.Touchdown => "TOUCHDOWN  +7",
                Outcome.Interception => "INTERCEPTED",
                Outcome.Safety => "SAFETY",
                _ => "TURNOVER ON DOWNS"
            };
            Fill(new Rect(Mid-313,90,626,360),Navy);
            FitTitle(new Rect(Mid-295,98,590,44),title,30,Color.white);
            Label(new Rect(Mid-300,144,600,32),m.Away.Name+"    /    "+(m.Watching ? "ON OFFENSE   >>" : "DRIVE OVER"),18,Ice);
            int first = Mathf.Max(0,m.Visible-5);
            for (int i=first; i<m.Visible; i++)
            {
                Rect row = new Rect(Mid-296,181+(i-first)*35,592,32);
                bool latest = i == m.Visible-1;
                Fill(row,latest ? Panel : Navy);
                FitTitle(row,m.Line(i),17,latest ? Accent : Color.white);
            }
            if (m.Watching) return;
            string reply = m.LastReply switch
            {
                Reply.Touchdown => "Touchdown  +7",
                Reply.FieldGoal => "Field goal  +3",
                Reply.Interception => "Takeaway",
                _ => "No score"
            };
            string spot = m.NextSpot == 50 ? "midfield" : m.NextSpot < 50 ? "own "+m.NextSpot : "opp "+(100-m.NextSpot);
            Label(new Rect(0,354,width,35),reply+"    /    Next drive at "+spot,18,Ice);
            Box(Action,"NEXT DRIVE",22,Accent,Navy);
        }

        void MatchSummary()
        {
            Match m = game.Match;
            BackToMenu();
            Heading(new Rect(0,3,width,51),"FINAL   /   "+m.Result,37,Accent);
            FitTitle(new Rect(10,53,width-20,43),m.Home.Name.ToUpperInvariant()+"    "+m.Score+"  -  "+m.AwayScore+"    "+m.Away.Name.ToUpperInvariant(),27,Color.white);
            float w = Mathf.Min(285,(width-36)/3);
            void Cell(int index, string label, string value)
            {
                float x = Mid+(index%3-1.5f)*w, y = 106+index/3*83;
                Fill(new Rect(x+3,y,w-6,76),Panel);
                Label(new Rect(x,y+5,w,24),label,14,Muted);
                Heading(new Rect(x,y+26,w,43),value,32,index<3 ? Accent : Color.white);
            }
            Cell(0,"TOUCHDOWNS",m.Touchdowns.ToString());
            Cell(1,"FIELD GOALS",m.FieldGoals.ToString());
            Cell(2,"INTERCEPTIONS THROWN",m.Picks.ToString());
            Cell(3,"PLAYS",m.Plays.ToString());
            Cell(4,"COMP / ATT",m.Completions+" / "+m.Attempts);
            Cell(5,"PASS YARDS",m.Yards.ToString("0.#"));
            Cell(6,"SACKS / LOST YD",$"{m.Sacks} / {m.Lost:0}");
            Cell(7,"LONGEST GAIN",m.Longest.ToString("0.#"));
            Cell(8,"COMPLETED DRIVES",m.Drives.ToString());
            Cell(9,"OPPONENT TD",m.AwayTouchdowns.ToString());
            Cell(10,"OPPONENT FG",m.AwayFieldGoals.ToString());
            Cell(11,"TAKEAWAYS",m.AwayPicks.ToString());
            Box(Action,inCareer ? $"CAREER   +{career.LastXP} XP" : "REMATCH",22,Accent,Navy);
        }
    }
}
