using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The round of a small group of creatures on an open floor: the stops it walks to one after the other, and back.
    public sealed class PatrolRoute
    {
        public enum Kinds { Trail, Wilds }

        // How far from its first stop those who walk it wait to start, in cells.
        public const int GatheringCells = 4;

        public readonly Kinds Kind;
        // The cells from each stop to the next one, both included.
        public readonly List<List<Point>> ListStretch;

        public PatrolRoute(Kinds Kind, List<List<Point>> ListStretch)
        {
            this.Kind = Kind;
            this.ListStretch = ListStretch;
        }

        public Point GetFirstStop()
        {
            return ListStretch[0][0];
        }

        // Whether someone who waits on the cell walks this route.
        public bool StartsAt(DungeonCell WaitingCell)
        {
            Point FirstStop = GetFirstStop();
            return WaitingCell.RoomId < 0 && DungeonGenerator.GetWalkLength(new Point(WaitingCell.X, WaitingCell.Y), FirstStop) <= GatheringCells * 2;
        }
    }
}
