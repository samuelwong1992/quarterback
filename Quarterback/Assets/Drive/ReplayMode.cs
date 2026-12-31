using System;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        ReplayLibrary catalog;
        readonly List<ReplayGame> games = new();
        ReplayGame selectedGame;
        ReplayClip[] library;
        int situation;
        float gameOffset;
        string catalogError;
        string localRoot;
        const string GameAssets = "ReplayGames/";
        int RowCount => selectedGame == null ? games.Count : library.Length;

        Rect SituationTab(int i)
        {
            float step = (width-38)/ReplayLibrary.Categories.Length;
            return new Rect(22+i*step,59,step-6,46);
        }

        void ResetList(float offset = 0)
        {
            replayScroll.Cancel();
            replayScroll.SetContentHeight(RowCount*RowPitch);
            replayScroll.Scroll(offset-replayScroll.Offset);
        }

        void FilterLibrary(int index)
        {
            situation = index;
            selectedGame = null;
            library = null;
            games.Clear();
            if (catalog != null)
                foreach (var item in catalog.games)
                    if (item.category == index) games.Add(item);
            ResetList();
        }

        public static string LoadGameData(string localRoot, string name)
        {
            if (localRoot != null) return File.ReadAllText(Path.Combine(localRoot,name+".json"));
            var asset = Resources.Load<TextAsset>(GameAssets + name);
            if (asset == null) throw new FileNotFoundException(name);
            try { return name == "index" ? asset.text : ReplayLibrary.Unpack(asset.bytes); }
            finally { Resources.UnloadAsset(asset); }
        }

        void OpenGame(ReplayGame entry)
        {
            try
            {
                var file = JsonUtility.FromJson<ReplayGameFile>(LoadGameData(localRoot,entry.id));
                if (file == null || !file.Valid(entry)) throw new InvalidDataException(entry.id);
                gameOffset = replayScroll.Offset;
                selectedGame = entry;
                library = file.plays;
                catalogError = null;
                ResetList();
            }
            catch (Exception e)
            {
                catalogError = "Game unavailable";
                Debug.LogWarning("Replay game " + entry.id + " could not load. " + e.Message);
            }
        }

        ReplayClip clip;
        (int player, string label)[] perspectives;
        int viewer;
        Rect PerspectiveButton(int i)
        {
            float step = Mathf.Min(116,(width-24)/6);
            return new Rect(Mid+(i-3)*step+3,68,step-6,46);
        }
        bool playing;
        const float LibraryTop = 117;
        float RowPitch => selectedGame == null ? 119 : 141;
        readonly VerticalScroll replayScroll = new VerticalScroll(LibraryTop,H-LibraryTop);
        int scrubId = -1;
        float elapsed, speed = 1;
        Rect Row(int i) => new Rect(22,i*RowPitch-replayScroll.Offset,width-44,RowPitch-10);
        Rect Timeline => new Rect(22,407,width-44,54);
        Rect Transport(int i) => new Rect(16+i*(width-24)/4,466,(width-24)/4-8,58);

        void OpenLibrary()
        {
            game.LiveIt();
            catalogError = null;
            localRoot = null;
#if UNITY_EDITOR
            string root = Path.Combine(Application.dataPath,"..","ReplayLibrary");
#elif UNITY_IOS
            string root = Path.Combine(Application.streamingAssetsPath,"ReplayLibrary");
#else
            string root = Path.Combine(Application.persistentDataPath,"ReplayLibrary");
#endif
            if (File.Exists(Path.Combine(root,"index.json"))) localRoot = root;
            try
            {
                catalog = JsonUtility.FromJson<ReplayLibrary>(LoadGameData(localRoot,"index"));
                if (catalog == null || !catalog.Valid()) throw new InvalidDataException("Replay index");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Replay index could not load. " + e.Message);
                catalog = null;
                if (localRoot != null)
                {
                    localRoot = null;
                    var bundled = Resources.Load<TextAsset>(GameAssets+"index");
                    if (bundled != null)
                    {
                        var fallback = JsonUtility.FromJson<ReplayLibrary>(bundled.text);
                        if (fallback != null && fallback.Valid()) catalog = fallback;
                    }
                }
            }
            FilterLibrary(0);
        }

        void ReplayInput(int id, Vector2 p, double timestamp, bool down, bool up, bool canceled)
        {
            if (clip == null)
            {
                if (down && HomeButton.Contains(p))
                {
                    replayScroll.Cancel();
                    if (selectedGame == null) game.Home();
                    else
                    {
                        selectedGame = null;
                        library = null;
                        ResetList(gameOffset);
                    }
                    return;
                }
                if (down && p.y < LibraryTop)
                {
                    for (int i=0; i<ReplayLibrary.Categories.Length; i++)
                        if (SituationTab(i).Contains(p)) { catalogError = null; FilterLibrary(i); break; }
                    return;
                }
                if (!replayScroll.Pointer(id,p.x,p.y,timestamp,down,up,canceled)) return;
                p.y -= LibraryTop;
                int index = Mathf.FloorToInt((p.y+replayScroll.Offset)/RowPitch);
                if (index < 0 || index >= RowCount || !Row(index).Contains(p)) return;
                if (selectedGame == null) { OpenGame(games[index]); return; }
                clip = library[index];
                perspectives = clip.Perspectives();
                viewer = 0;
                field.SetUniforms(clip.Offense, clip.Defense, clip.offenseAway);
                field.ReplayActive(true);
                elapsed = 0;
                speed = 1;
                playing = false;
                ResetView();
                return;
            }
            if (down)
            {
                for (int i=0; i<perspectives.Length; i++)
                {
                    if (!PerspectiveButton(i).Contains(p)) continue;
                    viewer = perspectives[i].player;
                    return;
                }
                if (Transport(3).Contains(p))
                {
                    playing = false;
                    clip = null;
                    field.ReplayActive(false);
                    field.SetUniforms(null);
                    ResetView();
                    return;
                }
                if (Transport(0).Contains(p))
                {
                    if (elapsed >= clip.Duration) elapsed = 0;
                    if (scrubId == -1) playing = !playing;
                }
                else if (Transport(1).Contains(p)) { playing = false; elapsed = 0; }
                else if (Transport(2).Contains(p)) speed = speed == 1 ? .5f : speed == .5f ? .25f : 1;
                else if (Timeline.Contains(p) && scrubId == -1) { scrubId = id; playing = false; }
                else if (Center.Contains(p)) ResetView();
                else if (Mode.Contains(p) && SensorReady) { motion = !motion; ResetInput(); }
                else if (!motion && Pad.Contains(p) && stickId == -1) stickId = id;
            }
            if (id == scrubId)
            {
                elapsed = Mathf.InverseLerp(Timeline.x,Timeline.xMax,p.x)*clip.Duration;
                if (up) scrubId = -1;
            }
            if (id == stickId)
            {
                stick = Vector2.ClampMagnitude((p-Pad.center)/52,1);
                if (up) { stickId = -1; stick = Vector2.zero; }
            }
        }

        void ReplayUpdate()
        {
            if (clip == null) return;
            Look();
            if (playing && scrubId == -1)
            {
                elapsed = Mathf.Min(clip.Duration,elapsed+Time.unscaledDeltaTime*speed);
                if (elapsed >= clip.Duration) playing = false;
            }
            float eyeHeight = viewer == 0 ? QuarterbackEyeHeight : ReceiverEyeHeight;
            transform.position = Field.World(clip.At(viewer,elapsed),eyeHeight);
            field.Replay(clip,elapsed,viewer);
        }

        void ReplayTargetMarker()
        {
            if (viewer == clip.target) return;

            Vector3 helmet = field.ReplayHelmet(clip.target);
            Vector3 screen = view.WorldToScreenPoint(helmet + Vector3.up*.35f);
            Vector2 tip = GuiPoint(screen) - Vector2.up*4;
            // GUI coordinates increase downward. Point toward the receiver when off screen.
            Vector2 direction = Vector2.up;
            if (screen.z < view.nearClipPlane)
                tip = new Vector2(transform.InverseTransformPoint(helmet).x < 0 ? 0 : width,230);
            if (tip.x < 12) direction = Vector2.left;
            else if (tip.x > width-12) direction = Vector2.right;
            else if (tip.y < 118) direction = Vector2.down;
            tip.x = Mathf.Clamp(tip.x,12,width-12);
            tip.y = Mathf.Clamp(tip.y,130,Timeline.y-12);

            Vector2 basePoint = tip-direction*8;
            Vector2 wing = new Vector2(-direction.y,direction.x)*9;
            Segment(basePoint-wing,tip,Navy,7);
            Segment(basePoint+wing,tip,Navy,7);
            Segment(basePoint-wing,tip,Accent,4);
            Segment(basePoint+wing,tip,Accent,4);
        }

        void ReplayHud()
        {
            if (clip == null)
            {
                if (selectedGame == null) BackToMenu();
                else
                {
                    Box(HomeButton,"   GAMES",16,Panel,Color.white);
                    Chevron(HomeButton.center+Vector2.left*36,-1,Color.white);
                }
                Heading(new Rect(140,0,width-310,50),selectedGame == null ? "LIVE IT" : selectedGame.title,
                    26,Ice,TextAnchor.MiddleLeft);
                Label(new Rect(width-182,5,170,44),catalogError ??
                    RowCount+(selectedGame == null ? " GAMES" : " PLAYS"),16,Muted);
                for (int i=0; i<ReplayLibrary.Categories.Length; i++)
                {
                    bool active = i == situation;
                    Box(SituationTab(i),ReplayLibrary.Categories[i],width < 720 ? 12 : 16,
                        active ? Ice : Panel,active ? Navy : Color.white);
                }
                GUI.BeginGroup(new Rect(0,LibraryTop,width,replayScroll.Height));
                int first = Mathf.FloorToInt(replayScroll.Offset/RowPitch);
                for (int i=first; i<RowCount; i++)
                {
                    Rect r = Row(i);
                    if (r.y >= replayScroll.Height) break;
                    Fill(r,Panel);
                    Fill(new Rect(r.x,r.y,4,r.height),Ice);
                    if (selectedGame == null)
                    {
                        var entry = games[i];
                        Heading(new Rect(r.x+18,r.y+15,r.width-162,36),entry.title,26,Color.white,TextAnchor.MiddleLeft);
                        LeftLabel(new Rect(r.x+18,r.y+54,r.width-45,29),entry.context,16,Ice);
                        Label(new Rect(r.xMax-149,r.y+16,110,36),entry.count+" PLAYS",16,Muted);
                        Heading(new Rect(r.xMax-38,r.y+15,28,36),">",24,Ice);
                        continue;
                    }
                    ReplayClip item = library[i];
                    bool iconic = !string.IsNullOrEmpty(item.iconicDescription);
                    float y = r.y+(iconic ? 4 : 22);
                    Heading(new Rect(r.x+18,y,r.width-134,34),item.title.ToUpperInvariant(),26,Color.white,TextAnchor.MiddleLeft);
                    LeftLabel(new Rect(r.x+18,y+34,r.width-36,24),item.context,15,Ice);
                    Label(new Rect(r.xMax-114,y,80,34),item.Duration.ToString("0.0")+" s",17,Muted);
                    Heading(new Rect(r.xMax-38,y,28,34),">",24,Ice);
                    LeftLabel(new Rect(r.x+18,y+58,r.width-36,23),item.TrackingLabel,15,
                        item.fullPlay ? Accent : Color.white);
                    if (iconic)
                    {
                        bool wrap = font.wordWrap;
                        font.wordWrap = true;
                        LeftLabel(new Rect(r.x+18,y+81,r.width-36,41),item.iconicDescription,15,Muted);
                        font.wordWrap = wrap;
                    }
                }
                GUI.EndGroup();
                ScrollIndicator(replayScroll,Ice);
                if (RowCount == 0) Label(new Rect(0,225,width,60),"No valid replay files",20,Muted);
                return;
            }
            LookControls();
            ReplayTargetMarker();
            Box(new Rect(148,8,width-296,52),clip.title,17,Navy,Color.white);
            for (int i=0; i<perspectives.Length; i++)
            {
                var view = perspectives[i];
                bool active = view.player == viewer;
                Rect button = PerspectiveButton(i);
                Color ink = active ? Navy : Color.white;
                Fill(button,active ? Ice : Panel);
                if (view.player == clip.target)
                {
                    Label(new Rect(button.x,button.y+23,button.width,20),"TARGET",12,active ? Navy : Ice);
                    button.height = 26;
                }
                Label(button,view.label,17,ink);
            }
            var bar = Timeline;
            Fill(bar,Navy);
            Fill(new Rect(bar.x,bar.y+40,bar.width,4),Muted);
            float x = bar.width*elapsed/clip.Duration;
            Fill(new Rect(bar.x,bar.y+40,x,4),Ice);
            Fill(new Rect(bar.x+bar.width*clip.release/clip.Duration-1,bar.y+36,2,12),Color.white);
            Fill(new Rect(bar.x+bar.width*clip.caught/clip.Duration-1,bar.y+36,2,12),Color.white);
            Fill(new Rect(bar.x+x-5,bar.y+33,10,18),Color.white);
            string stage = elapsed >= clip.Duration ? "END" : elapsed >= clip.caught ? "CATCH" :
                           elapsed >= clip.release ? "PASS" : "POCKET";
            Label(new Rect(bar.x,bar.y,bar.width,32),$"{stage}     {elapsed:0.00} / {clip.Duration:0.00} s",16,Ice);
            Box(Transport(0),playing ? "PAUSE" : elapsed == 0 ? "PLAY" : elapsed >= clip.Duration ? "REPLAY" : "RESUME",18,Ice,Navy);
            Box(Transport(1),"RESET",18,Panel,Color.white);
            Box(Transport(2),speed+"x",18,Panel,Color.white);
            Box(Transport(3),"PLAYS",18,Panel,Color.white);
        }
    }
}
