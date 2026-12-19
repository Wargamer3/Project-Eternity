using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A cfg's MAPJUMP after a town part (CommandMAPJUMP): the door of that link number on the part leads to the map it names, an interior
    /// such as Norune's i01h01, or "dungeon" for the way into the town's dungeon. An ENTRANCE line after it (CommandENTRANCE) places that door
    /// itself, in the part's own space, for a part whose scene.scn holds no door record of that link: its side ('r' 1, 'l' -1), place, turn
    /// (radians) and reach, as Norune's way into the Divine Beast Cave (910, -6.7, -498), turned 1.57, reached within 20.
    /// </summary>
    public class DungeonMapJump
    {
        /// <summary>
        /// EdLoop's door to "dungeon": standing at it runs program 130, no button needed.
        /// </summary>
        public const string DungeonName = "dungeon";

        public readonly int LinkNumber;
        public readonly string MapName;
        public bool HasEntrance;
        public int EntranceSide;
        public Vector3 EntrancePosition;
        public Vector3 EntranceRotation;
        public float EntranceRange;

        public DungeonMapJump(int LinkNumber, string MapName)
        {
            this.LinkNumber = LinkNumber;
            this.MapName = MapName;
            HasEntrance = false;
            EntranceSide = GeoramaDoor.NoSide;
            EntrancePosition = Vector3.Zero;
            EntranceRotation = Vector3.Zero;
            EntranceRange = GeoramaDoor.TriggerDistance;
        }

        /// <summary>
        /// CommandENTRANCE: the side letter, then nine numbers (place, turn, reach in X, Y and Z, the first of which EdGetEvent reads).
        /// </summary>
        public void SetEntrance(string SideLetter, Vector3 Position, Vector3 Rotation, float Range)
        {
            HasEntrance = true;
            EntranceSide = GeoramaDoor.NoSide;
            if (SideLetter == "r" || SideLetter == "R")
            {
                EntranceSide = GeoramaDoor.SideA;
            }
            else if (SideLetter == "l" || SideLetter == "L")
            {
                EntranceSide = GeoramaDoor.SideB;
            }

            EntrancePosition = Position;
            EntranceRotation = Rotation;
            EntranceRange = Range;
        }

        /// <summary>
        /// The MAPJUMP of a link in a part's list, or null.
        /// </summary>
        public static DungeonMapJump Find(List<DungeonMapJump> ListMapJump, int LinkNumber)
        {
            foreach (DungeonMapJump ActiveMapJump in ListMapJump)
            {
                if (ActiveMapJump.LinkNumber == LinkNumber)
                {
                    return ActiveMapJump;
                }
            }

            return null;
        }
    }
}
