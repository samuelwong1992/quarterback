namespace Quarterback
{
    [System.Serializable]
    public sealed class Career
    {
        public int TeamIndex = -1, Season = 1, Week, Wins, Ties;
        public int Games, Victories, Titles, Touchdowns, Picks, Attempts, Completions;
        public float Yards;
        public bool Finished;
        public string Last = "";
        public string Stage => Week == 9 ? "CHAMPIONSHIP" : Week == 8 ? "SEMIFINAL" : $"WEEK {Week+1} / 8";
        public int Opponent => (TeamIndex+1+((Season-1)*10+Week*7)%(Team.All.Length-1))%Team.All.Length;

        public void Record(Match match)
        {
            Games++;
            Touchdowns += match.Touchdowns;
            Picks += match.Picks;
            Yards += match.Yards;
            Attempts += match.Attempts;
            Completions += match.Completions;
            bool win = match.Score > match.AwayScore;
            if (win) Victories++;
            Last = $"{match.Home.Code} {match.Score} - {match.AwayScore} {match.Away.Code}";
            if (Week < 8)
            {
                if (win) Wins++;
                else if (match.Score == match.AwayScore) Ties++;
                Week++;
                Finished = Week == 8 && Wins < 5;
                if (Finished) Last += "   /   Missed playoffs";
                return;
            }
            Finished = !win || Week == 9;
            if (!win) Last += "   /   Eliminated";
            else if (Week == 9) { Titles++; Last += "   /   Champions!"; }
            else Week++;
        }

        public void NextSeason()
        {
            if (!Finished) return;
            Season++;
            Week = Wins = Ties = 0;
            Finished = false;
        }
    }
}
