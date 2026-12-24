using System;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What makes a condition of a village true (WANTED of geo1.cfg): a kind of rule and the numbers it takes.
    /// </summary>
    public class VillageRule
    {
        public enum Kinds
        {
            /// <summary>
            /// The village has at least that many culture points.
            /// </summary>
            CulturePoints,

            /// <summary>
            /// The story set that flag.
            /// </summary>
            StoryFlag,

            /// <summary>
            /// What up to four requests of the village bring back is there, -1 for none.
            /// </summary>
            Requests,

            /// <summary>
            /// At least that many of up to three parts, counted together. The river counts its cells.
            /// </summary>
            Parts,

            /// <summary>
            /// At least that many parts of a type (PARTS_TYPE).
            /// </summary>
            PartType,

            /// <summary>
            /// At least that many houses that are all this: the part (0 any), its paint (HousePaints), its resident (-1 none needed, 0 anyone, or a townsperson), how high it stands (0 for any height), a part
            /// on it, a type of part on it, and a part around it (0 for none).
            /// </summary>
            Houses,

            /// <summary>
            /// The grounds that hold each other up are level.
            /// </summary>
            LevelGrounds,

            /// <summary>
            /// A part stands between two others: the part, the two others, how far they may be from each other, and it from the line between them.
            /// </summary>
            PartBetween,

            /// <summary>
            /// At least that many cells of the river within a distance of up to three parts: the count, the distance, then each part and how many it counts at most.
            /// </summary>
            RiverNearParts,

            /// <summary>
            /// A part stands on another.
            /// </summary>
            PartOnPart,

            /// <summary>
            /// At least that many parts of a type around the first of a part.
            /// </summary>
            TypeAroundPart,

            /// <summary>
            /// A part stands within a distance of the middle of the ground; the garden's other rules then count from it.
            /// </summary>
            GardenMiddle,

            /// <summary>
            /// At least that many of a part whose distance east or west of the middle is between two distances.
            /// </summary>
            GardenColumns,

            /// <summary>
            /// At least that many of a part less far than a distance north or south of the middle.
            /// </summary>
            GardenRow,

            /// <summary>
            /// At least that many of a part in a corner (GardenCorners), that far from the middle on both axes.
            /// </summary>
            GardenCorner,

            /// <summary>
            /// A part on both sides of the middle: how far north or south at most, how far east and west at least.
            /// </summary>
            GardenSides,

            /// <summary>
            /// At least that many of a part with the river within a distance.
            /// </summary>
            PartsByRiver
        }

        /// <summary>
        /// The paint a house has to wear: any, one of the game's eight, or any but the three its other conditions ask for.
        /// </summary>
        public enum HousePaints { Any = -1, Red, Blue, Yellow, Green, Orange, Purple, Pink, Black, NotBlueGreenPurple }

        public enum GardenCorners { NorthWest, NorthEast, SouthWest, SouthEast }

        public const int None = -1;
        public const int AnyResident = -1;
        public const int Anyone = 0;

        private const int MaximumValueCount = 8;

        /// <summary>
        /// The values a rule of each kind starts with, as many as it takes.
        /// </summary>
        private static readonly int[][] ArrayFirstValue =
        {
            new int[] { 30 },
            new int[] { 0 },
            new int[] { -1, -1, -1, -1 },
            new int[] { 1, 0, 0, 0 },
            new int[] { 1, 2 },
            new int[] { 1, 0, -1, -1, 0, 0, 0, 0 },
            new int[0],
            new int[] { 0, 0, 0, 800, 100 },
            new int[] { 15, 350, 0, 0, 0, 0, 0, 0 },
            new int[] { 0, 0 },
            new int[] { 1, 8, 0 },
            new int[] { 0, 300 },
            new int[] { 1, 0, 0, 50 },
            new int[] { 1, 0, 50 },
            new int[] { 1, 0, 0, 50 },
            new int[] { 0, 100, 50 },
            new int[] { 1, 0, 50 }
        };

        private Kinds _Kind;
        private readonly int[] _ArrayValue;

        public VillageRule(Kinds Kind)
        {
            _ArrayValue = new int[MaximumValueCount];
            this.Kind = Kind;
        }

        /// <summary>
        /// The values after those given stay as a rule of the kind starts with them.
        /// </summary>
        public VillageRule(Kinds Kind, int[] ArrayGivenValue)
            : this(Kind)
        {
            Array.Copy(ArrayGivenValue, _ArrayValue, ArrayGivenValue.Length);
        }

        /// <summary>
        /// How many values the kind takes.
        /// </summary>
        public int ValueCount
        {
            get
            {
                return ArrayFirstValue[(int)_Kind].Length;
            }
        }

        #region Properties

        [Category("Rule"),
        Description("What makes the condition true. Changing it gives the values of the new kind of rule.")]
        public Kinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
                Array.Clear(_ArrayValue, 0, MaximumValueCount);
                Array.Copy(ArrayFirstValue[(int)value], _ArrayValue, ValueCount);
            }
        }

        [Category("Rule"),
        Description("What the rule asks for.")]
        public int[] ArrayValue
        {
            get
            {
                return _ArrayValue;
            }
        }

        #endregion
    }
}
