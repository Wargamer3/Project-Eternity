using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a room of a building is for, pinned to a point inside it. The room around the point takes the role, so it survives walls
    // moving as long as the point stays inside the same room.
    public sealed class RoomRoleMark
    {
        public enum Roles { Room, Bedroom, Bar, Kitchen, Washroom, DiningRoom, Study, Storage, Hall, Workshop, Shop }

        public static readonly List<Roles> ListRoleOrder;

        // Structure-local X and Y, absolute height.
        public readonly Vector3 Point;
        public readonly Roles Role;

        static RoomRoleMark()
        {
            ListRoleOrder = new List<Roles>();
            ListRoleOrder.Add(Roles.Room);
            ListRoleOrder.Add(Roles.Bedroom);
            ListRoleOrder.Add(Roles.Bar);
            ListRoleOrder.Add(Roles.Kitchen);
            ListRoleOrder.Add(Roles.Washroom);
            ListRoleOrder.Add(Roles.DiningRoom);
            ListRoleOrder.Add(Roles.Study);
            ListRoleOrder.Add(Roles.Storage);
            ListRoleOrder.Add(Roles.Hall);
            ListRoleOrder.Add(Roles.Workshop);
            ListRoleOrder.Add(Roles.Shop);
        }

        public RoomRoleMark(Vector3 Point, Roles Role)
        {
            this.Point = Point;
            this.Role = Role;
        }

        public static string GetRoleName(Roles Role)
        {
            switch (Role)
            {
                case Roles.Bedroom:
                    return "Bedroom";

                case Roles.Bar:
                    return "Bar";

                case Roles.Kitchen:
                    return "Kitchen";

                case Roles.Washroom:
                    return "Washroom";

                case Roles.DiningRoom:
                    return "Dining room";

                case Roles.Study:
                    return "Study";

                case Roles.Storage:
                    return "Storage";

                case Roles.Hall:
                    return "Hall";

                case Roles.Workshop:
                    return "Workshop";

                case Roles.Shop:
                    return "Shop";

                default:
                    return "Room";
            }
        }
    }
}
