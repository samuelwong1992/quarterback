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

        static readonly string[] Numbers = { "1", "2", "3", "4", "5" };
        static readonly string[] Reads = { "SHORT", "MEDIUM", "DEEP" };
        static readonly Color[] ReadColors = { Accent, new Color32(87,225,255,255), new Color32(255,184,85,255) };

        // Rotating GUI.matrix inside BeginGroup also transforms the scroll offset.
        // Keep strokes in field-local coordinates and clip the finished image once.
        readonly (Route[] routes, float width, Texture2D image)[] diagrams =
            new (Route[], float, Texture2D)[PlayPicker.Count];

        void OnDestroy()
        {
            foreach (var diagram in diagrams)
                if (diagram.image != null) Destroy(diagram.image);
        }

        Texture2D Diagram(int play, Route[] routes, Rect field, float spot, float depth, float line)
        {
            ref var cached = ref diagrams[play];
            if (cached.routes == routes && cached.width == field.width) return cached.image;
            if (cached.image != null) Destroy(cached.image);

            const int resolution = 2;
            int w = Mathf.RoundToInt(field.width*resolution);
            int h = Mathf.RoundToInt(field.height*resolution);
            var pixels = new Color32[w*h];
            Vector2 Map(System.Numerics.Vector2 v) => new Vector2(
                w*.5f+v.X*(w-18*resolution)/(2*Game.Side),
                (line-field.y-Mathf.Min(depth,v.Y-spot)*116/depth)*resolution);

            // Round caps join the short segments along curved cuts.
            void Stroke(Vector2 a, Vector2 b, Color32 ink, float thickness)
            {
                Vector2 delta = b-a;
                float lengthSquared = delta.sqrMagnitude;
                if (lengthSquared == 0) return;
                float radius = thickness*resolution*.5f;
                int left = Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-radius));
                int right = Mathf.Min(w,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+radius));
                int top = Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-radius));
                int bottom = Mathf.Min(h,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+radius));
                for (int y = top; y < bottom; y++)
                    for (int x = left; x < right; x++)
                    {
                        var offset = new Vector2(x+.5f,y+.5f)-a;
                        float t = Mathf.Clamp01(Vector2.Dot(offset,delta)/lengthSquared);
                        if ((offset-delta*t).sqrMagnitude <= radius*radius)
                            pixels[(h-1-y)*w+x] = ink;
                    }
            }

            for (int j = 0; j < routes.Length; j++)
            {
                var points = routes[j].Points;
                Vector2 a = Map(points[0]);
                for (int k = 1; k < points.Count; k++)
                {
                    Vector2 b = Map(points[k]);
                    Stroke(a,b,colors[j],3);
                    if (k == points.Count-1)
                    {
                        Vector2 d = (b-a).normalized*resolution;
                        Vector2 wing = new Vector2(-d.y,d.x)*4;
                        Stroke(b,b-d*7+wing,colors[j],2.5f);
                        Stroke(b,b-d*7-wing,colors[j],2.5f);
                        if (points[k].Y-spot > depth)
                        {
                            Stroke(b-d*6,b-d*13+wing,colors[j],2);
                            Stroke(b-d*6,b-d*13-wing,colors[j],2);
                        }
                    }
                    a = b;
                }
            }
            var image = new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            image.SetPixels32(pixels);
            image.Apply(false,true);
            cached = (routes,field.width,image);
            return image;
        }

        void PlayCards()
        {
            Fill(new Rect(0,0,width,H),Navy);
            Label(new Rect(12,4,226,44),"CALL A PLAY",26,Color.white);
            Box(LibraryButton,"QB REPLAY",16,Accent,Navy);
            Label(new Rect(width-340,4,330,44),Situation(),21,Accent);
            for (int i = 0; i < PlayPicker.Columns; i++)
            {
                Rect column = Card(i);
                Label(new Rect(column.x,46,column.width,29),Reads[i],16,ReadColors[i]);
                Fill(new Rect(column.x,76,column.width,3),ReadColors[i]);
            }

            GUI.BeginGroup(new Rect(0,PlayPicker.Top,width,PlayPicker.Height));
            for (int slot = 0; slot < PlayPicker.Count; slot++)
            {
                Rect r = Card(slot);
                if (r.yMax <= 0 || r.y >= PlayPicker.Height) continue;
                int play = PlayPicker.PlayAt(slot);
                Fill(r,Panel);
                Rect field = new Rect(r.x+5,r.y+37,r.width-10,r.height-42);
                Fill(field,new Color32(11,43,55,255));
                Label(new Rect(r.x,r.y,r.width,36),Playbook.Names[play],20,Color.white);
                var routes = game.Card(play);
                float spot = game.Drive.Spot;
                float depth = PlayPicker.Depth(routes,spot);
                float dx = (r.width-28)/(2*Game.Side);
                float dy = 116/depth;
                float line = r.yMax-48;
                for (int yards = 0; yards <= depth; yards += 5)
                {
                    float y = line-yards*dy;
                    Fill(new Rect(r.x+6,y,r.width-12,1),new Color(1,1,1,yards == 0 ? .45f : .15f));
                    if (yards > 0 && (depth < 18 || yards%10 == 0))
                        Label(new Rect(r.x+5,y-8,20,16),yards.ToString(),11,Muted);
                }
                GUI.DrawTexture(field,Diagram(play,routes,field,spot,depth,line));
                for (int j = 0; j < routes.Length; j++)
                {
                    Vector2 start = new Vector2(r.center.x+routes[j].Points[0].X*dx,line);
                    Fill(new Rect(start.x-4,start.y-4,8,8),colors[j]);
                    Label(new Rect(start.x-11,start.y+14,22,25),Numbers[j],16,colors[j]);
                }
            }
            GUI.EndGroup();
            ScrollIndicator(picker);
        }

        void ScrollIndicator(VerticalScroll scroll)
        {
            if (scroll.MaxScroll <= 0) return;
            float track = scroll.Height-12;
            float thumb = track*scroll.Height/(scroll.MaxScroll+scroll.Height);
            Fill(new Rect(width-11,scroll.Top+4,5,track),Panel);
            Fill(new Rect(width-11,scroll.Top+4+(track-thumb)*scroll.Offset/scroll.MaxScroll,5,thumb),Accent);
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
                if (edge[i] != Vector2.zero)
                {
                    Vector2 tip = p+edge[i]*29;
                    Vector2 wing = new Vector2(-edge[i].y,edge[i].x)*6;
                    Segment(tip,tip-edge[i]*7+wing,colors[i],3);
                    Segment(tip,tip-edge[i]*7-wing,colors[i],3);
                }
                Fill(new Rect(p.x-20,p.y-20,40,40),target == i ? Color.white : Navy);
                Box(new Rect(p.x-17,p.y-17,34,34),Numbers[i],24,colors[i],Navy);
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
                    bool enabled = target < 0 ? eligible[i] : i == target;
                    Rect r = Button(i);
                    Color tint = enabled ? colors[i] : Muted;
                    Fill(r,i == target ? Color.white : Navy);
                    Rect face = new Rect(r.x+3,r.y+3,r.width-6,r.height-10);
                    Box(face,Numbers[i],42,enabled ? tint : Panel,enabled ? Navy : Muted);
                    Fill(new Rect(face.x,face.yMax+1,face.width,4),tint*.75f);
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
            if (browsing) ReplayHud();
            else if (OnField) Hud();
            else if (game.State == Phase.Playbook) PlayCards();
            else Scoreboard();
            GUI.matrix = previous;
        }
    }
}
