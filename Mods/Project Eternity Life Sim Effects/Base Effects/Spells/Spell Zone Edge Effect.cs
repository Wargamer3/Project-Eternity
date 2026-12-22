using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell stands lower than the ground around it, as a trench: entering or leaving it costs more movement, and a creature on one side of its edge has
    // cover from those on the other. Added after the effect that adds the zone.
    public sealed class SpellZoneEdgeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Edge";

        private int _CrossingFeet = 5;
        private int _CoverBonus = 2;

        public SpellZoneEdgeEffect()
            : base(Name, false)
        {
        }

        public SpellZoneEdgeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CrossingFeet = BR.ReadInt32();
            _CoverBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CrossingFeet);
            BW.Write(_CoverBonus);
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
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Edge = new SpellZoneEdge(_CrossingFeet, _CoverBonus);
            }

            return "Zone edge";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneEdgeEffect NewEffect = new SpellZoneEdgeEffect(Params);

            NewEffect._CrossingFeet = _CrossingFeet;
            NewEffect._CoverBonus = _CoverBonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneEdgeEffect CopyEffect = (SpellZoneEdgeEffect)Copy;

            _CrossingFeet = CopyEffect._CrossingFeet;
            _CoverBonus = CopyEffect._CoverBonus;
        }

        #region Properties

        [Category("Zone")]
        [Description("The extra feet of movement entering or leaving the zone on the ground costs.")]
        [DefaultValue(5)]
        public int CrossingFeet
        {
            get
            {
                return _CrossingFeet;
            }
            set
            {
                _CrossingFeet = value;
            }
        }

        [Category("Zone")]
        [Description("The circumstance bonus to AC of the cover between a creature in the zone and one outside it: 1 for lesser cover, 2 for standard, 4 for greater.")]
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
