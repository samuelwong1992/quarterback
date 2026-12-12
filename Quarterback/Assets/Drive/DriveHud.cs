using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        static readonly Color Navy = new Color32(8,22,39,247);
        static readonly Color Panel = new Color32(21,46,69,244);
        static readonly Color Accent = new Color32(186,255,83,255);
        static readonly Color Muted = new Color32(151,184,206,255);
        readonly Color[] colors = new Color[5];
        GUIStyle font;

        static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Label(Rect area, string value, int size, Color color)
        {
            font.fontSize = size;
            font.normal.textColor = color;
            GUI.Label(area,value,font);
        }

        void Box(Rect rect, string value, int size, Color bg, Color fg)
        {
            Fill(rect,bg);
            Label(rect,value,size,fg);
        }

        static void Segment(Vector2 a, Vector2 b, Color color, float thickness)
        {
            var matrix = GUI.matrix;
            Vector2 d = b-a;
            // Rotate in card space before applying the safe-area offset and scale.
            var rotation = Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            GUI.matrix = matrix * Matrix4x4.TRS(a,rotation,Vector3.one);
            Fill(new Rect(0,-thickness/2,d.magnitude,thickness),color);
            GUI.matrix = matrix;
        }

        string Situation()
        {
            var s = game.Drive;
            string down = new[]{"1ST","2ND","3RD","4TH"}[s.Down-1];
            string toGo = s.Marker == 100 ? "GOAL" : Mathf.CeilToInt(s.Marker-s.Spot).ToString();
            string spot = s.Spot == 50 ? "MIDFIELD" : (s.Spot < 50 ? "OWN " : "OPP ") +
                Mathf.Min(s.Spot,100-s.Spot).ToString("0.#");
            return down+" & "+toGo+"    /    "+spot;
        }

        void PlayCards()
        {
            Fill(new Rect(0,0,width,H),Navy);
            for (int page = 0; page < Playbook.Pages.Length; page++)
                Box(PageTab(page),Playbook.Pages[page],21,page == playPage ? Accent : Panel,
                    page == playPage ? Navy : Color.white);
            Label(new Rect(width-340,10,330,60),Situation(),23,Color.white);
            for (int i = 0; i < Playbook.PageSize; i++)
            {
                int play = PlayIndex(i);
                Rect r = Card(i);
                Fill(r,Panel);
                Label(new Rect(r.x,r.y,r.width,43),Playbook.Names[play],r.width < 155 ? 15 : 20,Color.white);
                var routes = game.Card(play);
                float dx = (r.width-14)/(2*Game.Side);
                float dy = 136 / Mathf.Max(108-game.Drive.Spot, 20);
                Vector2 Map(System.Numerics.Vector2 v) => new Vector2(r.center.x+v.X*dx,r.yMax-31-(v.Y-game.Drive.Spot)*dy);
                for (int k = 0; k*10*dy <= 137; k++)
                    Fill(new Rect(r.x+5,r.yMax-31-k*10*dy,r.width-10,1),new Color(1,1,1,.15f));
                for (int j = 0; j < 5; j++)
                {
                    var points = routes[j].Points;
                    for (int k = 1; k < points.Count; k++)
                    {
                        Vector2 a = Map(points[k-1]), b = Map(points[k]);
                        Segment(a,b,colors[j],2.4f);
                        if (k != points.Count-1) continue;
                        Vector2 d = (b-a).normalized;
                        Vector2 wing = new Vector2(-d.y,d.x)*4;
                        Segment(b,b-d*7+wing,colors[j],2);
                        Segment(b,b-d*7-wing,colors[j],2);
                    }
                    Vector2 start = Map(points[0]);
                    Fill(new Rect(start.x-3,start.y-3,6,6),colors[j]);
                    Label(new Rect(start.x-10,start.y+7,20,23),(j+1).ToString(),14,colors[j]);
                }
            }
        }

        void Scoreboard()
        {
            bool menu = game.State == Phase.Menu;
            bool result = game.State == Phase.Result;
            var s = game.Drive;
            string title = "QUARTERBACK", detail = "ONE DRIVE    /    80 YARDS", action = "START DRIVE";
            if (!menu)
            {
                bool win = s.Last == Outcome.Touchdown;
                string reason = win ? "TOUCHDOWN" : s.Last == Outcome.Interception ? "INTERCEPTION" :
                    s.Last == Outcome.Safety ? "SAFETY" : "TURNOVER ON DOWNS";
                if (result)
                {
                    title = win ? "DRIVE WON" : "DRIVE LOST";
                    detail = reason;
                    action = "PLAY AGAIN";
                }
                else
                {
                    title = new[]{"SACK","DROPPED","BATTED DOWN","INTERCEPTION","TACKLED","OUT OF BOUNDS","SAFETY","TOUCHDOWN"}[(int)s.Last];
                    detail = (s.Gain == 0 ? "" : s.Gain.ToString("+0.#;-0.#")+" YD    /    ") + (s.Over ? reason : Situation());
                    action = s.Over ? "DRIVE RESULT" : "NEXT PLAY";
                }
            }
            Fill(new Rect(0,0,width,H),new Color(.02f,.06f,.12f,.62f));
            Fill(new Rect(Mid-230,142,460,4),Accent);
            Label(new Rect(0,153,width,94),title,58,Color.white);
            Label(new Rect(0,245,width,54),detail,24,Accent);
            Box(Action,action,24,Accent,Navy);
        }

        void Hud()
        {
            bool ready = game.State == Phase.Ready;
            bool live = game.State == Phase.Live;
            int target = game.Throw.Target;
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = labels[i];
                if (!inView[i])
                {
                    if (i == target)
                    {
                        Vector3 relative = transform.InverseTransformPoint(Field.World(game.Receivers[i],1.4f));
                        bool left = relative.x < 0;
                        Box(new Rect(left ? 6 : width-74,212,68,40),left ? "<  #"+(i+1) : "#"+(i+1)+"  >",18,Navy,colors[i]);
                    }
                    continue;
                }
                if (!visible[i] && target != i) continue;
                if (target == i) Fill(new Rect(p.x-21,p.y-21,42,42),Color.white);
                Box(new Rect(p.x-17,p.y-17,34,34),(i+1).ToString(),24,colors[i],Navy);
            }
            if (game.State == Phase.Flight || game.State == Phase.Run)
            {
                Vector3 projected = view.WorldToScreenPoint(Field.World(game.Ball,game.Height));
                if (projected.z > 0 && safe.Contains((Vector2)projected))
                {
                    Vector2 p = GuiPoint(projected);
                    Fill(new Rect(p.x-5,p.y-5,10,10),new Color(1,.63f,.08f));
                }
            }
            Box(Mode,motion ? "MOTION" : "JOYSTICK",18,Panel,SensorReady ? Color.white : Muted);
            Box(Center,"RECENTER",18,Panel,Color.white);
            if (!motion)
            {
                Box(Hand,right ? "RIGHT" : "LEFT",17,Panel,Accent);
                Fill(Pad,new Color(.03f,.1f,.18f,.62f));
                Vector2 p = Pad.center+stick*42;
                Fill(new Rect(p.x-21,p.y-21,42,42),Color.white);
            }
            if (ready)
            {
                Box(new Rect(Mid-155,68,310,43),Situation(),21,Navy,Color.white);
                Box(Snap,"SNAP",26,Accent,Navy);
            }
            if (live)
            {
                float left = (float)(Gesture.Clock-game.Time);
                Box(new Rect(Mid-58,8,116,52),left.ToString("0.00"),29,Navy,left < 1 ? colors[2] : Accent);
                if (target >= 0)
                    Fill(new Rect(Mid-58,60,116*(float)(1-(game.Throw.Release-game.Time)/Gesture.Windup),5),colors[target]);
            }
            if (target >= 0 && !live)
                Box(new Rect(Mid-92,70,184,40),"#"+(target+1)+"   "+(game.State == Phase.Run ? "CAUGHT" : game.Kind.ToString().ToUpperInvariant()),19,Navy,colors[target]);
            if (ready || live)
                for (int i = 0; i < 5; i++)
                {
                    bool enabled = target < 0 ? visible[i] : i == target;
                    if (i == target)
                    {
                        Rect r = Button(i);
                        Fill(new Rect(r.x-4,r.y-4,r.width+8,r.height+8),Color.white);
                    }
                    Box(Button(i),(i+1).ToString(),33,enabled ? colors[i] : Panel,enabled ? Navy : Muted);
                }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || scale <= 0) return;
            if (font == null)
            {
                font = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                for (int i = 0; i < 5; i++) ColorUtility.TryParseHtmlString("#"+Field.Ink[i],out colors[i]);
            }
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));
            if (OnField) Hud();
            else if (game.State == Phase.Playbook) PlayCards();
            else Scoreboard();
            GUI.matrix = previous;
        }
    }
}
