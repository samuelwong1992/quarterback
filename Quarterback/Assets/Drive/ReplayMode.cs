using System;
using System.Collections.Generic;
using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        readonly List<ReplayClip> allClips = new(), library = new();
        static readonly string[] situations = { "ALL", "SUPER BOWL", "CONF. FINALS", "DIVISIONAL", "WILD CARD", "REGULAR" };
        int situation;

        Rect SituationTab(int i)
        {
            float step = (width-38)/situations.Length;
            return new Rect(22+i*step,59,step-6,46);
        }

        void FilterLibrary(int index)
        {
            situation = index;
            replayScroll.Cancel();
            replayScroll.Scroll(-replayScroll.Offset);
            library.Clear();
            foreach (var item in allClips)
                if (index == 0 || item.Situation == situations[index]) library.Add(item);
            replayScroll.SetContentHeight(library.Count*RowPitch);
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
        const float LibraryTop = 117, RowPitch = 119;
        readonly VerticalScroll replayScroll = new VerticalScroll(LibraryTop,H-LibraryTop);
        int scrubId = -1;
        float elapsed, speed = 1;
        Rect Row(int i) => new Rect(22,i*RowPitch-replayScroll.Offset,width-44,RowPitch-10);
        Rect Timeline => new Rect(22,407,width-44,54);
        Rect Transport(int i) => new Rect(16+i*(width-24)/4,466,(width-24)/4-8,58);

        void OpenLibrary()
        {
            game.LiveIt();
            if (allClips.Count != 0) { FilterLibrary(0); return; }
            foreach (var asset in Resources.LoadAll<TextAsset>("Replays"))
            {
                try
                {
                    var item = JsonUtility.FromJson<ReplayClip>(asset.text);
                    if (item == null || !item.Valid())
                    {
                        Debug.LogWarning("Invalid replay " + asset.name);
                        continue;
                    }
                    if (allClips.Exists(c => c.gameId == item.gameId && c.playId == item.playId))
                        Debug.LogWarning("Duplicate replay " + asset.name);
                    else allClips.Add(item);
                }
                catch (ArgumentException) { Debug.LogWarning("Unreadable replay " + asset.name); }
            }
            allClips.Sort((a,b) => string.CompareOrdinal(a.title,b.title));
            FilterLibrary(0);
        }

        void ReplayInput(int id, Vector2 p, double timestamp, bool down, bool up, bool canceled)
        {
            if (clip == null)
            {
                if (down && HomeButton.Contains(p))
                {
                    replayScroll.Cancel();
                    game.Home();
                    return;
                }
                if (down && p.y < LibraryTop)
                {
                    for (int i=0; i<situations.Length; i++)
                        if (SituationTab(i).Contains(p)) { FilterLibrary(i); break; }
                    return;
                }
                if (!replayScroll.Pointer(id,p.x,p.y,timestamp,down,up,canceled)) return;
                p.y -= LibraryTop;
                int index = Mathf.FloorToInt((p.y+replayScroll.Offset)/RowPitch);
                if (index < 0 || index >= library.Count || !Row(index).Contains(p)) return;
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
            transform.position = Field.World(clip.At(viewer,elapsed),EyeHeight);
            field.Replay(clip,elapsed,viewer);
        }

        void ReplayHud()
        {
            if (clip == null)
            {
                BackToMenu();
                Heading(new Rect(144,0,210,50),"LIVE IT",32,Ice,TextAnchor.MiddleLeft);
                Label(new Rect(width-204,5,192,44),library.Count+" PLAYS",16,Muted);
                for (int i=0; i<situations.Length; i++)
                {
                    bool active = i == situation;
                    Box(SituationTab(i),situations[i],width < 800 ? 13 : 16,
                        active ? Ice : Panel,active ? Navy : Color.white);
                }
                GUI.BeginGroup(new Rect(0,LibraryTop,width,replayScroll.Height));
                int first = Mathf.FloorToInt(replayScroll.Offset/RowPitch);
                for (int i=first; i<library.Count; i++)
                {
                    Rect r = Row(i);
                    if (r.y >= replayScroll.Height) break;
                    ReplayClip item = library[i];
                    Fill(r,Panel);
                    Fill(new Rect(r.x,r.y,4,r.height),Ice);
                    bool iconic = !string.IsNullOrEmpty(item.iconicDescription);
                    float y = r.y+(iconic ? 4 : 23);
                    Heading(new Rect(r.x+18,y,r.width-134,34),item.title.ToUpperInvariant(),26,Color.white,TextAnchor.MiddleLeft);
                    LeftLabel(new Rect(r.x+18,y+34,r.width-36,24),item.context,15,Ice);
                    Label(new Rect(r.xMax-114,y,80,34),item.Duration.ToString("0.0")+" s",17,Muted);
                    Heading(new Rect(r.xMax-38,y,28,34),">",24,Ice);
                    if (iconic)
                    {
                        bool wrap = font.wordWrap;
                        font.wordWrap = true;
                        LeftLabel(new Rect(r.x+18,y+58,r.width-36,41),item.iconicDescription,15,Muted);
                        font.wordWrap = wrap;
                    }
                }
                GUI.EndGroup();
                ScrollIndicator(replayScroll,Ice);
                if (library.Count == 0) Label(new Rect(0,225,width,60),"No valid replay files",20,Muted);
                return;
            }
            LookControls();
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
            Box(Transport(0),playing ? "PAUSE" : elapsed == 0 ? "SNAP" : elapsed >= clip.Duration ? "REPLAY" : "RESUME",18,Ice,Navy);
            Box(Transport(1),"RESET",18,Panel,Color.white);
            Box(Transport(2),speed+"x",18,Panel,Color.white);
            Box(Transport(3),"LIBRARY",18,Panel,Color.white);
        }
    }
}
