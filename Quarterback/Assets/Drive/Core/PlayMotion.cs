using System;
using V=System.Numerics.Vector2;

namespace Quarterback
{
    // Presentation cues are read-only observations of the fixed-step simulation.
    public enum CatchMove { Normal, Shoulder, Dive, Toes, Turn, Duel }

    public sealed partial class Game
    {
        public CatchMove Reception { get; private set; }
        public int Challenger { get; private set; } = -1;
        public bool Converted { get; private set; }
        public bool StoppedOnDowns { get; private set; }
        public bool TryForTwo { get; private set; }
        public readonly double[] MissedPick = new double[6];
        public readonly double[] MissedTackle = new double[6];
        readonly float[] pursuitGap = new float[6];

        void ResetMotion()
        {
            Challenger=-1;
            Reception=CatchMove.Normal;
            Converted=StoppedOnDowns=false;
            TryForTwo=Match?.Conversion==true;
            for(int i=0;i<6;i++)
            {
                MissedPick[i]=MissedTackle[i]=double.NegativeInfinity;
                pursuitGap[i]=float.PositiveInfinity;
            }
        }

        public static CatchMove CatchFor(V point,V offset,V speed,float depth,Pass kind,bool covered)
        {
            if (Math.Abs(point.X)>Side-1.4f) return CatchMove.Toes;
            if (covered && kind!=Pass.Bullet) return CatchMove.Duel;
            if (speed.LengthSquared()>9 && V.Dot(offset,speed)<-1.5f) return CatchMove.Turn;
            if (offset.LengthSquared()>.48f || (kind==Pass.Bullet && Math.Abs(speed.X)>6 && depth>7))
                return CatchMove.Dive;
            if (depth>12 && speed.Y>4) return CatchMove.Shoulder;
            if (depth>9 && speed.Y<-.5f) return CatchMove.Turn;
            return CatchMove.Normal;
        }

        void ReadArrival()
        {
            if (arrival-simulated>.32 || Challenger>=0 || WidePass) return;
            float best=1.65f;
            for(int i=0;i<6;i++)
            {
                float gap=V.Distance(landing,Defense.Players[i]+Defense.Backs[i].Velocity*(float)(arrival-simulated));
                if (gap>=best) continue;
                best=gap;
                Challenger=i;
            }
            if (Challenger>=0)
            {
                V intended=Routes[Throw.Target].Sample((float)arrival,out V speed);
                Reception=CatchFor(landing,landing-intended,speed,landing.Y-Line,Kind,true);
            }
        }
    }
}
