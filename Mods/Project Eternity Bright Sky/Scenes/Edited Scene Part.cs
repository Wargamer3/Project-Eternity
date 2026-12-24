using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of the map lent to a scene of the scene editor, which moves, turns, scales, hides or shows it, as the scripts do (_SET_OBJHDL_POS,
    /// _OBJ_DRAW). Its World Name is "Map" and the part's number in the map, then the name of one of its objects: "Map 3|door1" is a door
    /// of part 3, "Map 1" the whole part. Several objects one after the other, "Map 2|sphere28|sphere37", are only hidden or shown, together. A
    /// part the scene gives no key stays where the game has it, and all of them go back there once the scene is over.
    /// </summary>
    public class EditedScenePart
    {
        public const string NameStart = "Map ";
        public const char ObjectSeparator = '|';

        private readonly DungeonMapPart Part;
        private readonly DungeonFloor Floor;
        private readonly List<string> ListObjectName;
        public readonly EditedSceneStillModel Model;

        /// <summary>
        /// How each object stood before the scene, in the order of their names.
        /// </summary>
        private readonly List<DungeonMapPartFrame> ListOwnState;

        /// <summary>
        /// What the object hangs from in the world, and its own place there.
        /// </summary>
        private readonly Matrix HolderWorld;
        private readonly Vector3 OwnPlace;

        /// <summary>
        /// What the scene last asked for: the floor's collision is only built again when it changes.
        /// </summary>
        private bool IsPlaced;
        private Vector3 LastPosition;
        private Quaternion LastRotation;
        private Vector3 LastScale;
        private bool WasShown;

        public EditedScenePart(DungeonFloor Floor, DungeonMapPart Part, List<string> ListObjectName)
        {
            this.Floor = Floor;
            this.Part = Part;
            this.ListObjectName = ListObjectName;
            Model = new EditedSceneStillModel();
            ListOwnState = new List<DungeonMapPartFrame>();
            HolderWorld = Matrix.Identity;
            OwnPlace = Vector3.Zero;
            IsPlaced = false;
            LastPosition = Vector3.Zero;
            LastRotation = Quaternion.Identity;
            LastScale = Vector3.One;
            WasShown = true;
            foreach (string ObjectName in ListObjectName)
            {
                ListOwnState.Add(Part.GetState(ObjectName));
            }

            if (ListObjectName[0].Length > 0)
            {
                Part.GetHolder(ListObjectName[0], out HolderWorld, out OwnPlace);
            }
        }

        /// <summary>
        /// Reads a World Name: the part's number, and its objects' names, a single empty one for the whole part. False for any other name.
        /// </summary>
        public static bool ReadName(string WorldName, out int PartIndex, List<string> ListObjectName)
        {
            PartIndex = 0;
            if (!WorldName.StartsWith(NameStart))
            {
                return false;
            }

            string[] ArrayName = WorldName.Substring(NameStart.Length).Split(ObjectSeparator);
            if (!int.TryParse(ArrayName[0], NumberStyles.None, CultureInfo.InvariantCulture, out PartIndex))
            {
                return false;
            }

            for (int N = 1; N < ArrayName.Length; ++N)
            {
                ListObjectName.Add(ArrayName[N]);
            }

            if (ListObjectName.Count == 0)
            {
                ListObjectName.Add(string.Empty);
            }

            return true;
        }

        /// <summary>
        /// Where the part stands in the world before the scene moves it. Several objects have no place of their own.
        /// </summary>
        public Matrix GetStartPlace()
        {
            if (ListObjectName.Count > 1)
            {
                return Matrix.Identity;
            }

            return GetPlace(ListOwnState[0], HolderWorld, OwnPlace);
        }

        public Vector3 GetStartScale()
        {
            if (ListObjectName.Count > 1)
            {
                return Vector3.One;
            }

            return ListOwnState[0].Scale;
        }

        /// <summary>
        /// The place in the world, without its scale, of an object that stands so in its holder.
        /// </summary>
        public static Matrix GetPlace(DungeonMapPartFrame State, Matrix HolderWorld, Vector3 OwnPlace)
        {
            return Matrix.CreateRotationX(State.Rotation.X) * Matrix.CreateRotationY(State.Rotation.Y) * Matrix.CreateRotationZ(State.Rotation.Z)
                * Matrix.CreateTranslation(OwnPlace + State.Offset) * HolderWorld;
        }

        /// <summary>
        /// How an object stands in its holder to be at that place in the world: what the scripts set (GetPlace the other way).
        /// </summary>
        public static DungeonMapPartFrame GetStateAt(Matrix Place, Matrix HolderWorld, Vector3 OwnPlace)
        {
            Matrix Local = Place * Matrix.Invert(HolderWorld);
            DungeonMapPartFrame NewState = new DungeonMapPartFrame();
            NewState.Rotation = EditedSceneCharacter.GetTurns(Local);
            NewState.Offset = Local.Translation - OwnPlace;
            return NewState;
        }

        /// <summary>
        /// Takes the place the scene gives the part on the frame drawn. No size, or no opacity, hides it.
        /// </summary>
        public void Place(Vector3 Position, Quaternion Rotation, Vector3 Scale, float Opacity)
        {
            bool IsShown = Opacity > 0f && Scale != Vector3.Zero;
            if (IsPlaced && IsShown == WasShown && Position == LastPosition && Rotation == LastRotation && Scale == LastScale)
            {
                return;
            }

            IsPlaced = true;
            LastPosition = Position;
            LastRotation = Rotation;
            LastScale = Scale;
            WasShown = IsShown;
            if (ListObjectName.Count > 1)
            {
                for (int N = 0; N < ListObjectName.Count; ++N)
                {
                    DungeonMapPartFrame ShownState = new DungeonMapPartFrame();
                    ShownState.Offset = ListOwnState[N].Offset;
                    ShownState.Rotation = ListOwnState[N].Rotation;
                    ShownState.Scale = ListOwnState[N].Scale;
                    ShownState.IsShown = IsShown;
                    Part.SetState(ListObjectName[N], ShownState, Floor.Collision, Floor.CameraCollision);
                }

                return;
            }

            DungeonMapPartFrame NewState = GetStateAt(Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position), HolderWorld, OwnPlace);
            NewState.Scale = Scale;
            NewState.IsShown = IsShown;
            if (!IsShown)
            {
                NewState.Scale = ListOwnState[0].Scale;
            }

            Part.SetState(ListObjectName[0], NewState, Floor.Collision, Floor.CameraCollision);
        }

        /// <summary>
        /// The scene is over: the program that goes on finds the part as it was.
        /// </summary>
        public void Restore()
        {
            for (int N = 0; N < ListObjectName.Count; ++N)
            {
                Part.SetState(ListObjectName[N], ListOwnState[N], Floor.Collision, Floor.CameraCollision);
            }
        }
    }
}
