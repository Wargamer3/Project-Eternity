using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One skill of a bestiary entry as the stat block prints it: the full modifier, attribute and level included. The creature is trained in it.
    public sealed class BestiarySkill
    {
        private string _SkillPath;
        private int _Modifier;

        public BestiarySkill()
        {
            _SkillPath = "Athletics";
            _Modifier = 0;
        }

        public BestiarySkill(BinaryReader BR)
            : this()
        {
            _SkillPath = BR.ReadString();
            _Modifier = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_Modifier);
        }

        public override string ToString()
        {
            if (_Modifier < 0)
            {
                return _SkillPath + " " + _Modifier;
            }

            return _SkillPath + " +" + _Modifier;
        }

        #region Properties

        [CategoryAttribute("Skill"),
        DescriptionAttribute("The skill as its path under Content/Life Sim/Proficiencies, such as Stealth or Academia Lore."),
        DefaultValueAttribute("Athletics")]
        public string SkillPath
        {
            get
            {
                return _SkillPath;
            }
            set
            {
                _SkillPath = value;
            }
        }

        [CategoryAttribute("Skill"),
        DescriptionAttribute("The printed modifier of the creature's checks with the skill."),
        DefaultValueAttribute(0)]
        public int Modifier
        {
            get
            {
                return _Modifier;
            }
            set
            {
                _Modifier = value;
            }
        }

        #endregion
    }
}
