using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A piece of the event's map (_EOH_SYNC_OBJ): the lift of the boss room, or the walls that close it.
    /// </summary>
    public class StoryEventPiece : StoryEventObject
    {
        private readonly GridFloor Floor;
        private readonly GridRoomPiece RoomPiece;

        public StoryEventPiece(GridFloor Floor, GridRoomPiece RoomPiece)
        {
            this.Floor = Floor;
            this.RoomPiece = RoomPiece;
            IsShown = RoomPiece.IsShown;
        }

        public override Vector3 GetPosition()
        {
            return RoomPiece.Position;
        }

        public override void SetPosition(Vector3 NewPosition)
        {
            RoomPiece.Position = NewPosition;
        }

        public override Vector3 GetRotation()
        {
            return RoomPiece.Rotation;
        }

        public override void SetRotation(Vector3 NewRotation)
        {
            RoomPiece.Rotation = NewRotation;
        }

        public override Vector3 GetScale()
        {
            return RoomPiece.Scale;
        }

        public override void SetScale(Vector3 NewScale)
        {
            RoomPiece.Scale = NewScale;
        }

        public override void SetShown(bool IsNowShown)
        {
            IsShown = IsNowShown;
            RoomPiece.IsShown = IsNowShown;
        }

        /// <summary>
        /// Puts the map's piece where the event left it.
        /// </summary>
        public override void Place()
        {
            Floor.PlaceRoomPiece(RoomPiece);
        }

        public override void Step(ActionSounds Sounds)
        {
            Place();
        }
    }
}
