using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public static class Playbook
    {
        public static readonly string[] Names = { "Mesh", "Four Verticals", "Flood Right", "Flood Left",
            "Smash", "Slant–Flat", "Curl–Flat", "Stick", "Levels", "Dagger" };
        public static readonly float[] Starts = { -20, -10, 4, 11, 20 };

        public static Route[] Build(int play, float spot, Movement settings)
        {
            Route Straight(int i, float depth = 0) =>
                new Route(settings, depth == 0 ? Ending.Vertical : Ending.Hitch, spot, Starts[i],
                    new V(Starts[i], depth));
            Route Break(int i, float depth, float x, float end, Ending ending = Ending.Cross) =>
                new Route(settings, ending, spot, Starts[i], new V(Starts[i], depth), new V(x, end));
            Route Across(int i, float depth, float x) => Break(i, depth, x, depth);
            Route Flat(int i, int side) => new Route(settings, Ending.Flat, spot, Starts[i], new V(24 * side, -2));
            Route Curl(int i) => Break(i, 10, Starts[i] * .88f, 8, Ending.Curl);
            Route Left() => Straight(0);
            Route Right() => Straight(4);
            Route Outlet() => Flat(3,1);
            switch (play)
            {
                case 0: return new[] { Left(), Across(1,4,21), Across(2,5,-21), Break(3,10,24,26), Flat(4,1) };
                case 1: return new[] { Left(), Straight(1), Across(2,3,-23), Straight(3), Right() };
                case 2: return new[] { Left(), Across(1,12,18), Flat(2,1), Across(3,10,24), Right() };
                case 3: return new[] { Left(), Across(1,10,-24), Flat(2,-1), Across(3,12,-18), Right() };
                case 4: return new[] { Straight(0,5), Break(1,10,-24,26), Across(2,5,22), Straight(3), Right() };
                case 5: return new[] { Break(0,3,-3,19), Flat(1,-1), Straight(2,6), Break(3,3,-7,20), Flat(4,1) };
                case 6: return new[] { Curl(0), Flat(1,-1), Straight(2,6), Outlet(), Curl(4) };
                case 7: return new[] { Left(), Across(1,5,-24), Straight(2,6), Outlet(), Right() };
                case 8: return new[] { Left(), Across(1,4,21), Across(2,10,-22), Across(3,6,-18), Right() };
                case 9: return new[] { Left(), Straight(1), Across(2,12,-22), Outlet(), Right() };
                default: throw new ArgumentOutOfRangeException(nameof(play));
            }
        }
    }
}
