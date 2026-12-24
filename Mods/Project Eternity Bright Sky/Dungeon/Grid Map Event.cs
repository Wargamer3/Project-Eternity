using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One event box of a PARTS template (a FUNC_DATA with a FUNC_EVENT_DATA, CFuncPoint): its event number (the script program it runs, such
    /// as 300 for a way on's gate) and its box, a sphere of radius 1 scaled, turned and moved by FUNC_POS as the pieces are.
    /// </summary>
    public class GridMapEvent
    {
        public int EventNumber;

        /// <summary>
        /// FUNC_NAME, by which a script shows or hides the box (_FUNC_POINT_SHOW).
        /// </summary>
        public string Name;

        /// <summary>
        /// Whether Confirm and Square start it (FUNC_EVENT_ACTION and FUNC_EVENT_ITEM); a box without either starts as soon as the player stands in it.
        /// </summary>
        public bool IsConfirmStarted;
        public bool IsItemStarted;

        /// <summary>
        /// event_no: the red mark shows over the character in the box.
        /// </summary>
        public bool IsMarked;

        /// <summary>
        /// The door of a house of the village (ed_door), the map the door leads to, and the sound it makes.
        /// </summary>
        public bool IsHouseDoor;
        public string Target;
        public int DoorSound;

        /// <summary>
        /// The program of the map's script a door runs before it opens (event_data.arg3), which can keep it shut; none at 0.
        /// </summary>
        public int DoorProgram;
        private const string ExitTarget = "exit";

        /// <summary>
        /// The box's own two numbers, for its program: for the train's doors, which door it is.
        /// </summary>
        public int FirstArgument;
        public int SecondArgument;

        /// <summary>
        /// A door of any kind, and the two ends of a ladder with its height.
        /// </summary>
        public bool IsDoor;
        public bool IsClosedDoor;
        public bool IsLadderBottom;
        public bool IsLadderTop;
        public float LadderHeight;

        /// <summary>
        /// A treasure box: what it holds, and FUNC_FLAG, the flag of the map that keeps it opened.
        /// </summary>
        public bool IsTreasureBox;

        /// <summary>
        /// A book or a screen that gives the ideas of the invention of ItemNumber, 0 for none, in the text of that number.
        /// </summary>
        public bool IsBook;
        public int BookText;

        public int ItemNumber;
        public int ItemCount;
        public int Flag;

        /// <summary>
        /// mapFUNC_POS: the sizes of the boxes that have none, and how far a door's box stands from the door.
        /// </summary>
        private const float DefaultSize = 15f;
        private const float LadderSize = 25f;
        private const float TreasureSize = 20f;
        private const float LargestLadderScale = 1.1f;
        private const float ScaleRounding = 0.1f;
        private static readonly Vector3 DoorOffset = new Vector3(-2f, 0f, -12f);

        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;

        public Matrix Local
        {
            get
            {
                return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                    * Matrix.CreateTranslation(Position);
            }
        }

        /// <summary>
        /// The door leads out of the house.
        /// </summary>
        public bool IsExit
        {
            get
            {
                return Target == ExitTarget;
            }
        }

        public GridMapEvent(int EventNumber)
        {
            this.EventNumber = EventNumber;
            Name = string.Empty;
            IsConfirmStarted = false;
            IsItemStarted = false;
            IsMarked = false;
            IsHouseDoor = false;
            Target = string.Empty;
            FirstArgument = 0;
            SecondArgument = 0;
            DoorSound = 0;
            DoorProgram = 0;
            IsDoor = false;
            IsClosedDoor = false;
            IsLadderBottom = false;
            IsLadderTop = false;
            LadderHeight = 0f;
            IsTreasureBox = false;
            ItemNumber = 0;
            ItemCount = 0;
            Flag = 0;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
        }

        /// <summary>
        /// mapFUNC_POS: the box of a map file once its place is read.
        /// </summary>
        public void Fit()
        {
            if (IsLadderBottom || IsLadderTop)
            {
                if (Scale.X <= LargestLadderScale && Scale.Y <= LargestLadderScale && Scale.Z <= LargestLadderScale)
                {
                    Scale = new Vector3(LadderSize);
                }
            }
            else if (IsTreasureBox)
            {
                Scale = new Vector3(TreasureSize);
            }
            else if ((int)(Scale.X + ScaleRounding) == 1 && (int)(Scale.Y + ScaleRounding) == 1 && (int)(Scale.Z + ScaleRounding) == 1)
            {
                Scale = new Vector3(DefaultSize);
            }

            if (IsDoor)
            {
                Position += Vector3.Transform(DoorOffset, Matrix.CreateRotationY(MathHelper.WrapAngle(Rotation.Y)));
            }
        }
    }
}
