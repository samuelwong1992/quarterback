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
        Texture2D modeArt, teamArt, statsBombLogo;

        void LoadModeArt()
        {
            modeArt = LoadSheet("ModePortraits");
            teamArt = LoadSheet("TeamAndSettings");
#if UNITY_EDITOR
            StartCoroutine(CheckMenuPortraits());
#endif
        }

        static Texture2D LoadSheet(string name)
        {
            // Ship the PNG unchanged. Decode once into an uncompressed texture on
            // every target, including simulators with limited GPU format support.
            var source = Resources.Load<TextAsset>(name);
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
            if (source != null && ImageConversion.LoadImage(texture,source.bytes,true))
            {
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
            }
            else
            {
                Destroy(texture);
                texture = null;
                Debug.LogError($"Could not decode Resources/{name}.bytes");
            }
            if (source != null) Resources.UnloadAsset(source);
            return texture;
        }

#if UNITY_EDITOR
        // A valid texture reference can still draw black. Check the composited
        // Game view once, away from the tags and text, without saving a screenshot.
        System.Collections.IEnumerator CheckMenuPortraits()
        {
            yield return new WaitForEndOfFrame();
            if (game.State != Phase.Menu || scale <= 0) yield break;
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            foreach (MenuOption option in System.Enum.GetValues(typeof(MenuOption)))
            {
                Rect area = ModeCard(option);
                int colored = 0;
                for (int row = 1; row < 12; row++)
                    for (int col = 1; col < 16; col++)
                    {
                        float x = safe.xMin + (area.x + area.width*col/16)*scale;
                        float y = safe.yMax - (area.y + area.height*.55f*row/12)*scale;
                        Color pixel = frame.GetPixelBilinear(x/Screen.width,y/Screen.height);
                        float contrast = option switch
                        {
                            MenuOption.QuickPlay => pixel.g-pixel.b,
                            MenuOption.LiveIt => pixel.b-pixel.r,
                            MenuOption.PlayGame => pixel.r-pixel.b,
                            _ => pixel.b-pixel.g
                        };
                        if (contrast > .2f) colored++;
                    }
                if (colored < 20)
                    Debug.LogError(option+" portrait missing or incorrect in the rendered menu.");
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
            if (showingCredits)
            {
                Acknowledgements();
                return;
            }
            Box(Extra(0),"FILM ROOM",17,Panel,Color.white);
            Box(Extra(1),"GAME DAY",17,Panel,Accent);
            Rect first = ModeCard(MenuOption.QuickPlay);
            float left = first.x, y = first.y-48;
            for (int i=0; i<3; i++)
                Segment(new Vector2(left+4+i*11,y+17),new Vector2(left+15+i*11,y-17),Accent,7);
            FitTitle(new Rect(left+45,y-31,CareerButton.x-left-54,62),"QUARTERBACK",44,Color.white);
            Box(CareerButton,"CAREER",18,Accent,Navy);
            Box(FormatButton,game.Eleven ? "11 v 11" : "7 v 7",18,Panel,Ice);
            Rect credits = CreditsButton;
            Rounded(credits,Panel,12);
            Label(credits,"Credits",16,Ice);

            DrawMode(MenuOption.QuickPlay,modeArt,Accent,"QUICK PLAY",
                game.CanResume ? "RESUME DRIVE" : "80-YARD DRIVE",
                game.CanResume ? Situation() : "Call the play and lead the drive.");
            DrawMode(MenuOption.LiveIt,modeArt,Ice,"LIVE IT","REPLAY","Replay as a QB, WR or RB.");
            DrawMode(MenuOption.PlayGame,teamArt,new Color32(255,164,79,255),
                "PLAY GAME","TEAM PLAY","Lead your team to victory.");
        }

        void Acknowledgements()
        {
            BackToMenu();
            Heading(new Rect(Mid-200,4,400,48),"ACKNOWLEDGEMENTS",30,Color.white);
            Rounded(new Rect(Mid-299,61,598,381),Panel,16);
            Rounded(new Rect(Mid-165,75,330,76),Color.white,10);
            if (statsBombLogo == null) statsBombLogo = Resources.Load<Texture2D>("StatsBomb");
            if (statsBombLogo != null)
                GUI.DrawTexture(new Rect(Mid-140,85,280,56),statsBombLogo,ScaleMode.ScaleToFit);
            Label(new Rect(Mid-285,154,570,32),"Tracking data provided by StatsBomb",21,Color.white);
            Label(new Rect(Mid-285,193,570,26),"The local research library uses StatsBomb Open Data",16,Muted);
            Label(new Rect(Mid-285,217,570,26),"to study player movement in NFL games.",16,Muted);
            Box(CreditLink(0),"View data source",17,Ice,Navy);
            Box(CreditLink(1),"Public Data User Agreement",16,Navy,Ice);
            Label(new Rect(Mid-290,320,580,28),"American Football Player by Stuffed Dog Digital",18,Color.white);
            Label(new Rect(Mid-290,346,580,26),"Adapted mesh, uniform, rig and animations",16,Muted);
            Box(CreditLink(2),"View player model",17,Ice,Navy);
            Box(CreditLink(3),"CC BY 4.0 license",16,Navy,Ice);
            Label(new Rect(Mid-325,453,650,26),"Other replay sources",16,Ice);
            Label(new Rect(Mid-325,480,650,32),"nflverse  /  NFL Big Data Bowl  /  Internet Archive tracking data",16,Muted);
        }

        void DrawMode(MenuOption option, Texture2D sheet, Color tint, string title, string tag, string detail)
        {
            Rect card = ModeCard(option);
            if (sheet != null)
            {
                bool rightHalf = option == MenuOption.LiveIt;
                GUI.BeginGroup(card);
                GUI.DrawTexture(new Rect(rightHalf ? -card.width : 0,0,2*card.width,card.height),sheet);
                GUI.EndGroup();
            }

            float w = card.width, x = card.x+w*.055f;
            float y = card.yMax-w*.46f;
            Fill(new Rect(card.x,y,w,card.yMax-y),new Color32(7,14,28,174));
            Box(new Rect(x,y-w*.05f,w*.58f,w*.10f),tag,Mathf.RoundToInt(w*.055f),tint,Navy);
            Heading(new Rect(x,y+w*.055f,w*.88f,w*.23f),title,
                Mathf.RoundToInt(w*.18f),Color.white,TextAnchor.MiddleLeft);
            Chevron(new Vector2(card.xMax-w*.05f,y+w*.17f),1,tint);
            bool wrap = font.wordWrap;
            font.wordWrap = true;
            LeftLabel(new Rect(x-3,y+w*.245f,w*.89f+6,w*.20f),detail,
                Mathf.Max(11,Mathf.RoundToInt(w*.062f)),Color.white);
            font.wordWrap = wrap;
            Fill(new Rect(card.x,card.yMax-4,w,4),tint);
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
            field?.ReleaseRoster();
            if (modeArt != null) Destroy(modeArt);
            if (teamArt != null) Destroy(teamArt);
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
                for (int k = 1; k < routes[j].DiagramPointCount; k++)
                {
                    Vector2 b = Map(points[k]);
                    Stroke(a,b,colors[j],3);
                    if (k == routes[j].DiagramPointCount-1)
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
            if (game.Match == null) BackToMenu();
            else Box(HomeButton,"QUIT GAME",15,Panel,Muted);
            if (game.Match == null)
            {
                Heading(new Rect(136,0,178,50),"CALL A PLAY",26,Color.white,TextAnchor.MiddleLeft);
                Label(new Rect(width-240,4,230,44),Situation(),18,Accent);
            }
            else
            {
                Label(new Rect(125,4,190,44),MatchScore(),16,Color.white);
                Box(ToolsButton,game.Match.Conversion ? "2 PT TRY" : game.CanKick ? "KICK / PLAN" : "CLOCK / PLAN",14,Accent,Navy);
                Label(new Rect(width-250,4,248,44),Situation(),16,Accent);
            }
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
                FitTitle(new Rect(r.x+4,r.y,r.width-8,36),Playbook.Names[play].ToUpperInvariant(),23,Color.white);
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
            if (game.Match != null)
            {
                if (game.State == Phase.Result) { MatchSummary(); return; }
                Box(new Rect(Mid-140,32,280,48),MatchScore(),21,Navy,Color.white);
                if (game.BetweenDrives) { DriveRecap(); return; }
            }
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
            string title = new[]{"SACK","DROPPED","BATTED DOWN","INTERCEPTION","TACKLED","OUT OF BOUNDS","SAFETY","TOUCHDOWN","OFF TARGET","SPIKE","KNEEL"}[(int)s.Last];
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
            DrawDecisionStick();
        }

        void DrawDecisionStick()
        {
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
            if (game.Match != null)
                Box(new Rect(Mid-114,114,228,32),MatchScore(),17,Navy,Color.white);
            LookControls();
            if (!motion) Box(Hand,right ? "RIGHT" : "LEFT",17,Panel,Accent);
            if (ready)
            {
                Box(new Rect(Mid-155,68,310,43),Situation(),21,Navy,Color.white);
                if (!string.IsNullOrEmpty(game.Read))
                    Box(new Rect(Mid-96,150,192,30),game.Read,16,Navy,Ice);
                Box(ProtectButton,"PROTECTION",16,Panel,Ice);
                Rounded(Snap,Accent,12);
                Heading(Snap,"SNAP",34,Navy);
            }
            if (live)
            {
                if(game.Throw.Target<0) Box(PumpButton,game.Faking ? "FAKE" : game.FakeUntil>0 ? "USED" : "PUMP",18,Panel,Ice);
                float left = (float)(game.Throw.Limit-game.Time);
                Color timer = left < 1 ? colors[2] : Accent;
                Box(new Rect(Mid-58,8,116,52),left.ToString("0.00"),29,Navy,timer);
                Fill(new Rect(Mid-58,8,116*left/(float)game.Throw.Limit,4),timer);
                if (target >= 0)
                    Fill(new Rect(Mid-58,60,116*(float)(1-(game.Throw.Release-game.Time)/game.Throw.Delay),5),colors[target]);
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
                    if (game.Match!=null)
                    {
                        face.height -= 22;
                        string name = game.Match.Home.Offense[i].Substring(3);
                        FitTitle(new Rect(face.x,face.yMax-4,face.width,23),name,16,enabled ? Navy : Muted);
                    }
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
            if(sheet!=Sheet.Film)
            {
                if (game.State == Phase.Menu || game.State == Phase.Teams || game.State == Phase.Playbook ||
                    (game.State == Phase.LiveIt && clip == null)) Fill(screen,Navy);
                else if (game.State == Phase.Result || game.State == Phase.Resolution)
                    Fill(screen,new Color(.02f,.04f,.09f,.72f));
            }

            if(sheet==Sheet.Closed) Atmosphere();
            if(sheet!=Sheet.Closed) ToolsScreen();
            else if (confirmingQuit) ConfirmQuitScreen();
            else if (game.State == Phase.Menu) MainMenu();
            else if (game.State == Phase.LiveIt) ReplayHud();
            else if (OnField) Hud();
            else if (game.State == Phase.Teams) TeamSelect();
            else if (game.State == Phase.Playbook) PlayCards();
            else
            {
                Scoreboard();
                if(tape?.Clip.times!=null) Box(ReviewButton,"REPLAY",18,Panel,Ice);
            }
            GUI.matrix = previous;
        }
    }
}
