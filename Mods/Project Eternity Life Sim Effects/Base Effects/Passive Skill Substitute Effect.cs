using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can use one skill for the actions that ask for others, when it is better with it.
    public sealed class PassiveSkillSubstituteEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Skill Substitute";

        private string _SkillPath = "Arcana";
        private string _ReplacedSkillPaths = "Nature|Occultism|Religion";

        public PassiveSkillSubstituteEffect()
            : base(Name, false)
        {
        }

        public PassiveSkillSubstituteEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _ReplacedSkillPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_ReplacedSkillPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<string> ListReplacedSkillPath = new List<string>(_ReplacedSkillPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.BattleContext.Self.Combat.AddSkillSubstitute(new SkillSubstitute(_SkillPath, ListReplacedSkillPath));
            return _SkillPath + " for " + _ReplacedSkillPaths;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSkillSubstituteEffect NewEffect = new PassiveSkillSubstituteEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._ReplacedSkillPaths = _ReplacedSkillPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSkillSubstituteEffect CopyEffect = (PassiveSkillSubstituteEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _ReplacedSkillPaths = CopyEffect._ReplacedSkillPaths;
        }

        #region Properties

        [Category("Skill")]
        [Description("The skill it uses.")]
        [DefaultValue("Arcana")]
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

        [Category("Skill")]
        [Description("The skills it stands for, separated by |.")]
        [DefaultValue("Nature|Occultism|Religion")]
        public string ReplacedSkillPaths
        {
            get
            {
                return _ReplacedSkillPaths;
            }

            set
            {
                _ReplacedSkillPaths = value;
            }
        }

        #endregion
    }
}
