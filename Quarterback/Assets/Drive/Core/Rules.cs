using System;

namespace Quarterback
{
    public enum Phase { Menu, Playbook, Ready, Live, Flight, Run, Resolution, Result, LiveIt, Teams }
    public enum Outcome { Sack, Drop, Batted, Interception, Tackle, Sideline, Safety, Touchdown, OffTarget, Spike, Kneel }
    public enum Pass { Lob, Touch, Bullet }

    public sealed class Series
    {
        public Series(float start = 20)
        {
            Spot = start;
            Marker = Math.Min(100,start+10);
        }

        public int Down { get; private set; } = 1;
        public float Spot { get; private set; }
        public float Marker { get; private set; }
        public bool Over { get; private set; }
        public Outcome Last { get; private set; }
        public float Gain { get; private set; }

        public int Plays { get; private set; }
        public int Sacks { get; private set; }
        int kneels;
        public int Attempts => Plays - Sacks - kneels;
        public int Completions { get; private set; }
        public float TotalYards { get; private set; }
        public float AirYards { get; private set; }
        public float Yac => TotalYards - AirYards;
        public float YardsPerPlay => Plays == 0 ? 0 : TotalYards / Plays;
        public float AverageAir => Completions == 0 ? 0 : AirYards / Completions;
        public float AverageYac => Completions == 0 ? 0 : Yac / Completions;
        public float Longest { get; private set; }

        public void Resolve(Outcome result, float yard = 0, float? catchYard = null,bool losses=false)
        {
            if (Over) throw new InvalidOperationException();
            Plays++;
            if (result == Outcome.Sack) Sacks++;
            Gain = 0;
            if (result==Outcome.Kneel) kneels++;
            if (losses && (result==Outcome.Sack || result==Outcome.Kneel))
            {
                Gain=-Math.Min(Spot,result==Outcome.Sack ? 6 : 1);
                Spot+=Gain;
                if (Spot<=0) result=Outcome.Safety;
            }
            if (result == Outcome.Tackle || result == Outcome.Sideline)
            {
                float next = Math.Max(0, Math.Min(100, yard));
                Gain = next - Spot;
                // Measure downfield from scrimmage. End-zone catches stop at the goal line.
                Completions++;
                AirYards += Math.Clamp(catchYard ?? next, 0, 100) - Spot;
                TotalYards += Gain;
                if (Completions == 1 || Gain > Longest) Longest = Gain;
                Spot = next;
                if (Spot == 100) result = Outcome.Touchdown;
                if (Spot == 0) result = Outcome.Safety;
            }
            Last = result;
            Over = result == Outcome.Touchdown || result == Outcome.Safety || result == Outcome.Interception;
            if (Over) return;
            if (Spot >= Marker)
            {
                Down = 1;
                Marker = Math.Min(100, Spot + 10);
            }
            else if (Down == 4) Over = true;
            else Down++;
        }
    }

    // Time in seconds from snap. The caller advances the clock before processing new presses.
    public sealed class Gesture
    {
        public const double Clock = 5, Windup = .37;
        public int Target { get; private set; } = -1;
        public double Release { get; private set; } = double.PositiveInfinity;
        public double Limit { get; }
        public double BlockUntil;
        public double Delay { get; }
        public Gesture(double limit = Clock,double delay = Windup)
        {
            Limit=limit;
            Delay=delay;
        }
        public double Deadline => Math.Min(Limit, Release);
        public bool Sack => Release > Limit;
        public Pass Type => twice ? Pass.Touch : held ? Pass.Bullet : Pass.Lob;
        int finger;
        bool twice, held;

        public void Press(int receiver, int pointer, double time, bool visible)
        {
            if (time < BlockUntil || time >= Deadline || receiver < 0 || receiver >= 5) return;
            if (Target < 0 && visible)
            {
                Target = receiver;
                Release = time + Delay;
                // Subtracting absolute event timestamps can move a tie by a few nanoseconds.
                if (Math.Abs(Release - Limit) < 1e-8) Release = Limit;
                held = true;
                finger = pointer;
            }
            else if (Target == receiver && !held) twice = true;
        }

        public void CancelHold() => held = false;

        public void Lift(int pointer)
        {
            if (finger == pointer) held = false;
        }
    }
}
