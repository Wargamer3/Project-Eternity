using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the degree of its save, the target makes a Strike against itself, and the damage gives it no flat check to end its confusion, as a cry that drives
    // the creatures it confuses to lash out at themselves.
    public sealed class SpellTargetStrikesItselfEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Target Strikes Itself";

        private string _When = "CriticalFailure";

        public SpellTargetStrikesItselfEffect()
            : base(Name, false)
        {
        }

        public SpellTargetStrikesItselfEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.SelfStrikeWhen = _When;
            return "Strikes itself on " + _When;
        }

        protected override BaseEffect DoCopy()
        {
            SpellTargetStrikesItselfEffect NewEffect = new SpellTargetStrikesItselfEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTargetStrikesItselfEffect CopyEffect = (SpellTargetStrikesItselfEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Save")]
        [Description("The degree of the target's save at which it strikes itself: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure.")]
        [DefaultValue("CriticalFailure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        #endregion
    }
}
