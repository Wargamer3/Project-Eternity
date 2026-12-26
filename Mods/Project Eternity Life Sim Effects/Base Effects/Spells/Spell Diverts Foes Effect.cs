using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action is used for an ally: the check of its user, made against each foe instead of the ally, hides the ally from those whose attention it diverts, until the end of the
    // turn of that ally. Comes with Life Sim Spell User Check.
    public sealed class SpellDivertsFoesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Diverts Foes";

        private string _When = "Hit";

        public SpellDivertsFoesEffect()
            : base(Name, false)
        {
        }

        public SpellDivertsFoesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.DivertsFoesWhen = _When;
            return "Diverts the foes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDivertsFoesEffect NewEffect = new SpellDivertsFoesEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDivertsFoesEffect CopyEffect = (SpellDivertsFoesEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Check")]
        [Description("The degrees of the check that divert a foe: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("Hit")]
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
