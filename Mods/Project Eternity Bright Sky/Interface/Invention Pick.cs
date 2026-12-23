using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An idea in the thought balloon: a photo of the board, or an idea of the book (Photo null).
    /// </summary>
    public class InventionPick
    {
        public readonly Photo PickedPhoto;
        public readonly int IdeaNumber;
        public readonly string Name;

        /// <summary>
        /// Where it goes back to when it leaves the balloon.
        /// </summary>
        public Vector2 Home;
        public Vector2 Position;

        public InventionPick(Photo PickedPhoto, int IdeaNumber, string Name, Vector2 Home)
        {
            this.PickedPhoto = PickedPhoto;
            this.IdeaNumber = IdeaNumber;
            this.Name = Name;
            this.Home = Home;
            Position = Home;
        }
    }
}
