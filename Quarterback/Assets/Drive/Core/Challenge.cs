using System;
using V=System.Numerics.Vector2;

namespace Quarterback
{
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
