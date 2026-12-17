using System;
using System.Numerics;

namespace Quarterback
{
    // Rows are ordered QB, ten teammates, eleven defenders. Coordinates are in field yards.
    [Serializable]
    public sealed class ReplayClip
    {
        public string gameId, playId, title, context, iconicDescription;
        // These describe the original tracks, independent of playback smoothing.
        public bool interpolated, fullPlay;
        public string TrackingLabel => (interpolated ? "Interpolated Data" : "Perfect Data")
            + (fullPlay ? " / Full Play" : " / Partial Play");

        public string Situation
        {
            get
            {
                if (context.StartsWith("Super Bowl",StringComparison.Ordinal)) return "SUPER BOWL";
                if (context.StartsWith("AFC Championship",StringComparison.Ordinal) ||
                    context.StartsWith("NFC Championship",StringComparison.Ordinal)) return "CONF. FINALS";
                if (context.StartsWith("Divisional",StringComparison.Ordinal)) return "DIVISIONAL";
                if (context.StartsWith("Wild Card",StringComparison.Ordinal)) return "WILD CARD";
                if (context.StartsWith("Regular Season",StringComparison.Ordinal)) return "REGULAR";
                return "OTHER";
            }
        }

        public string offenseCode, defenseCode;
        public bool offenseAway;
        public Team Offense => Array.Find(Team.All, team => team.Code == offenseCode);
        public Team Defense => Array.Find(Team.All, team => team.Code == defenseCode);
        public float release, caught;
        public int target;
        public string[] ids;
        public float[] times, xy;
        public float Duration => times[times.Length-1];

        // Clips store eligible players without roster positions. Use snap alignment
        // for labels only, keeping all five available even in unusual formations.
        public (int player, string label)[] Perspectives()
        {
            var views = new (int player, string label)[6];
            views[0] = (0,"QB");
            int[] eligible = { 1,2,3,4,5 };
            Array.Sort(eligible,(a,b) => At(a,0).X.CompareTo(At(b,0).X));
            float line = 0;
            for (int p=6; p<=10; p++) line += At(p,0).Y/5;
            int backs = 0, receivers = 0;
            for (int i=0; i<eligible.Length; i++)
            {
                int p = eligible[i];
                string role = At(p,0).Y < line-2 ? "RB " + (++backs) : "WR " + (++receivers);
                views[i+1] = (p,role);
            }
            return views;
        }

        public bool Valid()
        {
            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(context) ||
                string.IsNullOrEmpty(gameId) || gameId == "practice" || string.IsNullOrEmpty(playId) ||
                times == null || times.Length < 2 || times[0] != 0 ||
                ids == null || ids.Length != 22 || Array.Exists(ids,string.IsNullOrEmpty) ||
                new System.Collections.Generic.HashSet<string>(ids).Count != 22 ||
                xy == null || xy.Length != times.Length*44 ||
                target < 1 || target > 10 || !(release > 0 && release < caught && caught <= Duration))
                return false;
            for (int i=1; i<times.Length; i++)
                if (!(times[i] > times[i-1] && times[i]-times[i-1] <= .301f)) return false;
            for (int i=0; i<xy.Length; i+=2)
                if (!(Math.Abs(xy[i]) <= 30 && xy[i+1] >= -13 && xy[i+1] <= 113)) return false;
            return true;
        }

        public Vector2 At(int player, float time)
        {
            int hi = Array.BinarySearch(times,time);
            if (hi < 0) hi = ~hi;
            hi = Math.Min(times.Length-1,Math.Max(1,hi));
            int k = hi*44 + player*2;
            float u = (time-times[hi-1])/(times[hi]-times[hi-1]);
            return Vector2.Lerp(new Vector2(xy[k-44],xy[k-43]),new Vector2(xy[k],xy[k+1]),
                                Math.Min(1,Math.Max(0,u)));
        }
    }
}
