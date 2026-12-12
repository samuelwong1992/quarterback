using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public enum Coverage { Zero, One, Two, Tampa, Three, Four }

    public sealed class Defense
    {
        public readonly V[] Players = new V[6];
        readonly V[] zones = new V[6];
        readonly float[] widths = new float[6];
        readonly bool man;
        readonly float line;
        readonly bool[] deepZone = new bool[6];

        public Defense(Coverage shell, float spot)
        {
            line = spot;
            man = shell == Coverage.Zero || shell == Coverage.One;
            V Point(float x, float depth) => new V(x, Math.Min(107, spot + depth));
            void Row(int first, int count, float alignment, float depth)
            {
                float width = Game.Side / count;
                for (int j = 0; j < count; j++)
                {
                    int i = first + j;
                    float x = (2 * j + 1 - count) * width;
                    Players[i] = Point(x, alignment);
                    zones[i] = Point(x, depth);
                    widths[i] = width;
                    deepZone[i] = depth > 9;
                }
            }

            if (man)
            {
                for (int i = 0; i < 5; i++) Players[i] = Point(Playbook.Starts[i], 3);
                Row(5, 1, shell == Coverage.Zero ? 6 : 14, shell == Coverage.Zero ? 6 : 19);
            }
            else if (shell == Coverage.Three)
            {
                Row(0,3,5,6);
                Row(3,3,8,19);
                Players[4] = Point(0,15);
            }
            else if (shell == Coverage.Four)
            {
                Row(0,2,4,6);
                Row(2,4,13,18);
            }
            else
            {
                Row(0,4,4,6);
                Row(4,2,14,20);
                if (shell == Coverage.Tampa)
                {
                    var initial = (V[])Players.Clone();
                    Row(0,3,4,6);
                    Row(3,1,4,14);
                    widths[3] = 9;
                    // Inside backer drops, outside backer keeps the right flat.
                    initial.CopyTo(Players, 0);
                    (Players[2], Players[3]) = (Players[3], Players[2]);
                }
            }
        }

        V ReadZone(int i, V[] targets)
        {
            V home = zones[i], aim = home;
            bool deep = deepZone[i];
            float best = float.PositiveInfinity;
            foreach (V target in targets)
            {
                if (Math.Abs(target.X - home.X) > widths[i] + 2) continue;
                if (deep ? target.Y < Math.Max(line + 4, home.Y - 9) : Math.Abs(target.Y - home.Y) > 7) continue;
                float score = V.DistanceSquared(home, target);
                if (score >= best) continue;
                best = score;
                aim = target + new V(0, deep ? 1.5f : -.7f);
            }
            return aim;
        }

        public void Step(float dt, V[] receivers, Phase phase, V ball, int target)
        {
            for (int i = 0; i < Players.Length; i++)
            {
                V here = Players[i];
                bool match = man && i < 5;
                V aim = match ? receivers[i] : ReadZone(i, receivers);
                float speed = match ? 6.85f : 6.3f;
                if (phase == Phase.Run)
                {
                    aim = receivers[target] + new V(0, Math.Min(5, V.Distance(here, ball) * .52f));
                    speed = 8.5f;
                }
                else if (phase == Phase.Flight && V.Distance(here, ball) < 7)
                {
                    aim = ball;
                    speed = 7;
                }
                aim.Y = Math.Min(108, aim.Y);
                float distance = V.Distance(here, aim);
                if (distance > 0) Players[i] = V.Lerp(here, aim, Math.Min(1, speed * dt / distance));
            }
        }
    }
}
