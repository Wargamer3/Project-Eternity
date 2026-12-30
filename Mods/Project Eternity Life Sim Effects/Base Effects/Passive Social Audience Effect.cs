using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character talks several people round at once, the more the better it is with the skill.
    public sealed class PassiveSocialAudienceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Social Audience";

        private string _ActionName = "Make an Impression";
        private string _SkillPath = "Diplomacy";
        private int _TrainedCount = 10;
        private int _ExpertCount = 20;
        private int _MasterCount = 50;
        private int _LegendaryCount = 100;

        public PassiveSocialAudienceEffect()
            : base(Name, false)
        {
        }

        public PassiveSocialAudienceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionName = BR.ReadString();
            _SkillPath = BR.ReadString();
            _TrainedCount = BR.ReadInt32();
            _ExpertCount = BR.ReadInt32();
            _MasterCount = BR.ReadInt32();
            _LegendaryCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionName);
            BW.Write(_SkillPath);
            BW.Write(_TrainedCount);
            BW.Write(_ExpertCount);
            BW.Write(_MasterCount);
            BW.Write(_LegendaryCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.ListAudience.Add(new SocialAudience(_ActionName, _SkillPath, _TrainedCount, _ExpertCount, _MasterCount, _LegendaryCount));
            return "Larger audience for " + _ActionName;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSocialAudienceEffect NewEffect = new PassiveSocialAudienceEffect(Params);
            NewEffect._ActionName = _ActionName;
            NewEffect._SkillPath = _SkillPath;
            NewEffect._TrainedCount = _TrainedCount;
            NewEffect._ExpertCount = _ExpertCount;
            NewEffect._MasterCount = _MasterCount;
            NewEffect._LegendaryCount = _LegendaryCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSocialAudienceEffect CopyEffect = (PassiveSocialAudienceEffect)Copy;
            _ActionName = CopyEffect._ActionName;
            _SkillPath = CopyEffect._SkillPath;
            _TrainedCount = CopyEffect._TrainedCount;
            _ExpertCount = CopyEffect._ExpertCount;
            _MasterCount = CopyEffect._MasterCount;
            _LegendaryCount = CopyEffect._LegendaryCount;
        }

        #region Properties

        [Category("Audience")]
        [Description("The action, as Make an Impression or Coerce.")]
        [DefaultValue("Make an Impression")]
        public string ActionName
        {
            get
            {
                return _ActionName;
            }

            set
            {
                _ActionName = value;
            }
        }

        [Category("Audience")]
        [Description("The skill whose rank decides how many people hear it out.")]
        [DefaultValue("Diplomacy")]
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

        [Category("Audience")]
        [Description("How many people for someone trained.")]
        [DefaultValue(10)]
        public int TrainedCount
        {
            get
            {
                return _TrainedCount;
            }

            set
            {
                _TrainedCount = value;
            }
        }

        [Category("Audience")]
        [Description("How many people for an expert.")]
        [DefaultValue(20)]
        public int ExpertCount
        {
            get
            {
                return _ExpertCount;
            }

            set
            {
                _ExpertCount = value;
            }
        }

        [Category("Audience")]
        [Description("How many people for a master.")]
        [DefaultValue(50)]
        public int MasterCount
        {
            get
            {
                return _MasterCount;
            }

            set
            {
                _MasterCount = value;
            }
        }

        [Category("Audience")]
        [Description("How many people for someone legendary.")]
        [DefaultValue(100)]
        public int LegendaryCount
        {
            get
            {
                return _LegendaryCount;
            }

            set
            {
                _LegendaryCount = value;
            }
        }

        #endregion
    }
}
