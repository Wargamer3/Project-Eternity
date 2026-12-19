using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps a building's room role marks between two sets. The structure index saves them with the next world save.
    sealed class RoomRoleEdit : WorldEdit
    {
        readonly StructureWorld World;
        readonly int Id;
        readonly List<RoomRoleMark> ListOtherMarks;

        public RoomRoleEdit(Structure House, List<RoomRoleMark> ListOtherMarks)
            : base("room role")
        {
            World = House.World;
            Id = House.Id;
            this.ListOtherMarks = ListOtherMarks;
        }

        internal override bool Switch()
        {
            if (World != WorldStream.Structures)
            {
                return false;
            }
            Structure House = World.Find(Id);
            if (House == null || !House.Alive)
            {
                return false;
            }
            List<RoomRoleMark> ListCurrent = new List<RoomRoleMark>(House.ListRoomRoles);
            House.ListRoomRoles.Clear();
            House.ListRoomRoles.AddRange(ListOtherMarks);
            ListOtherMarks.Clear();
            ListOtherMarks.AddRange(ListCurrent);
            return true;
        }
    }
}
