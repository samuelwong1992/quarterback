using System;
using System.Collections.Generic;
using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        enum CareerView { Slots, Create, Name, Choose, Hub, Retire, Replace }
        CareerView careerView;
        readonly Career[] saves=new Career[3];
        readonly bool[] unreadable=new bool[3];
        readonly List<(Rect area,Action click)> careerButtons=new();
        Career career;
        int slot, tab, page, selectedTeam;
        bool inCareer, loaded, dirty, confirmingQuit;
        Rect ResumeGame => new Rect(Mid-265,300,255,60);
        Rect DiscardGame => new Rect(Mid+10,300,255,60);

        void ConfirmQuitScreen()
        {
            FitTitle(new Rect(Mid-300,145,600,65),"LEAVE THIS GAME?",38,Color.white);
            TextAt(new Rect(Mid-310,216,620,55),"This game will restart at kickoff. Your previous results are safe.",18,Muted);
            Box(ResumeGame,"KEEP PLAYING",18,Accent,Navy);
            Box(DiscardGame,"LEAVE GAME",18,Panel,Color.white);
        }
        Match recorded;
        string typed;
        Rect CareerButton => new Rect(CreditsButton.x-230,CreditsButton.y,116,44);
        Rect FormatButton => new Rect(CreditsButton.x-106,CreditsButton.y,98,44);
        float Span => Mathf.Min(width-28,940);
        float Edge => Mid-Span/2;

        void SaveCareer()
        {
            saves[slot]=career;
            try { CareerStorage.Save(slot,career); dirty=false; }
            catch (Exception e) { dirty=true; Debug.LogError(e); }
        }

        void RecordFinal()
        {
            if (!inCareer || game.State!=Phase.Result || game.Match==null || recorded==game.Match) return;
            if (!career.Record(game.Match)) return;
            recorded=game.Match;
            SaveCareer();
        }

        void OpenCareer()
        {
            inCareer=true;
            game.ChooseTeams();
            pickingAway=null;
            careerButtons.Clear();
            if (!loaded)
            {
                for (int i=0;i<saves.Length;i++)
                {
                    try { saves[i]=CareerStorage.Load(i); }
                    catch (Exception e) { unreadable[i]=true; Debug.LogError(e); }
                }
                loaded=true;
            }
            careerView=dirty ? CareerView.Hub : CareerView.Slots;
        }

        void ReturnToHub()
        {
            field.SetUniforms(null);
            game.Home();
            game.ChooseTeams();
            game.Eleven=PlayerPrefs.GetInt("Eleven")==1;
            careerView=CareerView.Hub;
            tab=page=scoreWeek=0;
            careerButtons.Clear();
        }

        void CareerInput(Vector2 p)
        {
            for (int i=careerButtons.Count-1;i>=0;i--)
            {
                var button=careerButtons[i];
                if (!button.area.Contains(p)) continue;
                careerButtons.Clear();
                button.click();
                return;
            }
        }

        void TextAt(Rect area,string value,int size,Color color)
        {
            font.fontSize=size;
            float needed=font.CalcSize(new GUIContent(value)).x;
            Label(area,value,needed>area.width-8 ? Mathf.Max(8,(int)(size*(area.width-8)/needed)) : size,color);
        }

        void Key(Rect r,string text,Action click,bool primary=false)
        {
            Rounded(r,primary ? Accent : Panel,9);
            TextAt(r,text,17,primary ? Navy : Color.white);
            careerButtons.Add((r,click));
        }

        Rect CellAt(int col,int count,float y,float height) =>
            new Rect(Edge+col*Span/count+3,y,Span/count-6,height);

        void TitleBar(string title,Action back)
        {
            Key(HomeButton,"‹   BACK",back);
            FitTitle(new Rect(130,3,width-260,50),title,31,Color.white);
        }

        void CareerScreen()
        {
            careerButtons.Clear();
            if (dirty)
            {
                TextAt(CellAt(0,1,170,60),"Save failed. Free up storage and retry before leaving.",20,Color.white);
                Key(CellAt(1,3,260,58),"RETRY SAVE",SaveCareer,true);
                return;
            }
            switch (careerView)
            {
                case CareerView.Slots: SlotScreen(); break;
                case CareerView.Create: CreateScreen(); break;
                case CareerView.Name: NameScreen(); break;
                case CareerView.Choose: ClubScreen(); break;
                case CareerView.Hub: HubScreen(); break;
                case CareerView.Replace:
                case CareerView.Retire:
                    bool retire=careerView==CareerView.Retire;
                    Action cancel=()=>careerView=retire ? CareerView.Hub : CareerView.Slots;
                    TitleBar(retire ? "RETIRE QUARTERBACK" : "NEW CAREER",cancel);
                    TextAt(CellAt(0,1,150,54),retire ? "End your playing career permanently?" :
                        "Replace this save when you sign with a new team?",23,Color.white);
                    TextAt(CellAt(0,1,210,38),retire ? "Your stats and history will stay available." :
                        "This will erase the current quarterback and history.",17,Muted);
                    Key(CellAt(0,2,310,62),"CANCEL",cancel);
                    Key(CellAt(1,2,310,62),retire ? "RETIRE" : "CREATE NEW",()=>{
                        if (retire) { career.Retired=true; SaveCareer(); careerView=CareerView.Hub; tab=6; page=0; }
                        else CreateNew();
                    },true);
                    break;
            }
        }

        void CreateNew()
        {
            career=new Career { Eleven=game.Eleven };
            career.League.Seed=Guid.NewGuid().GetHashCode();
            career.SetStyle(5);
            selectedTeam=21;
            careerView=CareerView.Create;
        }

        void SlotScreen()
        {
            TitleBar("QUARTERBACK CAREERS",()=>{ inCareer=false; game.Home(); });
            for (int i=0;i<3;i++)
            {
                int id=i;
                Career c=saves[i];
                Rect r=CellAt(i,3,76,408);
                Rounded(r,Panel,14);
                Fill(new Rect(r.x+10,r.y,r.width-20,4),c==null ? Muted : Accent);
                Rect Row(float y,float h=36) => new Rect(r.x+10,y,r.width-20,h);
                TextAt(Row(90),"SLOT   0"+(i+1),15,Ice);
                if (unreadable[i]) { TextAt(Row(224),"SAVE UNAVAILABLE",16,Muted); continue; }
                if (c==null)
                {
                    FitTitle(Row(190,74),"+",58,Muted);
                    Key(Row(351,52),"NEW CAREER",()=>{ slot=id; CreateNew(); },true);
                    continue;
                }
                FitTitle(Row(133,62),Team.All[c.TeamIndex].Code+"   #"+c.Number,38,Color.white);
                TextAt(Row(191),c.Name,21,Color.white);
                TextAt(Row(232),Career.Styles[c.Style]+"   /   "+c.Overall+" OVR",16,Ice);
                TextAt(Row(267),c.Retired ? "RETIRED" : $"Season {c.Season}   •   "+(c.Finished ? "Final" : League.Round(c.League.Week)),16,Muted);
                TextAt(Row(302),$"{c.Games} games   /   {c.Titles} titles",15,Muted);
                Key(Row(351,52),c.Retired ? "VIEW" : "CONTINUE",()=>{
                    slot=id; career=c; tab=page=scoreWeek=0; careerView=CareerView.Hub;
                },true);
                Key(Row(418,44),"Replace save",()=>{ slot=id; careerView=CareerView.Replace; });
            }
            TextAt(CellAt(0,1,491,37),"Progress saves after games and upgrades. Leaving a game restarts it at kickoff.",15,Muted);
        }

        void CreateScreen()
        {
            TitleBar("CREATE YOUR QB",()=>careerView=CareerView.Slots);
            Key(CellAt(0,2,68,52),"Name    /    "+career.Name,()=>{ typed=""; careerView=CareerView.Name; });
            Key(CellAt(2,4,68,52),"#"+career.Number+"   Change",()=>career.Number=career.Number%19+1);
            Key(CellAt(3,4,68,52),career.LeftHanded ? "Left hand" : "Right hand",()=>career.LeftHanded=!career.LeftHanded);
            for (int i=0;i<6;i++)
            {
                int style=i;
                Key(CellAt(i%3,3,140+i/3*57,48),Career.Styles[i],()=>career.SetStyle(style),career.Style==i);
            }
            for (int i=0;i<8;i++)
            {
                Rect r=CellAt(i%2,2,267+i/2*40,36);
                LeftLabel(new Rect(r.x+5,r.y,140,36),Career.Attributes[i],15,Color.white);
                Fill(new Rect(r.x+150,r.y+15,r.width-195,6),Panel);
                Fill(new Rect(r.x+150,r.y+15,(r.width-195)*career.Skills[i]/99,6),Ice);
                Label(new Rect(r.xMax-42,r.y,42,36),career.Skills[i].ToString(),16,Accent);
            }
            Key(CellAt(0,3,461,56),career.Eleven ? "11 v 11" : "7 v 7",()=>career.Eleven=!career.Eleven);
            TextAt(CellAt(1,3,461,56),"17 games   /   10 min",16,Muted);
            Key(CellAt(2,3,461,56),"CHOOSE TEAM",()=>{ careerView=CareerView.Choose; page=0; },true);
        }

        void NameScreen()
        {
            TitleBar("QUARTERBACK NAME",()=>careerView=CareerView.Create);
            TextAt(CellAt(0,1,64,60),typed+"_",30,Accent);
            string keys="QWERTYUIOPASDFGHJKL'ZXCVBNM-.";
            for (int i=0;i<keys.Length;i++)
            {
                char ch=keys[i];
                Key(CellAt(i%10,10,145+75*(i/10),65),ch.ToString(),()=>{
                    if (typed.Length<22) typed+=typed.Length==0 || typed.EndsWith(" ") || typed.EndsWith("-")
                        ? ch : char.ToLowerInvariant(ch);
                });
            }
            Key(CellAt(0,3,404,62),"DELETE",()=>{ if (typed.Length>0) typed=typed.Substring(0,typed.Length-1); });
            Key(CellAt(1,3,404,62),"SPACE",()=>{ if (typed.Length<22) typed+=" "; });
            Key(CellAt(2,3,404,62),"DONE",()=>{
                if (!string.IsNullOrWhiteSpace(typed)) career.Name=typed.Trim();
                careerView=CareerView.Create;
            },true);
        }

        void ClubScreen()
        {
            bool signed=career.TeamIndex>=0;
            TitleBar("CHOOSE YOUR TEAM",()=>{ careerView=signed ? CareerView.Hub : CareerView.Create; page=0; });
            if (page==0)
            {
                for (int i=0;i<32;i++)
                {
                    int club=i;
                    Key(TeamChoice(i),Team.All[i].Name,()=>{ selectedTeam=club; page=1; },selectedTeam==i);
                }
                return;
            }
            Team team=signed ? Team.ForSeason(selectedTeam,career.Season+1) : Team.All[selectedTeam];
            Lineup(false,team);
            TeamInfo(team,TeamPanel(true));
            Key(CellAt(0,2,466,55),"ALL TEAMS",()=>page=0);
            Key(CellAt(1,2,466,55),signed ? "SIGN FOR NEXT SEASON" : "SIGN & START",()=>{
                if (signed) career.NextSeason(selectedTeam);
                else career.Sign(selectedTeam);
                SaveCareer();
                tab=page=scoreWeek=0;
                careerView=CareerView.Hub;
            },true);
        }
    }
}
