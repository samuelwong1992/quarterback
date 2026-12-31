using System;

namespace Quarterback
{
    // Display order is independent of play IDs used by the seeded simulation.
    public static class PlayPicker
    {
        public const int Columns = 3;
        public const float Top = 82, RowHeight = 221, Height = 458;
        static readonly int[] order = {
            // Short, intermediate, deep primary reads
            10,  8,  1,    // All Hitch, Levels, Four Verticals
             0,  6, 24,    // Mesh, Curl–Flat, Post Wheel
             7, 13,  9,    // Stick, Middle Hi-Lo, Dagger
            11,  2, 25,    // Spacing, Flood Right, Scissors
             5,  4, 29,    // Slant–Flat, Smash, Mills
            18,  3, 21,    // Slot Quick, Flood Left, Sail
            16, 15, 28,    // Cross Under, Texas Angle, Corner Up
            19, 17, 23,    // Snag, Strong Curl, Stick Nod
            14, 22, 20,    // Y Shallow, Y Corner, Hoss
            12, 26, 27,    // Double Slant, Trail Shake, Levels Switch
            30, 31, 32,    33, 34, 35,    36, 37, 38,
            39, 40, 41,    42, 43, 44,    45, 46, 47,
            48, 49, 50
        };
        public static int Count => order.Length;
        public static int PlayAt(int slot) => order[slot];
        public static float MaxScroll => Count/Columns*RowHeight-Height;
        public const float ControlsHeight = 58;
        public static VerticalScroll CreateScroll(bool match = false)
        {
            float inset = match ? ControlsHeight : 0;
            return new VerticalScroll(Top+inset, Height-inset, MaxScroll+inset);
        }

        // Use the deepest designed cut or finish. Long straight runs continue past the arrow.
        public static float Depth(Route[] routes, float spot)
        {
            float depth = 8;
            foreach (var route in routes)
            {
                var points = route.Points;
                for (int j = 1; j < route.DiagramPointCount; j++)
                {
                    float yards = points[j].Y-spot;
                    bool continues = j == route.DiagramPointCount-1 && points[j].X == points[j-1].X &&
                        (route.End == Ending.Vertical || yards > 30);
                    if (!continues) depth = Math.Max(depth,yards);
                }
            }
            return Math.Min(108-spot,depth+1);
        }
    }

    // Drag and momentum state is independent for each scrollable view.
    public sealed class VerticalScroll
    {
        public readonly float Top, Height;
        public float MaxScroll { get; private set; }

        public VerticalScroll(float top, float height, float maxScroll = 0)
        {
            Top = top;
            Height = height;
            MaxScroll = Math.Max(0, maxScroll);
        }

        public void SetContentHeight(float height)
        {
            MaxScroll = Math.Max(0, height - Height);
            Scroll(0);
        }

        public float Offset { get; private set; }
        int? finger;
        float startX, startY, startOffset, speed;
        double lastTime;
        bool dragged;

        public void Cancel()
        {
            finger = null;
            speed = 0;
        }

        public void Scroll(float delta) => Offset = Math.Clamp(Offset+delta,0,MaxScroll);

        public void Tick(float dt)
        {
            if (finger.HasValue || speed == 0) return;
            float decay = MathF.Exp(-7*dt);
            Scroll(speed*(1-decay)/7);
            speed = Math.Abs(speed) < 4 || Offset == 0 || Offset == MaxScroll ? 0 : speed*decay;
        }

        // A swipe never selects the card under the release, even after reversing direction.
        public bool Pointer(int id, float x, float y, double time, bool down, bool up, bool canceled)
        {
            if (down && !finger.HasValue && y >= Top && y < Top+Height)
            {
                finger = id;
                startX = x;
                startY = y;
                startOffset = Offset;
                lastTime = time;
                dragged = Math.Abs(speed) > 80;
                speed = 0;
            }
            if (finger != id) return false;
            if (canceled) { Cancel(); return false; }
            dragged |= Math.Abs(x-startX) > 9 || Math.Abs(y-startY) > 9;
            if (dragged)
            {
                float previous = Offset;
                Offset = Math.Clamp(startOffset+startY-y,0,MaxScroll);
                if (previous != Offset && time > lastTime)
                {
                    speed = Math.Clamp((Offset-previous)/(float)(time-lastTime),-2000,2000);
                    lastTime = time;
                }
                else if (time-lastTime > .08) speed = 0;
            }
            if (!up) return false;
            finger = null;
            return !dragged && y >= Top && y < Top+Height;
        }
    }
}
