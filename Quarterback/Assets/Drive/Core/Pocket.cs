using System;
using System.Numerics;

namespace Quarterback
{
    // A rush lane has a contested block, an escape around the shoulder and a run to the QB.
    public sealed class PassRush
    {
        readonly float[] baseline=new float[5], release = new float[5], travel = new float[5];
        public int StrongestBlock { get; private set; }
        public float EscapeTime(int lane) => release[lane];
        public int FirstLane { get; private set; }
        public float Contact { get; private set; } = float.PositiveInfinity;
        public PassRush(Random rng, int protection, int rush)
        {
            for (int i=0; i<5; i++)
            {
                float block = protection + rng.Next(-14,15);
                float power = rush + rng.Next(-14,15);
                baseline[i] = Math.Max(1.35f,2.2f+(block-power)*.03f+2.9f*(float)rng.NextDouble());
                travel[i] = (Escape(i)-Target).Length()/(5+power*.017f);
            }
            Set(Protection.Balanced);
        }

        public void Set(Protection plan)
        {
            Contact=float.PositiveInfinity;
            for (int i=0;i<5;i++)
            {
                float shift=plan switch
                {
                    Protection.Left=>(2-i)*.38f,
                    Protection.Right=>(i-2)*.38f,
                    Protection.Edges=>Math.Abs(i-2)==2 ? .8f : -.5f,
                    Protection.Interior=>Math.Abs(i-2)==2 ? -.75f : .5f,
                    Protection.DoubleLeft=>i==0 ? 1.55f : i==1 ? -.9f : -.15f,
                    Protection.DoubleRight=>i==4 ? 1.55f : i==3 ? -.9f : -.15f,
                    _=>0
                };
                release[i]=Math.Max(1.05f,baseline[i]+shift);
                if (i==0 || release[i]>release[StrongestBlock]) StrongestBlock=i;
                float arrival=release[i]+travel[i];
                if (arrival<Contact)
                {
                    Contact=arrival;
                    FirstLane=i;
                }
            }
        }

        static readonly Vector2 Target = new Vector2(0,-5.2f);
        static float Side(int i) => i < 2 ? -1 : 1;
        static Vector2 Escape(int i) => new Vector2((i-2)*1.55f+Side(i)*.78f,-1.65f);
        public Vector2 At(int i, bool defense, float time)
        {
            float progress = Math.Min(1,time/release[i]);
            var blocker = new Vector2((i-2)*1.55f,-1.65f*progress);
            if (!defense) return blocker;
            var engaged = blocker+new Vector2(0,1.55f-.55f*Math.Min(1,time/.4f));
            if (progress < 1)
                return Vector2.Lerp(engaged,Escape(i),Math.Max(0,(progress-.78f)/.22f));
            return Vector2.Lerp(Escape(i),Target,Math.Clamp((time-release[i])/travel[i],0,1));
        }
    }

    public static class Pocket
    {
        static float Ease(float t)
        {
            t = Math.Clamp(t,0,1);
            return t*t*(3-2*t);
        }

        // Only the center and his opponent are simulated in seven-on-seven.
        public static Vector2 At(bool defense,float time)
        {
            float set = Ease(time/.54f);
            float phase = time*3.6f;
            float drive = set*(.5f+.5f*MathF.Sin(phase));
            float depth = set*.46f+drive*.38f+.84f*Ease((time-1.4f)/3.6f);
            Vector2 center = new Vector2(.14f*set*MathF.Sin(phase*.71f),6-depth);
            if (!defense) return center;

            float angle = .28f*set*MathF.Sin(phase+1);
            float gap = 1.64f-.52f*Ease(time/.37f)+.09f*set*MathF.Cos(phase);
            return center+new Vector2(MathF.Sin(angle),MathF.Cos(angle))*gap;
        }
    }
}
