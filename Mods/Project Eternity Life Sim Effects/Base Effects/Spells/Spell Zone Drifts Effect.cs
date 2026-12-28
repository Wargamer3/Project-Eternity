using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zone added last goes away from the spell user as each of its turns starts, as a poisonous cloud. Added at the Spell Cast moment after the zone.
    public sealed class SpellZoneDriftsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Drifts";

        private int _Feet = 10;

        public SpellZoneDriftsEffect()
            : base(Name, false)
        {
        }

        public SpellZoneDriftsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].DriftFeet = _Feet;
            }

            return "Drifts " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneDriftsEffect NewEffect = new SpellZoneDriftsEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneDriftsEffect CopyEffect = (SpellZoneDriftsEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Zone")]
        [Description("How far the zone goes, in feet.")]
        [DefaultValue(10)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
