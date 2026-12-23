using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zones of the spell grow when a creature gets a degree of the save, as a cloud of rust that metal feeds.
    public sealed class SpellZoneGrowsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Grows";

        private string _When = "Failure";
        private int _Feet = 5;
        private int _MaximumFeet = 40;

        public SpellZoneGrowsEffect()
            : base(Name, false)
        {
        }

        public SpellZoneGrowsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Feet = BR.ReadInt32();
            _MaximumFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_Feet);
            BW.Write(_MaximumFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.ZoneGrowthWhen = _When;
            Outcome.ZoneGrowthFeet = _Feet;
            Outcome.ZoneGrowthMaximumFeet = _MaximumFeet;
            return "The zone grows by " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneGrowsEffect NewEffect = new SpellZoneGrowsEffect(Params);
            NewEffect._When = _When;
            NewEffect._Feet = _Feet;
            NewEffect._MaximumFeet = _MaximumFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneGrowsEffect CopyEffect = (SpellZoneGrowsEffect)Copy;
            _When = CopyEffect._When;
            _Feet = CopyEffect._Feet;
            _MaximumFeet = CopyEffect._MaximumFeet;
        }

        #region Properties

        [Category("Growth")]
        [Description("The degree of the save, or several separated by |.")]
        [DefaultValue("Failure")]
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

        [Category("Growth")]
        [Description("How many feet the zones grow by.")]
        [DefaultValue(5)]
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

        [Category("Growth")]
        [Description("The size, in feet, the zones never grow past.")]
        [DefaultValue(40)]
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
