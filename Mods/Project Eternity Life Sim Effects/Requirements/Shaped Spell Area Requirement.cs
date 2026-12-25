using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell has one of the areas, and one of a size between the two when they are given.
    public sealed class ShapedSpellAreaRequirement : LifeSimRequirement
    {
        private string _Areas = "Burst|Cone|Line";
        private int _MinimumFeet = 0;
        private int _MaximumFeet = 0;

        public ShapedSpellAreaRequirement()
            : this(null)
        {
        }

        public ShapedSpellAreaRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Area", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Areas = BR.ReadString();
            _MinimumFeet = BR.ReadInt32();
            _MaximumFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Areas);
            BW.Write(_MinimumFeet);
            BW.Write(_MaximumFeet);
        }

        public override bool CanActivatePassive()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.AreaFeet < _MinimumFeet || (_MaximumFeet > 0 && SpellCastContext.AreaFeet > _MaximumFeet))
            {
                return false;
            }

            return Array.IndexOf(_Areas.Split('|', StringSplitOptions.TrimEntries), SpellCastContext.Area.ToString()) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellAreaRequirement NewRequirement = new ShapedSpellAreaRequirement(Params);
            NewRequirement._Areas = _Areas;
            NewRequirement._MinimumFeet = _MinimumFeet;
            NewRequirement._MaximumFeet = _MaximumFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellAreaRequirement CopyRequirement = (ShapedSpellAreaRequirement)Copy;
            _Areas = CopyRequirement._Areas;
            _MinimumFeet = CopyRequirement._MinimumFeet;
            _MaximumFeet = CopyRequirement._MaximumFeet;
        }

        #region Properties

        [Category("Spell")]
        [Description("Areas, separated by |.")]
        [DefaultValue("Burst|Cone|Line")]
        public string Areas
        {
            get
            {
                return _Areas;
            }

            set
            {
                _Areas = value;
            }
        }

        [Category("Spell")]
        [Description("Smallest area, in feet. 0 for any.")]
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

        [Category("Spell")]
        [Description("Largest area, in feet. 0 for any.")]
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
