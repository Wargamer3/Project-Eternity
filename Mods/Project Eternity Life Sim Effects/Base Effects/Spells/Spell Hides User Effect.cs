using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user becomes hidden from each creature its check diverted, until it acts in a way that shows it or its turn ends. Added at the Spell Cast moment, with the
    // Spell User Check effect.
    public sealed class SpellHidesUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Hides User";

        private string _When = "Success";

        public SpellHidesUserEffect()
            : base(Name, false)
        {
        }

        public SpellHidesUserEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.HidesUserWhen = _When;
            return "Diverts attention";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHidesUserEffect NewEffect = new SpellHidesUserEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHidesUserEffect CopyEffect = (SpellHidesUserEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("The degree of the check that diverts a creature: Success, Critical, Hit for both, or several separated by |.")]
        [DefaultValue("Success")]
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
