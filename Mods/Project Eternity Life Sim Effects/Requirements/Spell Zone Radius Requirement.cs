using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True while the first zone of the spell has a size between the two, as an entropy that gets worse as it spreads.
    public sealed class SpellZoneRadiusRequirement : LifeSimRequirement
    {
        private int _MinimumFeet = 0;
        private int _MaximumFeet = 0;

        public SpellZoneRadiusRequirement()
            : this(null)
        {
        }

        public SpellZoneRadiusRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Zone Radius", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumFeet = BR.ReadInt32();
            _MaximumFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumFeet);
            BW.Write(_MaximumFeet);
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count == 0)
            {
                return _MinimumFeet == 0;
            }

            int RadiusFeet = LastingSpell.ListZone[0].GetRadiusFeet();
            return RadiusFeet >= _MinimumFeet && (_MaximumFeet == 0 || RadiusFeet <= _MaximumFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellZoneRadiusRequirement NewRequirement = new SpellZoneRadiusRequirement(Params);
            NewRequirement._MinimumFeet = _MinimumFeet;
            NewRequirement._MaximumFeet = _MaximumFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellZoneRadiusRequirement CopyRequirement = (SpellZoneRadiusRequirement)Copy;
            _MinimumFeet = CopyRequirement._MinimumFeet;
            _MaximumFeet = CopyRequirement._MaximumFeet;
        }

        #region Properties

        [Category("Zone")]
        [Description("The smallest radius, in feet.")]
        [DefaultValue(0)]
        public int MinimumFeet
        {
            get
            {
                return _MinimumFeet;
            }

            set
            {
                _MinimumFeet = value;
            }
        }

        [Category("Zone")]
        [Description("The largest radius, in feet. 0 for no limit.")]
        [DefaultValue(0)]
        public int MaximumFeet
        {
            get
            {
                return _MaximumFeet;
            }

            set
            {
                _MaximumFeet = value;
            }
        }

        #endregion
    }
}
