using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The several areas the cast places can overlap, but not their centers, as stars that fall close to each other. A creature in more than one is still affected once.
    // Goes with
    // a Spell Several Areas effect.
    public sealed class SpellAreasMayOverlapEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Areas May Overlap";

        private int _CenterFeet = 10;

        public SpellAreasMayOverlapEffect()
            : base(Name, false)
        {
        }

        public SpellAreasMayOverlapEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CenterFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CenterFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.AreaCenterFeet = _CenterFeet;
            return "Areas may overlap";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAreasMayOverlapEffect NewEffect = new SpellAreasMayOverlapEffect(Params);
            NewEffect._CenterFeet = _CenterFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAreasMayOverlapEffect CopyEffect = (SpellAreasMayOverlapEffect)Copy;
            _CenterFeet = CopyEffect._CenterFeet;
        }

        #region Properties

        [Category("Area")]
        [Description("How far around the middle of an area no other center can come, in feet.")]
        [DefaultValue(10)]
        public int CenterFeet
        {
            get
            {
                return _CenterFeet;
            }

            set
            {
                _CenterFeet = value;
            }
        }

        #endregion
    }
}
