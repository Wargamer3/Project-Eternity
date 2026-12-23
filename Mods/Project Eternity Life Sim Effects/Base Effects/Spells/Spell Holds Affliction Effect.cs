using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The affliction the spell gives ends with the spell. With types to draw, the spell user takes an affliction of the target instead, at the same stage, until the spell ends.
    public sealed class SpellHoldsAfflictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Holds Affliction";

        private string _DrawnAfflictionTypes = "";

        public SpellHoldsAfflictionEffect()
            : base(Name, false)
        {
        }

        public SpellHoldsAfflictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DrawnAfflictionTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DrawnAfflictionTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.HoldsAffliction = true;
            Params.SpellCastContext.Outcome.DrawnAfflictionTypes = _DrawnAfflictionTypes;
            return "Holds an affliction " + _DrawnAfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHoldsAfflictionEffect NewEffect = new SpellHoldsAfflictionEffect(Params);
            NewEffect._DrawnAfflictionTypes = _DrawnAfflictionTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHoldsAfflictionEffect CopyEffect = (SpellHoldsAfflictionEffect)Copy;
            _DrawnAfflictionTypes = CopyEffect._DrawnAfflictionTypes;
        }

        #region Properties

        [Category("Affliction")]
        [Description("The types of affliction the spell user takes from the target, separated by |: Curse, Disease or Poison. Empty for one the spell gives.")]
        [DefaultValue("")]
        public string DrawnAfflictionTypes
        {
            get
            {
                return _DrawnAfflictionTypes;
            }
            set
            {
                _DrawnAfflictionTypes = value;
            }
        }

        #endregion
    }
}
