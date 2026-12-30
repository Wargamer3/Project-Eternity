using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something rises in the nearest flat and empty place outdoors, and vanishes with the spell: a cabin with beds, a manor, or a clay pot.
    public sealed class SpellRaisesBuildingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Building";

        private string _BuildingName = "Conjured Cabin";
        private SpellBuilding.Buildings _Building = SpellBuilding.Buildings.Cabin;
        private int _RangeFeet = 30;
        private bool _EndsWhenLeft = false;

        public SpellRaisesBuildingEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesBuildingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BuildingName = BR.ReadString();
            _Building = (SpellBuilding.Buildings)BR.ReadByte();
            _RangeFeet = BR.ReadInt32();
            _EndsWhenLeft = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BuildingName);
            BW.Write((byte)_Building);
            BW.Write(_RangeFeet);
            BW.Write(_EndsWhenLeft);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellBuilding(_BuildingName, _Building, _RangeFeet, _EndsWhenLeft));
            return "Raises a building";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesBuildingEffect NewEffect = new SpellRaisesBuildingEffect(Params);
            NewEffect._BuildingName = _BuildingName;
            NewEffect._Building = _Building;
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._EndsWhenLeft = _EndsWhenLeft;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesBuildingEffect CopyEffect = (SpellRaisesBuildingEffect)Copy;
            _BuildingName = CopyEffect._BuildingName;
            _Building = CopyEffect._Building;
            _RangeFeet = CopyEffect._RangeFeet;
            _EndsWhenLeft = CopyEffect._EndsWhenLeft;
        }

        #region Properties

        [Category("Building")]
        [Description("Its name in the world.")]
        [DefaultValue("Conjured Cabin")]
        public string BuildingName
        {
            get
            {
                return _BuildingName;
            }

            set
            {
                _BuildingName = value;
            }
        }

        [Category("Building")]
        [Description("What rises: a cabin of one room with two beds, a manor of two floors, or a pot.")]
        [DefaultValue(SpellBuilding.Buildings.Cabin)]
        public SpellBuilding.Buildings Building
        {
            get
            {
                return _Building;
            }

            set
            {
                _Building = value;
            }
        }

        [Category("Building")]
        [Description("How far from its user it can stand, in feet.")]
        [DefaultValue(30)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Building")]
        [Description("True when the spell ends once its user went in and came out.")]
        [DefaultValue(false)]
        public bool EndsWhenLeft
        {
            get
            {
                return _EndsWhenLeft;
            }

            set
            {
                _EndsWhenLeft = value;
            }
        }

        #endregion
    }
}
