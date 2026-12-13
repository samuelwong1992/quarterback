using System;
using System.Numerics;

namespace Quarterback
{
    // Presentation only. The sack clock and pass contests remain in Game.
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
