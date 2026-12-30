using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the character hears when it asks around helps it recall more: a circumstance bonus to its next check to Recall Knowledge.
    public sealed class PassiveInquiryInsightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Inquiry Insight";

        private string _SkillPath = "Society";
        private int _Bonus = 1;

        public PassiveInquiryInsightEffect()
            : base(Name, false)
        {
        }

        public PassiveInquiryInsightEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.SetInquiryInsight(_SkillPath, _Bonus);
            return "Insight from inquiries";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveInquiryInsightEffect NewEffect = new PassiveInquiryInsightEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveInquiryInsightEffect CopyEffect = (PassiveInquiryInsightEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Information")]
        [Description("The skill the character must ask around with.")]
        [DefaultValue("Society")]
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

        [Category("Information")]
        [Description("The circumstance bonus.")]
        [DefaultValue(1)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
