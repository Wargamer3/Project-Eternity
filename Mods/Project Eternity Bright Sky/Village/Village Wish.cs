using System;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Something a townsperson wants of a house before they live in it (WISH of geo1.cfg): a kind of wish and the numbers it takes.
    /// </summary>
    public class VillageWish
    {
        public enum Kinds
        {
            /// <summary>
            /// The story set that flag.
            /// </summary>
            StoryFlag,

            /// <summary>
            /// At least that many parts of a type (PARTS_TYPE) around the house.
            /// </summary>
            PartType,

            /// <summary>
            /// At least that many of a part around the house.
            /// </summary>
            Part,

            /// <summary>
            /// The house wears a paint: which one, then which of the house's paints, 0 the first or 1 the second, which is the first of a house with only one.
            /// </summary>
            Paint,

            /// <summary>
            /// Not in that village.
            /// </summary>
            OtherVillage,

            /// <summary>
            /// Only in that house.
            /// </summary>
            House,

            /// <summary>
            /// Not in that house.
            /// </summary>
            OtherHouse,

            /// <summary>
            /// The house and what is around it have at least that many culture points.
            /// </summary>
            CulturePoints,

            /// <summary>
            /// The house stands at least that high in a village, -1 for all of them.
            /// </summary>
            Height,

            /// <summary>
            /// At least that many cells of the river within a distance.
            /// </summary>
            River,

            /// <summary>
            /// No river within a distance.
            /// </summary>
            NoRiver
        }

        public const int EveryVillage = -1;
        private const int MaximumValueCount = 2;

        /// <summary>
        /// The values a wish of each kind starts with, as many as it takes.
        /// </summary>
        private static readonly int[][] ArrayFirstValue =
        {
            new int[] { 0 },
            new int[] { 1, 2 },
            new int[] { 1, 0 },
            new int[] { 0, 1 },
            new int[] { 0 },
            new int[] { 0 },
            new int[] { 0 },
            new int[] { 20 },
            new int[] { 84, -1 },
            new int[] { 3, 300 },
            new int[] { 300 }
        };

        private Kinds _Kind;
        private readonly int[] _ArrayValue;

        public VillageWish()
            : this(Kinds.PartType)
        {
        }

        public VillageWish(Kinds Kind)
        {
            _ArrayValue = new int[MaximumValueCount];
            this.Kind = Kind;
        }

        public VillageWish(Kinds Kind, int[] ArrayGivenValue)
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

        [Category("Wish"),
        Description("What they want. Changing it gives the values of the new kind of wish.")]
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

        [Category("Wish"),
        Description("What the wish asks for.")]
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
