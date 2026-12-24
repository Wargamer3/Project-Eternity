using System.ComponentModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// A motion with its name: the game's data keeps them in two lists.
    /// </summary>
    public class DarkCloud2Motion
    {
        public readonly MonsterMotion Keys;
        private string _Name;

        /// <summary>
        /// The list the motion is in, which writes the name down, or null.
        /// </summary>
        private DarkCloud2MotionList OwnerList;

        public DarkCloud2Motion()
        {
            _Name = string.Empty;
            Keys = new MonsterMotion();
        }

        public DarkCloud2Motion(string Name, MonsterMotion Keys)
        {
            _Name = Name;
            this.Keys = Keys;
        }

        public void SetOwner(DarkCloud2MotionList NewOwner)
        {
            OwnerList = NewOwner;
        }

        public override string ToString()
        {
            return "Motion " + _Name;
        }

        #region Properties

        [Description("Name of the motion (KEY line): Dark Cloud 2's scripts start it by this name."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
                if (OwnerList != null)
                {
                    OwnerList.WriteName(this);
                }
            }
        }

        [Description("First key frame of the motion."),
        DefaultValue(0)]
        public int Start
        {
            get
            {
                return Keys.Start;
            }
            set
            {
                Keys.Start = value;
            }
        }

        [Description("Last key frame of the motion."),
        DefaultValue(0)]
        public int End
        {
            get
            {
                return Keys.End;
            }
            set
            {
                Keys.End = value;
            }
        }

        [Description("Key frames the motion advances each tick."),
        DefaultValue(0f)]
        public float Speed
        {
            get
            {
                return Keys.Speed;
            }
            set
            {
                Keys.Speed = value;
            }
        }

        #endregion
    }
}
