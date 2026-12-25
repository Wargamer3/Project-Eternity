using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of a map of Dark Cloud 2 lent to a scene of the scene editor, which moves, turns, scales, hides or shows it, as the scripts do (_EOH_SYNC_OBJ). Its
    /// World Name is "Map " and the part's name, then for one of its pieces a "|" and the piece's name: "Map p01_g02-0|door1".
    /// "Lamp e700_light" is one of the map's own lamps, which only moves, lights and goes out. A part the scene gives no key
    /// stays where the game has it, and what the scene leaves stays there, as with the scripts.
    /// </summary>
    public class StoryScenePart
    {
        public const string NameStart = "Map ";
        public const string LampNameStart = "Lamp ";
        public const char PieceSeparator = '|';

        public readonly StoryEventObject MovedObject;

        /// <summary>
        /// What a piece hangs from, null for a whole part.
        /// </summary>
        private readonly GridRoomPart Holder;
        public readonly EditedSceneStillModel Model;

        private readonly Vector3 OwnPosition;
        private readonly Vector3 OwnRotation;
        private readonly Vector3 OwnScale;

        /// <summary>
        /// What the scene last asked for: the floor's collision is only built again when it changes.
        /// </summary>
        private bool IsPlaced;
        private Matrix LastPlace;
        private Vector3 LastScale;
        private bool WasShown;

        public StoryScenePart(StoryEventObject MovedObject, GridRoomPart Holder)
        {
            this.MovedObject = MovedObject;
            this.Holder = Holder;
            Model = new EditedSceneStillModel();
            OwnPosition = MovedObject.GetPosition();
            OwnRotation = MovedObject.GetRotation();
            OwnScale = MovedObject.GetScale();
            IsPlaced = false;
            LastPlace = Matrix.Identity;
            LastScale = Vector3.One;
            WasShown = MovedObject.IsShown;
        }

        public bool IsPiece
        {
            get
            {
                return Holder != null;
            }
        }

        private Matrix GetHolderWorld()
        {
            if (Holder == null)
            {
                return Matrix.Identity;
            }

            return Holder.GetWorld();
        }

        /// <summary>
        /// Where the part stands in the world before the scene moves it, without its scale.
        /// </summary>
        public Matrix GetStartPlace()
        {
            return Matrix.CreateRotationX(OwnRotation.X) * Matrix.CreateRotationY(OwnRotation.Y) * Matrix.CreateRotationZ(OwnRotation.Z)
                * Matrix.CreateTranslation(OwnPosition) * GetHolderWorld();
        }

        public Vector3 GetStartScale()
        {
            return OwnScale;
        }

        /// <summary>
        /// Takes the place the scene gives the part on the frame drawn. No size, or no opacity, hides it.
        /// </summary>
        public void Place(Vector3 Position, Quaternion Rotation, Vector3 Scale, float Opacity)
        {
            bool IsShown = Opacity > 0f && Scale != Vector3.Zero;
            Matrix Place = Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position);
            if (IsPlaced && IsShown == WasShown && Place == LastPlace && Scale == LastScale && Holder == null)
            {
                return;
            }

            IsPlaced = true;
            LastPlace = Place;
            LastScale = Scale;
            WasShown = IsShown;
            Matrix Local = Place * Matrix.Invert(GetHolderWorld());
            MovedObject.SetPosition(Local.Translation);
            MovedObject.SetRotation(EditedSceneCharacter.GetTurns(Local));
            MovedObject.SetScale(Scale);
            MovedObject.SetShown(IsShown);
            MovedObject.Place();
        }
    }
}
