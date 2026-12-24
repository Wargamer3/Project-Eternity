using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The line a creature that leaves a trail walked without stopping, in the frame of the chunk it started it in, and the rounds the spell had left then.
    public sealed class SpellTrailStretch
    {
        public readonly MapInfo Frame;
        public readonly int SpellRoundsLeft;
        public readonly List<Vector3> ListPoint;

        public SpellTrailStretch(MapInfo Frame, Vector3 Start, int SpellRoundsLeft)
        {
            this.Frame = Frame;
            this.SpellRoundsLeft = SpellRoundsLeft;
            ListPoint = new List<Vector3>();
            ListPoint.Add(Start);
        }
    }
}
