using System;

namespace Quarterback
{
    public enum Phase { Menu, Playbook, Ready, Live, Flight, Run, Resolution, Result, LiveIt }
    public enum Outcome { Sack, Drop, Batted, Interception, Tackle, Sideline, Safety, Touchdown }
    public enum Pass { Lob, Touch, Bullet }

    public sealed class Series
    {
        public int Down { get; private set; } = 1;
        public float Spot { get; private set; } = 20;
        public float Marker { get; private set; } = 30;
        public bool Over { get; private set; }
        public Outcome Last { get; private set; }
        public float Gain { get; private set; }

        public void Resolve(Outcome result, float yard = 0)
        {
            if (Over) throw new InvalidOperationException();
            Gain = 0;
            if (result == Outcome.Tackle || result == Outcome.Sideline)
            {
                float next = Math.Max(0, Math.Min(100, yard));
                Gain = next - Spot;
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
        public double Deadline => Math.Min(Clock, Release);
        public bool Sack => Release > Clock;
        public Pass Type => twice ? Pass.Touch : held ? Pass.Bullet : Pass.Lob;
        int finger;
        bool twice, held;

        public void Press(int receiver, int pointer, double time, bool visible)
        {
            if (time >= Deadline || receiver < 0 || receiver >= 5) return;
            if (Target < 0 && visible)
            {
                Target = receiver;
                Release = time + Windup;
                // Subtracting absolute event timestamps can move a tie by a few nanoseconds.
                if (Math.Abs(Release - Clock) < 1e-8) Release = Clock;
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
