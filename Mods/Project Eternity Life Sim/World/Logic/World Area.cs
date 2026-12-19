using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named piece of ground that logic events watch: a world-space rectangle or circle, like a weather zone, over a range of floors.
    public class WorldArea
    {
        // What an arena match does with the area: a team's base, where its fighters appear, or an outpost to take and hold.
        public enum Roles { None, Base, Outpost }

        public string Name;
        public ZoneShape Shape;
        public int LowestFloor;
        public int HighestFloor;
        public Roles Role;
        // The team whose base this is. Empty for other roles.
        public string Team;

        public WorldArea(string Name, ZoneShape Shape)
        {
            this.Name = Name;
            this.Shape = Shape;
            LowestFloor = 0;
            HighestFloor = 0;
            Role = Roles.None;
            Team = string.Empty;
        }

        public WorldArea(BinaryReader BR)
        {
            Name = BR.ReadString();
            Shape = new ZoneShape(BR);
            LowestFloor = BR.ReadInt32();
            HighestFloor = BR.ReadInt32();
            Role = (Roles)BR.ReadByte();
            Team = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            Shape.Save(BW);
            BW.Write(LowestFloor);
            BW.Write(HighestFloor);
            BW.Write((byte)Role);
            BW.Write(Team);
        }

        public WorldArea Copy()
        {
            WorldArea NewArea = new WorldArea(Name, new ZoneShape(Shape.ZoneShapeType, Shape.Position, Shape.Size, Shape.Radius));
            NewArea.LowestFloor = LowestFloor;
            NewArea.HighestFloor = HighestFloor;
            NewArea.Role = Role;
            NewArea.Team = Team;
            return NewArea;
        }

        public bool Contains(Vector2 WorldPoint, int Floor)
        {
            return Floor >= LowestFloor && Floor <= HighestFloor && Forecast.Contains(Shape, WorldPoint.X, WorldPoint.Y, 0f, 0f);
        }

        // The middle of the area on the ground, in world coordinates.
        public Vector2 GetCenter()
        {
            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Rectangle)
            {
                return Shape.Position + Shape.Size / 2f;
            }

            return Shape.Position;
        }
    }
}
