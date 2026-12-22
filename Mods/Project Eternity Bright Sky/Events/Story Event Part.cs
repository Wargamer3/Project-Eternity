using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A whole part of the event's map (_EOH_SYNC_OBJ without a piece), such as the train and all its cars.
    /// </summary>
    public class StoryEventPart : StoryEventObject
    {
        private readonly GridFloor Floor;
        private readonly GridRoomPart RoomPart;

        public StoryEventPart(GridFloor Floor, GridRoomPart RoomPart)
        {
            this.Floor = Floor;
            this.RoomPart = RoomPart;
            Scale = RoomPart.Scale;
            IsShown = RoomPart.IsShown;
        }

        public override Vector3 GetPosition()
        {
            return RoomPart.Position;
        }

        public override void SetPosition(Vector3 NewPosition)
        {
            RoomPart.Position = NewPosition;
        }

        public override Vector3 GetRotation()
        {
            return RoomPart.Rotation;
        }

        public override void SetRotation(Vector3 NewRotation)
        {
            RoomPart.Rotation = NewRotation;
        }

        /// <summary>
        /// Puts the part's pieces where the event left them.
        /// </summary>
        public override void Step(ActionSounds Sounds)
        {
            RoomPart.Scale = Scale;
            RoomPart.IsShown = IsShown;
            Floor.PlaceRoomPart(RoomPart);
        }
    }
}
