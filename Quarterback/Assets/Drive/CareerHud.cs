using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        const string CareerKey = "Career1";
        Career career;
        bool inCareer;
        Match recorded;
        Rect CareerButton => new Rect(CreditsButton.x-230,CreditsButton.y,116,44);
        Rect FormatButton => new Rect(CreditsButton.x-106,CreditsButton.y,98,44);

        void SaveCareer()
        {
            PlayerPrefs.SetString(CareerKey,JsonUtility.ToJson(career));
            PlayerPrefs.Save();
        }

        void RecordFinal()
        {
            if (!inCareer || game.State != Phase.Result || game.Match == null || recorded == game.Match) return;
            recorded = game.Match;
            career.Record(game.Match);
            SaveCareer();
        }

        void OpenCareer()
        {
            inCareer = true;
            game.ChooseTeams();
            if (career.TeamIndex < 0) pickingAway = false;
            else homeIndex = career.TeamIndex;
        }

        void CareerInput(Vector2 p)
        {
            if (HomeButton.Contains(p))
            {
                pickingAway = null;
                inCareer = false;
                game.Home();
                return;
            }
            if (pickingAway.HasValue)
            {
                for (int i=0; i<Team.All.Length; i++)
                    if (TeamChoice(i).Contains(p))
                    {
                        homeIndex = i;
                        pickingAway = null;
                        return;
                    }
                return;
            }
            if (career.TeamIndex < 0 && TeamName(false).Contains(p)) pickingAway = false;
            if (!StartButton.Contains(p)) return;
            if (career.Finished)
            {
                career.NextSeason();
                SaveCareer();
                return;
            }
            career.TeamIndex = homeIndex;
            awayIndex = career.Opponent;
            SaveCareer();
            BeginMatch();
        }

        void CareerScreen()
        {
            BackToMenu();
            Heading(new Rect(0,3,width,50),$"CAREER    /    SEASON {career.Season}",32,Color.white);
            Lineup(false,Team.All[homeIndex]);
            Rect r = TeamPanel(true);
            Fill(r,Panel);
            Fill(new Rect(r.x,r.y,r.width,4),Accent);
            void Row(int y,string text,int size,Color color) =>
                FitTitle(new Rect(r.x+10,r.y+y,r.width-20,34),text,size,color);
            Row(12,career.Finished ? "SEASON COMPLETE" : career.Stage,23,Accent);
            int played = Mathf.Min(8,career.Week);
            Row(50,$"{career.Wins} W    {played-career.Wins-career.Ties} L    {career.Ties} T",22,Color.white);
            Row(85,career.Week < 8 ? "5 WINS TO MAKE THE PLAYOFFS" : "PLAYOFF TIES GO TO THE OPPONENT",15,Muted);
            int next = career.TeamIndex < 0 ? (homeIndex+1)%Team.All.Length : career.Opponent;
            Row(132,career.Finished ? "FINAL" : "UP NEXT",14,Ice);
            Row(165,career.Finished ? career.Last : Team.All[next].Name.ToUpperInvariant(),23,Color.white);
            if (!career.Finished) Row(201,career.Last,16,Muted);
            Row(247,"CAREER TOTALS",15,Accent);
            Row(282,$"{career.Victories} WINS   /   {career.Games} GAMES   /   {career.Titles} TITLES",17,Color.white);
            Row(315,$"{career.Completions} / {career.Attempts}   •   {career.Yards:0} YARDS",17,Ice);
            Row(348,$"{career.Touchdowns} TD   /   {career.Picks} INT",17,Ice);
            Box(StartButton,career.Finished ? "NEXT SEASON" : career.TeamIndex < 0 ? "SIGN & PLAY" : "PLAY GAME",21,Accent,Navy);
        }
    }
}
