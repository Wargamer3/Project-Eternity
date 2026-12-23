using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The whole spell ends on a result against the creature, its zones and barriers included, once what the moment does is applied, as a veil the creature steps out of.
    // Spell Ends On Result ends it for one creature only.
    public sealed class SpellEndsWholeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Whole";

        private string _When = "Always";

        public SpellEndsWholeEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWholeEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.EndsSpellWhen = _When;
            return "Ends the spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWholeEffect NewEffect = new SpellEndsWholeEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsWholeEffect CopyEffect = (SpellEndsWholeEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Spell")]
        [Description("The result that ends the spell, as Critical. Always for every result.")]
        [DefaultValue("Always")]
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
