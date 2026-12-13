using System;
using System.Collections.Generic;
using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        readonly List<ReplayClip> tracked = new(), practice = new();
        bool showPractice;
        List<ReplayClip> Library => showPractice ? practice : tracked;
        Rect LibraryTab(bool drills) => new Rect(width-(drills ? 159 : 314),5,147,44);
        ReplayClip clip;
        bool playing;
        const float LibraryTop = 64, RowPitch = 119;
        readonly VerticalScroll replayScroll = new VerticalScroll(LibraryTop,H-LibraryTop);
        int scrubId = -1;
        float elapsed, speed = 1;
        Rect Row(int i) => new Rect(22,i*RowPitch-replayScroll.Offset,width-44,RowPitch-10);
        Rect Timeline => new Rect(22,407,width-44,54);
        Rect Transport(int i) => new Rect(16+i*(width-24)/4,466,(width-24)/4-8,58);

        void OpenLibrary()
        {
            game.LiveIt();
            if (tracked.Count + practice.Count != 0)
            {
                SelectLibrary(false);
                return;
            }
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
                    var list = item.Practice ? practice : tracked;
                    if (list.Exists(c => c.gameId == item.gameId && c.playId == item.playId))
                        Debug.LogWarning("Duplicate replay " + asset.name);
                    else list.Add(item);
                }
                catch (ArgumentException) { Debug.LogWarning("Unreadable replay " + asset.name); }
            }
            tracked.Sort((a,b) => string.CompareOrdinal(a.title,b.title));
            practice.Sort((a,b) => string.CompareOrdinal(a.title,b.title));
            SelectLibrary(false);
        }

        void SelectLibrary(bool drills)
        {
            showPractice = drills;
            replayScroll.Cancel();
            replayScroll.Scroll(-replayScroll.Offset);
            replayScroll.SetContentHeight(Library.Count*RowPitch);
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
                if (down && (LibraryTab(false).Contains(p) || LibraryTab(true).Contains(p)))
                {
                    SelectLibrary(LibraryTab(true).Contains(p));
                    return;
                }
                if (!replayScroll.Pointer(id,p.x,p.y,timestamp,down,up,canceled)) return;
                p.y -= LibraryTop;
                int index = Mathf.FloorToInt((p.y+replayScroll.Offset)/RowPitch);
                if (index < 0 || index >= Library.Count || !Row(index).Contains(p)) return;
                clip = Library[index];
                field.ReplayActive(true);
                elapsed = 0;
                speed = 1;
                playing = false;
                ResetView();
                return;
            }
            if (down)
            {
                if (Transport(3).Contains(p))
                {
                    playing = false;
                    clip = null;
                    field.ReplayActive(false);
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
            transform.position = Field.World(clip.At(0,elapsed),1.92f);
            field.Replay(clip,elapsed);
        }

        void ReplayHud()
        {
            if (clip == null)
            {
                BackToMenu();
                Heading(new Rect(144,0,210,50),"LIVE IT",32,Ice,TextAnchor.MiddleLeft);
                Box(LibraryTab(false),"REAL PLAYS  "+tracked.Count,15,showPractice ? Panel : Ice,showPractice ? Muted : Navy);
                Box(LibraryTab(true),"PRACTICE  "+practice.Count,15,showPractice ? Ice : Panel,showPractice ? Navy : Muted);
                GUI.BeginGroup(new Rect(0,LibraryTop,width,replayScroll.Height));
                int first = Mathf.FloorToInt(replayScroll.Offset/RowPitch);
                for (int i=first; i<Library.Count; i++)
                {
                    Rect r = Row(i);
                    if (r.y >= replayScroll.Height) break;
                    ReplayClip item = Library[i];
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
                if (Library.Count == 0) Label(new Rect(0,225,width,60),"No valid replay files",20,Muted);
                return;
            }
            LookControls();
            Box(new Rect(148,8,width-296,52),clip.title,17,Navy,Color.white);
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
