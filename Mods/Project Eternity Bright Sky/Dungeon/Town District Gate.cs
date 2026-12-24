using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A line on the ground of Palm Brinks: the district beyond it comes in once the party walks there (EditLoop, LoadSubMap).
    /// </summary>
    public class TownDistrictGate
    {
        public readonly string DistrictName;
        private readonly Vector2 LineStart;
        private readonly Vector2 LineEnd;
        private readonly float Reach;

        public TownDistrictGate(string DistrictName, Vector2 LineStart, Vector2 LineEnd, float Reach)
        {
            this.DistrictName = DistrictName;
            this.LineStart = LineStart;
            this.LineEnd = LineEnd;
            this.Reach = Reach;
        }

        public bool IsReached(Vector3 Position)
        {
            Vector2 Place = new Vector2(Position.X, Position.Z);
            Vector2 Line = LineEnd - LineStart;
            float Along = 0f;
            if (Line != Vector2.Zero)
            {
                Along = MathHelper.Clamp(Vector2.Dot(Place - LineStart, Line) / Line.LengthSquared(), 0f, 1f);
            }

            return Vector2.Distance(Place, LineStart + Line * Along) < Reach;
        }
    }
}
