using System;
using System.Collections.Generic;
using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        readonly List<ReplayClip> library = new();
        ReplayClip clip;
        bool browsing, playing;
        const float LibraryTop = 72, RowPitch = 94;
        readonly VerticalScroll replayScroll = new VerticalScroll(LibraryTop,H-LibraryTop);
        int scrubId = -1;
        float elapsed, speed = 1;
        Rect LibraryButton => new Rect(216,4,132,42);
        Rect Row(int i) => new Rect(22,i*RowPitch-replayScroll.Offset,width-44,RowPitch-10);
        Rect Timeline => new Rect(22,407,width-44,54);
        Rect Transport(int i) => new Rect(16+i*(width-24)/4,466,(width-24)/4-8,58);

        void OpenLibrary()
        {
            picker.Cancel();
            browsing = true;
            if (library.Count != 0) return;
            foreach (var asset in Resources.LoadAll<TextAsset>("Replays"))
            {
                try
                {
                    var item = JsonUtility.FromJson<ReplayClip>(asset.text);
                    if (item != null && item.Valid() &&
                        !library.Exists(c => c.gameId == item.gameId && c.playId == item.playId))
                        library.Add(item);
                    else Debug.LogWarning("Invalid or duplicate replay " + asset.name);
                }
                catch (ArgumentException) { Debug.LogWarning("Unreadable replay " + asset.name); }
            }
            library.Sort((a,b) => string.CompareOrdinal(a.title,b.title));
            replayScroll.SetContentHeight(library.Count*RowPitch);
        }

        void ReplayInput(int id, Vector2 p, double timestamp, bool down, bool up, bool canceled)
        {
            if (clip == null)
            {
                if (down && Mode.Contains(p))
                {
                    replayScroll.Cancel();
                    browsing = false;
                    return;
                }
                if (!replayScroll.Pointer(id,p.x,p.y,timestamp,down,up,canceled)) return;
                p.y -= LibraryTop;
                int index = Mathf.FloorToInt((p.y+replayScroll.Offset)/RowPitch);
                if (index < 0 || index >= library.Count || !Row(index).Contains(p)) return;
                clip = library[index];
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
                Fill(new Rect(0,0,width,H),Navy);
                Box(Mode,"PLAYBOOK",16,Panel,Color.white);
                Label(new Rect(148,8,width-296,52),"QB REPLAY",26,Accent);
                Label(Center,library.Count+" PLAYS",16,Muted);
                GUI.BeginGroup(new Rect(0,LibraryTop,width,replayScroll.Height));
                int first = Mathf.FloorToInt(replayScroll.Offset/RowPitch);
                for (int i=first; i<library.Count; i++)
                {
                    Rect r = Row(i);
                    if (r.y >= replayScroll.Height) break;
                    ReplayClip item = library[i];
                    Fill(r,Panel);
                    Fill(new Rect(r.x,r.y,5,r.height),Accent);
                    bool iconic = !string.IsNullOrEmpty(item.iconicDescription);
                    Label(new Rect(r.x+10,r.y+(iconic ? 0 : 6),r.width-110,iconic ? 28 : 36),item.title,22,Color.white);
                    Label(new Rect(r.x+10,r.y+(iconic ? 27 : 42),r.width-110,iconic ? 21 : 30),item.context,16,Muted);
                    Label(new Rect(r.xMax-100,r.y,96,iconic ? 48 : 84),item.Duration.ToString("0.0")+" s",20,Accent);
                    if (iconic)
                    {
                        bool wrap = font.wordWrap;
                        font.wordWrap = true;
                        Label(new Rect(r.x+10,r.y+47,r.width-20,37),item.iconicDescription,14,Accent);
                        font.wordWrap = wrap;
                    }
                }
                GUI.EndGroup();
                ScrollIndicator(replayScroll);
                if (library.Count == 0) Label(new Rect(0,225,width,60),"No valid replay files",20,Muted);
                return;
            }
            Box(Mode,motion ? "MOTION" : "JOYSTICK",17,Panel,SensorReady ? Color.white : Muted);
            Box(Center,"RECENTER",17,Panel,Color.white);
            Box(new Rect(148,8,width-296,52),clip.title,17,Navy,Color.white);
            if (!motion)
            {
                Fill(Pad,Panel);
                Vector2 knob = Pad.center+stick*42;
                Fill(new Rect(knob.x-16,knob.y-16,32,32),Accent);
            }
            var bar = Timeline;
            Fill(bar,Navy);
            Fill(new Rect(bar.x,bar.y+40,bar.width,4),Muted);
            float x = bar.width*elapsed/clip.Duration;
            Fill(new Rect(bar.x,bar.y+40,x,4),Accent);
            Fill(new Rect(bar.x+bar.width*clip.release/clip.Duration-1,bar.y+36,2,12),Color.white);
            Fill(new Rect(bar.x+bar.width*clip.caught/clip.Duration-1,bar.y+36,2,12),Color.white);
            Fill(new Rect(bar.x+x-5,bar.y+33,10,18),Color.white);
            string stage = elapsed >= clip.Duration ? "END" : elapsed >= clip.caught ? "CATCH" :
                           elapsed >= clip.release ? "PASS" : "POCKET";
            Label(new Rect(bar.x,bar.y,bar.width,32),$"{stage}     {elapsed:0.00} / {clip.Duration:0.00} s",16,Accent);
            Box(Transport(0),playing ? "PAUSE" : elapsed == 0 ? "SNAP" : elapsed >= clip.Duration ? "REPLAY" : "RESUME",18,Accent,Navy);
            Box(Transport(1),"RESET",18,Panel,Color.white);
            Box(Transport(2),speed+"x",18,Panel,Color.white);
            Box(Transport(3),"LIBRARY",18,Panel,Color.white);
        }
    }
}
