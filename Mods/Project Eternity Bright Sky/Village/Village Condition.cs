using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One thing the future needs of the village (CONDITION of geo1.cfg, and the WANTED line after it).
    /// </summary>
    public class VillageCondition
    {
        private string _Name;
        private int _Geostone;
        private VillageRule _Rule;

        public bool IsMet;

        public VillageCondition(string Name, int Geostone)
        {
            _Name = Name;
            _Geostone = Geostone;
            _Rule = new VillageRule(VillageRule.Kinds.CulturePoints);
            IsMet = false;
        }

        #region Properties

        [Category("Condition"),
        Description("What the menu says of the condition. The number it names is only text: the one that counts is in the rule.")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Condition"),
        Description("The geostone that tells of it: the dungeon times 100, plus the floor. 0 when it is always known.")]
        public int Geostone
        {
            get
            {
                return _Geostone;
            }
            set
            {
                _Geostone = value;
            }
        }

        [Category("Condition"),
        Description("What makes it true.")]
        public VillageRule Rule
        {
            get
            {
                return _Rule;
            }
            set
            {
                _Rule = value;
            }
        }

        #endregion
    }
}
