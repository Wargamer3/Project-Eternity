using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character talks people round with a skill the action doesn't ask for, when it is better with it, or gets a bonus with the usual one.
    public sealed class PassiveSocialSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Social Skill";

        private string _SkillPath = "Performance";
        private string _ActionNames = "Make an Impression";
        private int _SkillBonus = 0;
        private int _UsualSkillBonus = 0;
        private SocialSkill.Audiences _Audience = SocialSkill.Audiences.Everyone;
        private string _AudienceName = "";
        private bool _SparesAttitude = false;

        public PassiveSocialSkillEffect()
            : base(Name, false)
        {
        }

        public PassiveSocialSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _ActionNames = BR.ReadString();
            _SkillBonus = BR.ReadInt32();
            _UsualSkillBonus = BR.ReadInt32();
            _Audience = Enum.GetValues<SocialSkill.Audiences>()[BR.ReadByte()];
            _AudienceName = BR.ReadString();
            _SparesAttitude = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_ActionNames);
            BW.Write(_SkillBonus);
            BW.Write(_UsualSkillBonus);
            BW.Write(Convert.ToByte(_Audience));
            BW.Write(_AudienceName);
            BW.Write(_SparesAttitude);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.ListSkill.Add(new SocialSkill(_SkillPath, _ActionNames, _SkillBonus, _UsualSkillBonus, _Audience, _AudienceName, _SparesAttitude));
            return _SkillPath + " for " + _ActionNames;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSocialSkillEffect NewEffect = new PassiveSocialSkillEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._ActionNames = _ActionNames;
            NewEffect._SkillBonus = _SkillBonus;
            NewEffect._UsualSkillBonus = _UsualSkillBonus;
            NewEffect._Audience = _Audience;
            NewEffect._AudienceName = _AudienceName;
            NewEffect._SparesAttitude = _SparesAttitude;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSocialSkillEffect CopyEffect = (PassiveSocialSkillEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _ActionNames = CopyEffect._ActionNames;
            _SkillBonus = CopyEffect._SkillBonus;
            _UsualSkillBonus = CopyEffect._UsualSkillBonus;
            _Audience = CopyEffect._Audience;
            _AudienceName = CopyEffect._AudienceName;
            _SparesAttitude = CopyEffect._SparesAttitude;
        }

        #region Properties

        [Category("Skill")]
        [Description("The skill the character can use.")]
        [DefaultValue("Performance")]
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
        [Description("The actions it can use it for, separated by |: Make an Impression, Request, Coerce, Lie or Gather Information.")]
        [DefaultValue("Make an Impression")]
        public string ActionNames
        {
            get
            {
                return _ActionNames;
            }

            set
            {
                _ActionNames = value;
            }
        }

        [Category("Bonus")]
        [Description("The circumstance bonus to the check with this skill.")]
        [DefaultValue(0)]
        public int SkillBonus
        {
            get
            {
                return _SkillBonus;
            }

            set
            {
                _SkillBonus = value;
            }
        }

        [Category("Bonus")]
        [Description("The circumstance bonus to the check when the character uses the usual skill of the action instead.")]
        [DefaultValue(0)]
        public int UsualSkillBonus
        {
            get
            {
                return _UsualSkillBonus;
            }

            set
            {
                _UsualSkillBonus = value;
            }
        }

        [Category("Audience")]
        [Description("Who it works on: everyone, those of the same faith, those of a background, or those the character impressed lately.")]
        [DefaultValue(SocialSkill.Audiences.Everyone)]
        public SocialSkill.Audiences Audience
        {
            get
            {
                return _Audience;
            }

            set
            {
                _Audience = value;
            }
        }

        [Category("Audience")]
        [Description("The name of the background, or the skill the listeners were impressed with. Empty for the other audiences.")]
        [DefaultValue("")]
        public string AudienceName
        {
            get
            {
                return _AudienceName;
            }

            set
            {
                _AudienceName = value;
            }
        }

        [Category("Audience")]
        [Description("Whether a critical failure only counts as a failure.")]
        [DefaultValue(false)]
        public bool SparesAttitude
        {
            get
            {
                return _SparesAttitude;
            }

            set
            {
                _SparesAttitude = value;
            }
        }

        #endregion
    }
}
