using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A townsperson who can live in the villages (RESIDENT of geo1.cfg): how they arrange a house, and what they want of it.
    /// </summary>
    public class VillageResident
    {
        /// <summary>
        /// The four insides of a house, by the end of their names.
        /// </summary>
        public enum HouseInsides { A, B, C, D }

        private readonly int _Number;
        private HouseInsides _HouseInside;
        private int _FirstChapter;
        private readonly List<VillageWish> _ListWish;

        public VillageResident(int Number, HouseInsides HouseInside, int FirstChapter)
        {
            _Number = Number;
            _HouseInside = HouseInside;
            _FirstChapter = FirstChapter;
            _ListWish = new List<VillageWish>();
        }

        #region Properties

        [Category("Resident"),
        Description("The number of the townsperson.")]
        public int Number
        {
            get
            {
                return _Number;
            }
        }

        [Category("Resident"),
        Description("Which of the four insides their house gets.")]
        public HouseInsides HouseInside
        {
            get
            {
                return _HouseInside;
            }
            set
            {
                _HouseInside = value;
            }
        }

        [Category("Resident"),
        Description("The chapter of the story from which they can move in, once they joined the party. 0 for no other wait.")]
        public int FirstChapter
        {
            get
            {
                return _FirstChapter;
            }
            set
            {
                _FirstChapter = value;
            }
        }

        [Category("Resident"),
        DisplayName("Wishes"),
        Description("What they want of a house. They live in one that has all of it.")]
        public List<VillageWish> ListWish
        {
            get
            {
                return _ListWish;
            }
        }

        #endregion
    }
}
