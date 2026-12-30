using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A walkable area closed by walls on one storey of a building. The ground around the building is one room marked Outside.
    public sealed class InteriorRoom
    {
        public enum Accesses { Reachable, Blocked, Disconnected }

        public readonly int Storey;
        public readonly bool Outside;
        // Cells of the survey grid, as indices into the storey's arrays.
        public readonly List<int> ListCells;
        public string Name;
        // The role pinned in the editor, or the one its furniture suggests when HasSetRole is false.
        public RoomRoleMark.Roles Role;
        public bool HasSetRole;
        // Structure-local X and Y, absolute height.
        public Vector3 Center;
        public Accesses Access;
        // The link the shortest way from the entrance arrives through, or -1 for the room the walk starts in.
        public int ArrivalLink;
        // The prop that stands in the way when Access is Blocked.
        public FurnitureItem Blocker;

        public InteriorRoom(int Storey, bool Outside)
        {
            this.Storey = Storey;
            this.Outside = Outside;
            ListCells = new List<int>();
            Name = string.Empty;
            Role = RoomRoleMark.Roles.Room;
            Access = Accesses.Disconnected;
            ArrivalLink = -1;
        }
    }
}
