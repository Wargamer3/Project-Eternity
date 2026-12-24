using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A skill and the creature traits it tells about, as Nature for animals.
    public sealed class KnowledgeSkill
    {
        private string _SkillPath;
        private string _CreatureTraits;

        public KnowledgeSkill()
        {
            _SkillPath = string.Empty;
            _CreatureTraits = string.Empty;
        }

        public KnowledgeSkill(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _CreatureTraits = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_CreatureTraits);
        }

        public bool CoversAny(List<string> ListCreatureTraitName)
        {
            foreach (string CoveredTraitName in _CreatureTraits.Split('|'))
            {
                if (ListCreatureTraitName.Contains(CoveredTraitName.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            return _SkillPath + ": " + _CreatureTraits;
        }

        #region Properties

        [Category("Knowledge")]
        [Description("Path of the skill, relative to the Proficiencies folder and without its extension, such as Nature.")]
        [DefaultValue("")]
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

        [Category("Knowledge")]
        [Description("Names of the creature traits the skill tells about, separated by |, such as Animal|Plant.")]
        [DefaultValue("")]
        public string CreatureTraits
        {
            get
            {
                return _CreatureTraits;
            }
            set
            {
                _CreatureTraits = value;
            }
        }

        #endregion
    }
}
