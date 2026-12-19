using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The entrance point of a lot carried along with the door frame it stands at, so moving or turning the doorway keeps the lot's
    // entrance, its "doors clear" brushes and the walk to the door at the new opening. Switch swaps the two points for undo and redo.
    sealed class LotEntranceFollow
    {
        // How far past the frame's half span the entrance may stand and still belong to it, in world units.
        public const float Reach = 2f * PracticeMath.UnitsPerMeter;

        readonly BuildingZone Lot;
        Vector3 OtherDoor;

        // Start and End are the frame's positions in its structure's frame, with its heading before and after.
        public LotEntranceFollow(BuildingZone Lot, Structure House, Vector3 Start, float StartAngle, Vector3 End, float EndAngle)
        {
            this.Lot = Lot;
            float LocalX = System.Convert.ToSingle(Lot.OriginX + Lot.Door.X - House.OriginX);
            float LocalY = System.Convert.ToSingle(Lot.OriginY + Lot.Door.Y - House.OriginY);
            Vector2 Arm = new Vector2(LocalX - Start.X, LocalY - Start.Y);
            Vector2 Turned = Vector2.Transform(Arm, Matrix.CreateRotationZ(EndAngle - StartAngle));
            double WorldX = House.OriginX + End.X + Turned.X;
            double WorldY = House.OriginY + End.Y + Turned.Y;
            OtherDoor = new Vector3(System.Convert.ToSingle(WorldX - Lot.OriginX), System.Convert.ToSingle(WorldY - Lot.OriginY), Lot.Door.Z + End.Z - Start.Z);
        }

        // Whether the lot's entrance stands at the frame, within its half span and the reach.
        public static bool StandsAt(BuildingZone Lot, Structure House, BuildingItem Frame, Vector3 Start)
        {
            float LocalX = System.Convert.ToSingle(Lot.OriginX + Lot.Door.X - House.OriginX);
            float LocalY = System.Convert.ToSingle(Lot.OriginY + Lot.Door.Y - House.OriginY);
            float Span = System.Math.Max(Frame.Width, Frame.Length) * .5f + Reach;
            return new Vector2(LocalX - Start.X, LocalY - Start.Y).LengthSquared() <= Span * Span;
        }

        public bool Switch()
        {
            if (WorldStream.Lots.Find(Lot.Id) != Lot)
            {
                return false;
            }
            Vector3 CurrentDoor = Lot.Door;
            Lot.Door = OtherDoor;
            OtherDoor = CurrentDoor;
            WorldStream.Lots.Refresh(Lot, WorldStream.ByCoord.Values);
            WorldStream.QueueLotsSave(WorldStream.Lots);
            return true;
        }
    }
}
