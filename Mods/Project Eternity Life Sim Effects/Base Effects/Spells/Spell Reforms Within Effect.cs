using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the spell ends at the end of the turn, its user re-forms in a space it chooses within the distance of where it is, as one dispersed into air.
    // Added at the Spell Cast moment.
    public sealed class SpellReformsWithinEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reforms Within";

        private int _DistanceFeet = 15;

        public SpellReformsWithinEffect()
            : base(Name, false)
        {
        }

        public SpellReformsWithinEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ReformDistanceFeet = _DistanceFeet;

            return "Re-forms";
        }

        protected override BaseEffect DoCopy()
        {
            SpellReformsWithinEffect NewEffect = new SpellReformsWithinEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellReformsWithinEffect CopyEffect = (SpellReformsWithinEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Reform")]
        [Description("How far from where it is the spell user can re-form, in feet.")]
        [DefaultValue(15)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
