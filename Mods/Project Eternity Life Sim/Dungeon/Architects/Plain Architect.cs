using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One wide stretch of open ground with a winding edge, some outcrops of rock in it, and places people come there for, in the open or within the walls of a ruin.
    public sealed class PlainArchitect : OpenArchitect
    {
        const int SmallestSite = 7;
        const int LargestSite = 12;
        const int SiteGap = 9;
        const int CellsPerSite = 1400;
        const int FewestSites = 4;
        const int MostSites = 14;
        // How many places are looked for before there are enough. Those that reach into the edge don't count.
        const int SiteAttempts = 120;
        const int CellsPerOutcrop = 330;
        const float SmallestOutcrop = 2.7f;
        const float LargestOutcrop = 6.5f;
        static readonly DungeonPurpose[] ArrayRuinPurpose = new DungeonPurpose[] { DungeonPurpose.Treasure, DungeonPurpose.Rescue, DungeonPurpose.Shrine, DungeonPurpose.Guard };

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            Point Drift = GetDrift(Dice);
            if (Link.X >= 0)
            {
                ClearSite(Floor, GetArrivalPlace(Floor, Link, SmallestSite + 1), Dice);
            }

            int SiteCount = Math.Clamp(Floor.Width * Floor.Height / CellsPerSite, FewestSites, MostSites);
            for (int S = 0; S < SiteAttempts && Floor.Rooms.Count < SiteCount; S++)
            {
                Rectangle Place = FindRoomPlace(Floor, Dice.Next(SmallestSite, LargestSite + 1), Dice.Next(SmallestSite, LargestSite + 1), SiteGap, Dice);
                if (!Place.IsEmpty && IsWithinEdge(Floor, Place, Drift))
                {
                    ClearSite(Floor, Place, Dice);
                }
            }

            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                if (OpenCell.RoomId < 0 && IsWithinEdge(Floor, OpenCell.X, OpenCell.Y, Drift))
                {
                    OpenCell.Role = DungeonRole.Floor;
                }
            }

            RemoveThinRock(Floor);
            RaiseRuins(Floor, ArrayRuinPurpose, Dice);
            LeaveOutcrops(Floor, CellsPerOutcrop, SmallestOutcrop, LargestOutcrop, Dice);
        }
    }
}
