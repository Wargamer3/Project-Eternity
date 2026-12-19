using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The circumstance bonus to AC of the target, such as from a shield or cover, counts that much lower against the spell attack, as a bolt that phases through it.
    public sealed class SpellCircumstanceArmorReductionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Circumstance Armor Reduction";

        private int _Amount = 2;

        public SpellCircumstanceArmorReductionEffect()
            : base(Name, false)
        {
        }

        public SpellCircumstanceArmorReductionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.CircumstanceArmorReduction = _Amount;
            return "Circumstance AC bonus -" + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCircumstanceArmorReductionEffect NewEffect = new SpellCircumstanceArmorReductionEffect(Params);
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCircumstanceArmorReductionEffect CopyEffect = (SpellCircumstanceArmorReductionEffect)Copy;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Attack")]
        [Description("How much lower the target's circumstance bonus to AC counts against the spell attack.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
