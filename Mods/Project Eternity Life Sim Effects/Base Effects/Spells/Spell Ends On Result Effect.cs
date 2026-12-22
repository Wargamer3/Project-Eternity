using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for the creature on the degree of its result, as a haunting it shakes off with a critical success. Added at any moment of the spell whose
    // creature saves.
    public sealed class SpellEndsOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends On Result";

        private string _When = "Critical";

        public SpellEndsOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellEndsOnResultEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.EndsForCreatureWhen = _When;

            return "Ends on a result";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsOnResultEffect NewEffect = new SpellEndsOnResultEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsOnResultEffect CopyEffect = (SpellEndsOnResultEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("The degree that ends it: Critical (a critical success), Success, FailureOnly, Failure or CriticalFailure.")]
        [DefaultValue("Critical")]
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
