using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public static class Playbook
    {
        public static readonly string[] Names = { "Mesh", "Four Verticals", "Flood Right", "Flood Left",
            "Smash", "Slant–Flat", "Curl–Flat", "Stick", "Levels", "Dagger",
            "All Hitch", "Spacing", "Double Slant", "Middle Hi-Lo", "Y Shallow", "Texas Angle",
            "Cross Under", "Strong Curl", "Slot Quick", "Snag",
            "Hoss", "Sail", "Y Corner", "Stick Nod", "Post Wheel", "Scissors", "Trail Shake",
            "Levels Switch", "Corner Up", "Mills",
            "Speed Out", "Dig Return", "Double Post", "Quick Stick", "Twin Curls", "Slot Fade",
            "Drag Pair", "Bench", "Yankee", "Pivot", "Drive", "Wheel Right",
            "Arrow", "High Cross", "Post Corner", "Hank", "Duo Outs", "Sluggo",
            "Spot Left", "Option Dig", "Seam Split" };
        public static readonly float[] Starts = { -20, -10, 4, 11, 20 };

        public static Route[] Build(int play, float spot, Movement settings) =>
            Build(play, spot, i => settings);

        public static Route[] Build(int play, float spot, Func<int, Movement> settings)
        {
            Route Straight(int i, float depth = 0) =>
                new Route(settings(i), depth == 0 ? Ending.Vertical : Ending.Hitch, spot, Starts[i],
                    new V(Starts[i], depth));
            Route Break(int i, float depth, float x, float end, Ending ending = Ending.Cross) =>
                new Route(settings(i), ending, spot, Starts[i], new V(Starts[i], depth), new V(x, end));
            Route Across(int i, float depth, float x) => Break(i, depth, x, depth);
            Route Flat(int i, int side) => new Route(settings(i), Ending.Flat, spot, Starts[i], new V(24 * side, -2));
            Route Curl(int i) => Break(i, 10, Starts[i] * .88f, 8, Ending.Curl);
            Route Left() => Straight(0);
            Route Right() => Straight(4);
            Route Outlet() => Flat(3,1);
            Route Slant(int i, float x) => Break(i,3,x,16);
            Route Corner(int i, int side) => Break(i,8,24*side,23);
            Route Post(int i, float x) => Break(i,10,x,28);
            Route DoubleMove(int i, V first, V second, V finish) =>
                new Route(settings(i),Ending.Cross,spot,Starts[i],first,second,finish);
            Route Pivot(int i, int side) => DoubleMove(i,new V(Starts[i],3),
                new V(Starts[i]-4*side,5),new V(Starts[i]+6*side,5));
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
                // Quick game. Fixed breaks keep every read predictable for automatic lead.
                case 10: return new[] { Straight(0,5), Straight(1,6), Straight(2,5), Straight(3,6), Straight(4,5) };
                case 11: return new[] { Break(0,2,-14,5,Ending.Hitch), Flat(1,-1), Break(2,3,-2,6,Ending.Hitch), Straight(3,5), Right() };
                case 12: return new[] { Slant(0,-6), Slant(1,5), Straight(2,4), Across(3,6,24), Right() };
                case 13: return new[] { Left(), Across(1,11,16), Across(2,4,-19), Straight(3), Curl(4) };
                case 14: return new[] { Curl(0), Straight(1), Across(2,3,-24), Across(3,9,-16), Post(4,1) };
                case 15: return new[] { Left(), Across(1,7,-24), DoubleMove(2,new V(8,1),new V(9,3),new V(-5,12)),
                    Straight(3), Straight(4,6) };
                case 16: return new[] { Across(0,3,15), Corner(1,-1), Straight(2,6), Across(3,5,-17), Right() };
                case 17: return new[] { Slant(0,-4), Straight(1,5), Flat(2,1), Curl(3), Curl(4) };
                case 18: return new[] { Straight(0,7), Across(1,3,-23), Across(2,6,-9), Flat(3,1), Slant(4,6) };
                case 19: return new[] { Left(), Straight(1,6), Flat(2,1), Corner(3,1), Break(4,2,14,5,Ending.Hitch) };

                // Downfield combinations with a shorter outlet or underneath read.
                case 20: return new[] { Straight(0,6), Straight(1), Break(2,5,-2,7,Ending.Hitch), Straight(3), Straight(4,6) };
                case 21: return new[] { Post(0,0), Across(1,9,13), Flat(2,1), Break(3,10,25,16), Right() };
                case 22: return new[] { Left(), Across(1,6,-23), Corner(2,1), Outlet(), Straight(4,5) };
                case 23: return new[] { Left(), Across(1,5,-24), DoubleMove(2,new V(4,5),new V(7,5),new V(7,36)),
                    Outlet(), Right() };
                case 24: return new[] { Post(0,2), DoubleMove(1,new V(-17,2),new V(-23,5),new V(-23,38)),
                    Across(2,4,-12), Straight(3,7), Right() };
                case 25: return new[] { Straight(0,6), Across(1,5,-23), Straight(2,4), Corner(3,1), Post(4,-4) };
                case 26: return new[] { Left(), DoubleMove(1,new V(-10,6),new V(-6,9),new V(-23,22)),
                    Across(2,7,-18), Across(3,3,-21), Straight(4,6) };
                case 27: return new[] { Break(0,2,-8,26), Break(1,3,-24,20), Across(2,5,-17),
                    Across(3,11,-19), Straight(4,6) };
                case 28: return new[] { Left(), Straight(1,6), Across(2,4,-20),
                    DoubleMove(3,new V(11,7),new V(22,14),new V(22,36)), Slant(4,3) };
                case 29: return new[] { Post(0,1), Across(1,11,17), Across(2,3,-22), Straight(3), Curl(4) };
                case 30: return new[] { Across(0,4,-25), Straight(1,6), Across(2,3,-10), Straight(3), Across(4,4,25) };
                case 31: return new[] { Curl(0), Across(1,12,14), Pivot(2,1), Straight(3), Flat(4,1) };
                case 32: return new[] { Post(0,-5), Post(1,9), Across(2,5,-20), Outlet(), Curl(4) };
                case 33: return new[] { Slant(0,-7), Flat(1,-1), Straight(2,4), Straight(3,5), Slant(4,3) };
                case 34: return new[] { Left(), Curl(1), Flat(2,-1), Curl(3), Right() };
                case 35: return new[] { Straight(0,4), Break(1,4,-23,33), Across(2,8,-16), Straight(3), Curl(4) };
                case 36: return new[] { Across(0,3,10), Straight(1), Straight(2,6), Straight(3), Across(4,5,-15) };
                case 37: return new[] { Across(0,6,-25), Corner(1,-1), Straight(2,5), Corner(3,1), Across(4,6,25) };
                case 38: return new[] { Post(0,8), Flat(1,-1), Straight(2,6), Across(3,15,-21), Right() };
                case 39: return new[] { Left(), Pivot(1,-1), Straight(2,7), Pivot(3,1), Straight(4,5) };
                case 40: return new[] { Across(0,4,20), Across(1,11,19), Corner(2,-1), Outlet(), Right() };
                case 41: return new[] { Curl(0), Straight(1), Across(2,4,-18),
                    DoubleMove(3,new V(17,1),new V(24,5),new V(24,36)), Post(4,0) };
                case 42: return new[] { Flat(0,-1), Slant(1,4), Flat(2,1), Straight(3,6), Slant(4,8) };
                case 43: return new[] { Straight(0,6), Break(1,6,21,17), Across(2,4,-21), Curl(3), Right() };
                case 44: return new[] { DoubleMove(0,new V(-20,9),new V(-12,16),new V(-25,30)),
                    Flat(1,-1), Straight(2,7), Across(3,12,-12), Right() };
                case 45: return new[] { Straight(0,7), Flat(1,-1), Straight(2,5), Outlet(), Straight(4,7) };
                case 46: return new[] { Left(), Across(1,9,-24), Across(2,5,-14), Across(3,9,24), Right() };
                case 47: return new[] { Curl(0), Across(1,6,15), Flat(2,-1), Straight(3,5),
                    DoubleMove(4,new V(20,3),new V(15,8),new V(15,37)) };
                case 48: return new[] { Break(0,2,-14,5), Corner(1,-1), Flat(2,-1), Straight(3,6), Right() };
                case 49: return new[] { Left(), Pivot(1,-1), Across(2,10,22), Across(3,4,-12), Curl(4) };
                case 50: return new[] { Curl(0), Break(1,6,-4,34), Across(2,4,-15), Break(3,6,5,34), Flat(4,1) };
                default: throw new ArgumentOutOfRangeException(nameof(play));
            }
        }
    }
}
