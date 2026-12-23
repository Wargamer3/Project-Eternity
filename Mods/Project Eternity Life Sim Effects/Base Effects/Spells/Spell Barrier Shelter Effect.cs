using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature standing in the space of a section of the barrier has cover when it is small enough to fit in it: a Small or smaller creature, or a prone Medium one. Added
    // after the Spell Barrier effect.
    public sealed class SpellBarrierShelterEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Shelter";

        private int _CoverBonus = 2;

        public SpellBarrierShelterEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierShelterEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CoverBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CoverBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Barrier.ShelterCoverBonus = _CoverBonus;
            return "Barrier shelter";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierShelterEffect NewEffect = new SpellBarrierShelterEffect(Params);

            NewEffect._CoverBonus = _CoverBonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierShelterEffect CopyEffect = (SpellBarrierShelterEffect)Copy;

            _CoverBonus = CopyEffect._CoverBonus;
        }

        #region Properties

        [Category("Barrier")]
        [Description("The circumstance bonus to AC of the cover: 1 for lesser cover, 2 for standard, 4 for greater.")]
        [DefaultValue(2)]
        public int CoverBonus
        {
            get
            {
                return _CoverBonus;
            }
            set
            {
                _CoverBonus = value;
            }
        }

        #endregion
    }
}
