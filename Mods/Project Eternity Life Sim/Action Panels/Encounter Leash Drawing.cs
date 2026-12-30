using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows on the ground what holds the creatures of a fight on a leash, each frame: a line from the creature to what it is tied to, and how far it can go from a place.
    public static class EncounterLeashDrawing
    {
        private const float LineUnits = 4f;
        private const float RingUnits = 2f;

        private static readonly Color LeashColor = new Color(230, 200, 120, 200);
        private static readonly Color ReachColor = new Color(230, 200, 120, 110);

        public static void Add(Skirmish Fight, NavMapGameManager MapManager)
        {
            foreach (CreatureLeash ActiveLeash in CreatureLeashes.GetLeashes(Fight))
            {
                MapInfo Frame = CombatFrame.FrameOf(ActiveLeash.Creature);
                Vector3 Shift = ChunkOrigin.Shift(Frame);
                Vector3 AnchorPlace = ChunkOrigin.ModelWorld(ActiveLeash.Anchor.GetPosition(Frame), Shift);
                List<Vector3> ListPoint = new List<Vector3>();
                ListPoint.Add(ChunkOrigin.ModelWorld(ActiveLeash.Creature.Position, Shift));
                ListPoint.Add(AnchorPlace);
                MapManager.AddGroundPath(ListPoint, LineUnits, LeashColor);
                if (ActiveLeash.Anchor.Creature == null)
                {
                    MapManager.AddGroundRing(AnchorPlace, ActiveLeash.LengthUnits, RingUnits, ReachColor);
                }
            }
        }
    }
}
