using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the action can be rolled with another skill its user is trained in, as Nature instead of Medicine. The better one counts, with the bonuses that come with it.
    public sealed class SpellCheckOtherSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Other Skill";

        private string _Skills = "Nature";
        private int _CircumstanceBonus = 0;
        private int _ItemBonus = 0;

        public SpellCheckOtherSkillEffect()
            : base(Name, false)
        {
        }

        public SpellCheckOtherSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Skills = BR.ReadString();
            _CircumstanceBonus = BR.ReadInt32();
            _ItemBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Skills);
            BW.Write(_CircumstanceBonus);
            BW.Write(_ItemBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string OtherSkill in _Skills.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.SpellCastContext.Outcome.UserCheck.OfferSkill(OtherSkill, _CircumstanceBonus, _ItemBonus);
            }

            return _Skills + " instead";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckOtherSkillEffect NewEffect = new SpellCheckOtherSkillEffect(Params);
            NewEffect._Skills = _Skills;
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            NewEffect._ItemBonus = _ItemBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckOtherSkillEffect CopyEffect = (SpellCheckOtherSkillEffect)Copy;
            _Skills = CopyEffect._Skills;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
            _ItemBonus = CopyEffect._ItemBonus;
        }

        #region Properties

        [Category("Check")]
        [Description("The skills it can be rolled with, separated by |.")]
        [DefaultValue("Nature")]
        public string Skills
        {
            get
            {
                return _Skills;
            }

            set
            {
                _Skills = value;
            }
        }

        [Category("Check")]
        [Description("The circumstance bonus of a check with one of them.")]
        [DefaultValue(0)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }

            set
            {
                _CircumstanceBonus = value;
            }
        }

        [Category("Check")]
        [Description("The item bonus of a check with one of them.")]
        [DefaultValue(0)]
        public int ItemBonus
        {
            get
            {
                return _ItemBonus;
            }

            set
            {
                _ItemBonus = value;
            }
        }

        #endregion
    }
}
