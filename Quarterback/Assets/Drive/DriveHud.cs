using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        static readonly Color Navy = new Color32(7,14,28,255);
        static readonly Color Panel = new Color32(23,37,58,248);
        static readonly Color Accent = new Color32(206,255,45,255);
        static readonly Color Muted = new Color32(170,190,213,255);
        readonly Color[] colors = new Color[5];
        static readonly Color Ice = new Color32(103,207,255,255);
        GUIStyle font, display;
        Texture2D modeArt;

        void LoadModeArt()
        {
            // Ship the PNG unchanged. Decode once into an uncompressed texture on
            // every target, including simulators with limited GPU format support.
            var source = Resources.Load<TextAsset>("ModePortraits");
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
            if (source != null && ImageConversion.LoadImage(texture,source.bytes,true))
            {
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                modeArt = texture;
#if UNITY_EDITOR
                StartCoroutine(CheckMenuPortraits());
#endif
            }
            else
            {
                Destroy(texture);
                Debug.LogError("Could not decode Resources/ModePortraits.bytes");
            }
            if (source != null) Resources.UnloadAsset(source);
        }

        static Rect PortraitArea(Rect card) => new Rect(card.x+1,card.y+1,card.width-2,251);

#if UNITY_EDITOR
        // A valid texture reference can still draw black. Check the composited
        // Game view once, away from the tags and text, without saving a screenshot.
        System.Collections.IEnumerator CheckMenuPortraits()
        {
            yield return new WaitForEndOfFrame();
            if (game.State != Phase.Menu || scale <= 0) yield break;
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            foreach (bool replay in new[] { false, true })
            {
                Rect area = PortraitArea(ModeCard(replay));
                int colored = 0;
                for (int row = 1; row < 12; row++)
                    for (int col = 1; col < 16; col++)
                    {
                        float x = safe.xMin + (area.x + area.width*col/16)*scale;
                        float y = safe.yMax - (area.y + 220f*row/12)*scale;
                        Color pixel = frame.GetPixelBilinear(x/Screen.width,y/Screen.height);
                        // Expect blue stadium lights on Live It and yellow on Play Now.
                        if ((replay ? pixel.b-pixel.r : pixel.g-pixel.b) > .2f) colored++;
                    }
                if (colored < 20)
                    Debug.LogError((replay ? "Live It" : "Play Now")+" portrait missing or incorrect in the rendered menu.");
            }
            Destroy(frame);
        }
#endif

        void Heading(Rect r, string text, int size, Color ink, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            display.alignment = anchor;
            display.fontSize = size;
            display.normal.textColor = ink;
            GUI.Label(r,text,display);
        }

        void BackToMenu()
        {
            Box(HomeButton,"   MENU",16,Panel,Color.white);
            Chevron(HomeButton.center+Vector2.left*36,-1,Color.white);
        }

        static void Chevron(Vector2 tip, float direction, Color ink)
        {
            Segment(tip,tip+new Vector2(-direction*7,-7),ink,3);
            Segment(tip,tip+new Vector2(-direction*7,7),ink,3);
        }

        void MainMenu()
        {
            float left = ModeCard(false).x;
            for (int i=0; i<3; i++)
                Segment(new Vector2(left+4+i*11,66),new Vector2(left+15+i*11,32),Accent,7);
            Heading(new Rect(left+49,16,300,62),"QUARTERBACK",44,Color.white,TextAnchor.MiddleLeft);
            Label(new Rect(width-left-168,25,168,50),"SELECT MODE",17,Muted);
            DrawMode(false);
            DrawMode(true);
        }

        void DrawMode(bool replay)
        {
            Rect card = ModeCard(replay);
            Color tint = replay ? Ice : Accent;
            Fill(card,Panel);
            if (modeArt != null)
            {
                // Clip the full sheet to one portrait using the playbook's normal
                // GUI texture path. Bleed two units past the edge to hide the seam.
                Rect art = PortraitArea(card);
                float half = art.width+4;
                float height = 2*half*modeArt.height/modeArt.width;
                GUI.BeginGroup(art);
                GUI.DrawTexture(new Rect(replay ? -half-2 : -2,0,2*half,height),modeArt);
                GUI.EndGroup();
            }
            float x = card.x+22;
            string tag = replay ? "QB REPLAY" : game.CanResume ? "RESUME DRIVE" : "80-YARD DRIVE";
            Box(new Rect(x,card.y+239,140,27),tag,14,tint,Navy);
            Heading(new Rect(x-2,card.y+260,card.width-30,80),replay ? "LIVE IT" : "PLAY NOW",
                60,Color.white,TextAnchor.MiddleLeft);
            string detail = replay ? "Relive real plays as the QB." :
                game.CanResume ? Situation() : "Call the play and lead the drive.";
            LeftLabel(new Rect(x,card.y+344,card.width-32,40),detail,16,Color.white);
            Chevron(new Vector2(card.xMax-23,card.y+305),1,tint);
            Fill(new Rect(card.x,card.yMax-5,card.width,5),tint);
        }

        void LeftLabel(Rect area, string text, int size, Color ink)
        {
            font.alignment = TextAnchor.MiddleLeft;
            Label(area,text,size,ink);
            font.alignment = TextAnchor.MiddleCenter;
        }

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

        static void Rounded(Rect area, Color color, float radius)
        {
            GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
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
            if (modeArt != null) Destroy(modeArt);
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
            BackToMenu();
            Heading(new Rect(144,0,208,50),"CALL A PLAY",32,Color.white,TextAnchor.MiddleLeft);
            Label(new Rect(width-340,4,330,44),Situation(),20,Accent);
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
                Fill(field,new Color32(13,27,42,255));
                Heading(new Rect(r.x,r.y,r.width,36),Playbook.Names[play].ToUpperInvariant(),23,Color.white);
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
            ScrollIndicator(picker,Accent);
        }

        void ScrollIndicator(VerticalScroll scroll, Color tint)
        {
            if (scroll.MaxScroll <= 0) return;
            float track = scroll.Height-12;
            float thumb = track*scroll.Height/(scroll.MaxScroll+scroll.Height);
            Fill(new Rect(width-11,scroll.Top+4,5,track),Panel);
            Fill(new Rect(width-11,scroll.Top+4+(track-thumb)*scroll.Offset/scroll.MaxScroll,5,thumb),tint);
        }

        void DriveSummary(string reason, Color tint)
        {
            var s = game.Drive;
            BackToMenu();
            Heading(new Rect(0,4,width,50),"DRIVE STATS",37,Color.white);
            Label(new Rect(0,52,width,30),reason,18,tint);

            float pitch = Mathf.Min(255,(width-32)/3);
            void Stat(int index, string caption, string value)
            {
                float x = Mid + (index%3-1.5f)*pitch;
                float y = 94 + index/3*86;
                Rect cell = new Rect(x+4,y,pitch-8,78);
                Fill(cell,Panel);
                Label(new Rect(cell.x,y+5,cell.width,23),caption,15,Muted);
                Heading(new Rect(cell.x,y+25,cell.width,48),value,36,index < 3 ? Accent : Color.white);
            }

            string PerCatch(float value) => s.Completions == 0 ? "-" : value.ToString("0.0");
            Stat(0,"PLAYS",s.Plays.ToString());
            Stat(1,"TOTAL YARDS",s.TotalYards.ToString("0.#"));
            Stat(2,"YARDS / PLAY",s.YardsPerPlay.ToString("0.0"));
            Stat(3,"COMP / ATT",s.Completions+" / "+s.Attempts);
            Stat(4,"COMPLETION %",s.Attempts == 0 ? "-" : (100f*s.Completions/s.Attempts).ToString("0.#")+"%");
            Stat(5,"SACKS",s.Sacks.ToString());
            Stat(6,"AIR YARDS",s.AirYards.ToString("0.#"));
            Stat(7,"AIR YDS / CATCH",PerCatch(s.AverageAir));
            Stat(8,"LONGEST GAIN",PerCatch(s.Longest));
            Stat(9,"TOTAL YAC",s.Yac.ToString("0.#"));
            Stat(10,"YAC / CATCH",PerCatch(s.AverageYac));
            Stat(11,"YARDS / CATCH",s.Completions == 0 ? "-" : (s.TotalYards/s.Completions).ToString("0.0"));
            Box(Action,"PLAY AGAIN",22,Accent,Navy);
        }

        void Scoreboard()
        {
            var s = game.Drive;
            bool win = s.Last == Outcome.Touchdown;
            string reason = win ? "TOUCHDOWN" : s.Last == Outcome.Interception ? "INTERCEPTION" :
                s.Last == Outcome.Safety ? "SAFETY" : "TURNOVER ON DOWNS";
            Color tint = s.Over && !win ? ReadColors[2] : Accent;
            if (game.State == Phase.Result)
            {
                DriveSummary(reason,tint);
                return;
            }
            string title = new[]{"SACK","DROPPED","BATTED DOWN","INTERCEPTION","TACKLED","OUT OF BOUNDS","SAFETY","TOUCHDOWN"}[(int)s.Last];
            string detail = s.Over ? (reason == title ? "DRIVE COMPLETE" : reason) : Situation();
            if (s.Gain != 0) detail = s.Gain.ToString("+0.#;-0.#")+" YD    /    "+detail;
            Fill(new Rect(Mid-266,114,532,208),Navy);
            Fill(new Rect(Mid-266,114,532,5),tint);
            Label(new Rect(Mid-200,133,400,32),"PLAY RESULT",16,Muted);
            Heading(new Rect(0,158,width,88),title,66,Color.white);
            Label(new Rect(0,247,width,48),detail,21,tint);
            Box(Action,s.Over ? "DRIVE STATS" : "NEXT PLAY",22,Accent,Navy);
        }

        void LookControls()
        {
            Box(Mode,motion ? "MOTION" : "JOYSTICK",17,Panel,SensorReady ? Color.white : Muted);
            Box(Center,"RECENTER",17,Panel,Color.white);
            if (motion) return;
            // Match the circular range of the thumb stick.
            Rounded(Pad,new Color(.03f,.1f,.18f,.68f),62);
            Vector2 p = Pad.center+stick*42;
            Rounded(new Rect(p.x-21,p.y-21,42,42),Color.white,21);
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
            LookControls();
            if (!motion) Box(Hand,right ? "RIGHT" : "LEFT",17,Panel,Accent);
            if (ready)
            {
                Box(new Rect(Mid-155,68,310,43),Situation(),21,Navy,Color.white);
                Rounded(Snap,Accent,12);
                Heading(Snap,"SNAP",34,Navy);
            }
            if (live)
            {
                float left = (float)(Gesture.Clock-game.Time);
                Color timer = left < 1 ? colors[2] : Accent;
                Box(new Rect(Mid-58,8,116,52),left.ToString("0.00"),29,Navy,timer);
                Fill(new Rect(Mid-58,8,116*left/(float)Gesture.Clock,4),timer);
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
                    Rounded(r,i == target ? Color.white : Navy,14);
                    Rect face = new Rect(r.x+4,r.y+4,r.width-8,r.height-10);
                    Rounded(face,enabled ? tint : Panel,11);
                    Heading(face,Numbers[i],50,enabled ? Navy : Muted);
                }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || scale <= 0) return;
            if (font == null)
            {
                font = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                display = new GUIStyle { font = Resources.Load<Font>("Display"), clipping = TextClipping.Clip };
                for (int i = 0; i < 5; i++) ColorUtility.TryParseHtmlString("#"+Field.Ink[i],out colors[i]);
            }
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));
            Rect screen = new Rect(-safe.xMin/scale,(safe.yMax-Screen.height)/scale,Screen.width/scale,Screen.height/scale);
            if (game.State == Phase.Menu || game.State == Phase.Playbook ||
                (game.State == Phase.LiveIt && clip == null)) Fill(screen,Navy);
            else if (game.State == Phase.Result || game.State == Phase.Resolution)
                Fill(screen,new Color(.02f,.04f,.09f,.72f));

            if (game.State == Phase.Menu) MainMenu();
            else if (game.State == Phase.LiveIt) ReplayHud();
            else if (OnField) Hud();
            else if (game.State == Phase.Playbook) PlayCards();
            else Scoreboard();
            GUI.matrix = previous;
        }
    }
}
