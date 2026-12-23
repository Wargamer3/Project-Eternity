using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A frame of a map piece's model (_EOH_SYNC_OBJ with a part, a piece and a frame), such as a half of the waterfall that opens.
    /// </summary>
    public class StoryEventPieceFrame : StoryEventObject
    {
        private readonly PlacedPartModel PieceModel;
        private readonly string FrameName;

        /// <summary>
        /// Where the frame stands in its parent before anything moves it.
        /// </summary>
        private readonly Vector3 OwnPosition;

        public StoryEventPieceFrame(PlacedPartModel PieceModel, string FrameName, Vector3 OwnPosition)
        {
            this.PieceModel = PieceModel;
            this.FrameName = FrameName;
            this.OwnPosition = OwnPosition;
        }

        public override void SetTranslation(Vector3 Translation)
        {
            PieceModel.SetObjectOffset(FrameName, Translation - OwnPosition);
        }

        public override void Place()
        {
            PieceModel.SetObjectScale(FrameName, Scale);
        }

        public override void Step(ActionSounds Sounds)
        {
            Place();
        }
    }
}
