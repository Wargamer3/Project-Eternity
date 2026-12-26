using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the check of the action critically fails, its user attempts one with another skill against the Perception DC of the patient: a success turns it into a failure.
    public sealed class SpellCheckSoftenedFailureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Softened Failure";

        private string _Skill = "Performance";

        public SpellCheckSoftenedFailureEffect()
            : base(Name, false)
        {
        }

        public SpellCheckSoftenedFailureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Skill = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Skill);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.SofteningSkill = _Skill;
            return _Skill + " softens a critical failure";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckSoftenedFailureEffect NewEffect = new SpellCheckSoftenedFailureEffect(Params);
            NewEffect._Skill = _Skill;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckSoftenedFailureEffect CopyEffect = (SpellCheckSoftenedFailureEffect)Copy;
            _Skill = CopyEffect._Skill;
        }

        #region Properties

        [Category("Check")]
        [Description("The skill of the second check.")]
        [DefaultValue("Performance")]
        public string Skill
        {
            get
            {
                return _Skill;
            }

            set
            {
                _Skill = value;
            }
        }

        #endregion
    }
}
