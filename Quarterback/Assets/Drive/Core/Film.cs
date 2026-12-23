using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Quarterback
{
    [Serializable]
    public sealed class Film
    {
        public ReplayClip Clip=new ReplayClip();
        public List<float> Times=new List<float>(), Ball=new List<float>();
        [NonSerialized] readonly List<float> Tracks=new List<float>();
        public bool Eleven;
        public string Label;
        public float Line;
        public int Count=>Times.Count;
        public bool Ready=>Clip?.times!=null && Times!=null && Count>=2 && Clip.times.Length==Count &&
            Clip.xy?.Length==Count*44 && Ball?.Count==Count*3 && Clip.target>=1 && Clip.target<=5 &&
            Clip.Duration>0;

        public void Sample(Game g)
        {
            if(g.Defense==null || Clip.times!=null) return;
            float t=(float)g.Time;
            bool finished=g.State!=Phase.Live && g.State!=Phase.Flight && g.State!=Phase.Run;
            if (Count>0 && (t<=Times[Count-1] || (!finished && t-Times[Count-1]<.032f))) return;
            if (Count==0)
            {
                Eleven=g.Rush!=null;
                Line=g.Line;
                Clip.offenseCode=g.Match?.Home?.Code;
                Clip.defenseCode=g.Match?.Away.Code;
                Clip.offenseAway=g.Match?.Career?.Road==true;
                Clip.gameId="film";
                Clip.title=Playbook.Names[g.Play];
                Clip.target=1;
                Clip.release=Clip.caught=99;
            }
            if(g.Throw.Target>=0) Clip.target=g.Throw.Target+1;
            if(g.Throw.Release<=g.Time) Clip.release=(float)g.Throw.Release;
            if(g.State==Phase.Run || (finished && g.Height<1.4f)) Clip.caught=Math.Min(Clip.caught,t);
            Times.Add(t);
            void Add(V v) { Tracks.Add(v.X); Tracks.Add(v.Y); }
            Add(g.QB);
            foreach(var v in g.Receivers) Add(v);
            V LineAt(int i,bool d)
            {
                if (Eleven) return new V(0,Line)+g.Rush.At(i,d,Math.Min(t,Clip.release));
                return i==2 ? new V(0,Line-6)+Pocket.At(d,t) : new V(60+i,Line);
            }
            for(int i=0;i<5;i++) Add(LineAt(i,false));
            for(int i=0;i<5;i++) Add(LineAt(i,true));
            foreach(var v in g.Defense.Players) Add(v);
            Ball.Add(g.Ball.X); Ball.Add(g.Height); Ball.Add(g.Ball.Y);
            if (!finished) return;
            Clip.times=Times.ToArray();
            Clip.xy=Tracks.ToArray();
            Label=(g.Match?.Career==null ? "" : $"S{g.Match.Season} W{g.Match.Week} {Clip.offenseCode}  ")+Clip.title+"   /   "+g.Drive.Last+"   "+g.Drive.Gain.ToString("+0;-0;0")+" yd";
        }

        public V BallAt(float time,out float height)
        {
            int i=Times.BinarySearch(time);
            int end=Math.Clamp(i<0 ? ~i : i,1,Count-1);
            float t=Math.Clamp((time-Times[end-1])/(Times[end]-Times[end-1]),0,1);
            float Value(int axis)
            {
                int j=end*3+axis;
                return Ball[j-3]+(Ball[j]-Ball[j-3])*t;
            }
            height=Value(1);
            return new V(Value(0),Value(2));
        }
    }

    public static class Challenge
    {
        // Project along the original receiver tracks and contest the chosen flight.
        public static int Grade(ReplayClip clip,int receiver,float time,out string outcome)
        {
            if(receiver<1 || receiver>5 || time>=clip.Duration)
            {
                outcome="Time expired";
                return 0;
            }
            V origin=clip.At(0,time);
            float flight=.1f;
            for(int i=0;i<12;i++) flight=Math.Max(.1f,V.Distance(origin,clip.At(receiver,time+flight))/25);
            if(time+flight>clip.Duration+.05f)
            {
                outcome="Beyond tracking window";
                return 0;
            }
            V end=clip.At(receiver,time+flight);
            for(int i=1;i<=48;i++)
            {
                float u=i/48f;
                V ball=V.Lerp(origin,end,u);
                float height=2-.55f*u+12*u*(1-u)*Math.Min(1,flight);
                if(height>2.8f) continue;
                for(int db=11;db<22;db++)
                    if(V.Distance(clip.At(db,time+u*flight),ball)<.85f)
                    {
                        outcome="Contested • incomplete";
                        return 0;
                    }
            }
            outcome=$"Complete   {end.Y-clip.At(6,0).Y:+0;-0;0} yd";
            return 60+(receiver==clip.target ? 20 : 0)+(int)Math.Max(0,20-20*Math.Abs(time-clip.release));
        }
    }
}
