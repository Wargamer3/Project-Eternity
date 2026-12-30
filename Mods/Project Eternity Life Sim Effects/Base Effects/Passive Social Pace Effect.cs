using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character gets through a social action faster than others, as a threat in a few words.
    public sealed class PassiveSocialPaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Social Pace";

        private string _ActionName = "Coerce";
        private int _TimePercent = 10;
        private bool _TriesAgain = false;
        private string _SkillPath = "";

        public PassiveSocialPaceEffect()
            : base(Name, false)
        {
        }

        public PassiveSocialPaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionName = BR.ReadString();
            _TimePercent = BR.ReadInt32();
            _TriesAgain = BR.ReadBoolean();
            _SkillPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionName);
            BW.Write(_TimePercent);
            BW.Write(_TriesAgain);
            BW.Write(_SkillPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.ListPace.Add(new SocialPace(_ActionName, _TimePercent, _TriesAgain, _SkillPath));
            return "Faster " + _ActionName;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSocialPaceEffect NewEffect = new PassiveSocialPaceEffect(Params);
            NewEffect._ActionName = _ActionName;
            NewEffect._TimePercent = _TimePercent;
            NewEffect._TriesAgain = _TriesAgain;
            NewEffect._SkillPath = _SkillPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSocialPaceEffect CopyEffect = (PassiveSocialPaceEffect)Copy;
            _ActionName = CopyEffect._ActionName;
            _TimePercent = CopyEffect._TimePercent;
            _TriesAgain = CopyEffect._TriesAgain;
            _SkillPath = CopyEffect._SkillPath;
        }

        #region Properties

        [Category("Pace")]
        [Description("The action, as Coerce or Gather Information.")]
        [DefaultValue("Coerce")]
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

        [Category("Pace")]
        [Description("The share of the usual time it takes, in percent. 0 for no time at all.")]
        [DefaultValue(10)]
        public int TimePercent
        {
            get
            {
                return _TimePercent;
            }

            set
            {
                _TimePercent = value;
            }
        }

        [Category("Pace")]
        [Description("Whether the character talks for the usual time after a failure, and checks again.")]
        [DefaultValue(false)]
        public bool TriesAgain
        {
            get
            {
                return _TriesAgain;
            }

            set
            {
                _TriesAgain = value;
            }
        }

        [Category("Pace")]
        [Description("The skill the character must use for it. Empty for any.")]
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

        #endregion
    }
}
