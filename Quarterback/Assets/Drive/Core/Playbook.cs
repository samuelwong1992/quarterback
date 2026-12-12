using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public sealed class Route
    {
        public readonly V[] Points;
        public const float Speed = 7.6f;

        public Route(float spot, float start, params V[] offsets)
        {
            Points = new V[offsets.Length + 1];
            Points[0] = new V(start, spot);
            for (int i = 0; i < offsets.Length; i++)
                Points[i + 1] = new V(offsets[i].X, Math.Min(108, spot + offsets[i].Y));
        }

        public V At(float seconds)
        {
            float remaining = seconds * Speed;
            for (int i = 1; i < Points.Length; i++)
            {
                float length = V.Distance(Points[i - 1], Points[i]);
                if (remaining < length) return V.Lerp(Points[i - 1], Points[i], remaining / length);
                remaining -= length;
            }
            return Points[Points.Length - 1];
        }
    }

    public static class Playbook
    {
        public static readonly string[] Names = { "Mesh", "Four Verticals", "Flood Right", "Flood Left",
            "Smash", "Slant–Flat", "Curl–Flat", "Stick", "Levels", "Dagger" };
        public static readonly float[] Starts = { -20, -10, 4, 11, 20 };

        public static Route[] Build(int play, float spot)
        {
            Route Straight(int i, float depth = 42) => new Route(spot, Starts[i], new V(Starts[i], depth));
            Route Break(int i, float depth, float x, float end) =>
                new Route(spot, Starts[i], new V(Starts[i], depth), new V(x, end));
            Route Across(int i, float depth, float x) => Break(i, depth, x, depth);
            Route Flat(int i, int side) => new Route(spot, Starts[i], new V(24 * side, -2));
            Route Curl(int i) => Break(i, 10, Starts[i] * .88f, 8);
            Route left = Straight(0), right = Straight(4), outlet = Flat(3, 1);
            switch (play)
            {
                case 0: return new[] { left, Across(1,4,21), Across(2,5,-21), Break(3,10,24,26), Flat(4,1) };
                case 1: return new[] { left, Straight(1), Across(2,3,-23), Straight(3), right };
                case 2: return new[] { left, Across(1,12,18), Flat(2,1), Across(3,10,24), right };
                case 3: return new[] { left, Across(1,10,-24), Flat(2,-1), Across(3,12,-18), right };
                case 4: return new[] { Straight(0,5), Break(1,10,-24,26), Across(2,5,22), Straight(3), right };
                case 5: return new[] { Break(0,3,-3,19), Flat(1,-1), Straight(2,6), Break(3,3,-7,20), Flat(4,1) };
                case 6: return new[] { Curl(0), Flat(1,-1), Straight(2,6), outlet, Curl(4) };
                case 7: return new[] { left, Across(1,5,-24), Straight(2,6), outlet, right };
                case 8: return new[] { left, Across(1,4,21), Across(2,10,-22), Across(3,6,-18), right };
                case 9: return new[] { left, Straight(1), Across(2,12,-22), outlet, right };
                default: throw new ArgumentOutOfRangeException(nameof(play));
            }
        }
    }
}
