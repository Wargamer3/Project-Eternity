using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell user aims its spell at instead of a creature: points of the ground, one for each area the cast places, as the middle of a burst or where a cone
    // points, or the lines the spell draws from creature to creature.
    public sealed class SpellAim
    {
        // The chunk whose frame the points are in.
        private readonly MapInfo Frame;
        private readonly List<Vector3> ListPoint;
        // Null for a spell aimed at points.
        public readonly SpellAnchorLines Lines;

        public SpellAim(MapInfo Frame, List<Vector3> ListPoint)
        {
            this.Frame = Frame;
            this.ListPoint = new List<Vector3>(ListPoint);
        }

        public SpellAim(SpellAnchorLines Lines)
        {
            this.Lines = Lines;
            ListPoint = new List<Vector3>();
        }

        // The points in the frame of the spell user's chunk.
        public List<Vector3> GetPoints(PlayerCharacter SpellUser)
        {
            List<Vector3> ListAimedPoint = new List<Vector3>();
            foreach (Vector3 AimedPoint in ListPoint)
            {
                ListAimedPoint.Add(CombatFrame.PointForCreature(SpellUser, AimedPoint, Frame));
            }

            return ListAimedPoint;
        }
    }
}
