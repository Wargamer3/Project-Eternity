using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches gets the bonuses of a cooked meal and of a night in a good bed for the day, as in a conjured house.
    public sealed class SpellHostsGuestsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Hosts Guests";

        private int _MealQuality = 0;
        private int _BedComfort = 0;

        public SpellHostsGuestsEffect()
            : base(Name, false)
        {
        }

        public SpellHostsGuestsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MealQuality = BR.ReadInt32();
            _BedComfort = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MealQuality);
            BW.Write(_BedComfort);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Hospitality = new SpellHospitality(_MealQuality, _BedComfort);
            return "Hosts guests";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHostsGuestsEffect NewEffect = new SpellHostsGuestsEffect(Params);
            NewEffect._MealQuality = _MealQuality;
            NewEffect._BedComfort = _BedComfort;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHostsGuestsEffect CopyEffect = (SpellHostsGuestsEffect)Copy;
            _MealQuality = CopyEffect._MealQuality;
            _BedComfort = CopyEffect._BedComfort;
        }

        #region Properties

        [Category("Needs")]
        [Description("From 1 for a plain meal to 5 for a banquet. 0 for no meal.")]
        [DefaultValue(0)]
        public int MealQuality
        {
            get
            {
                return _MealQuality;
            }

            set
            {
                _MealQuality = value;
            }
        }

        [Category("Needs")]
        [Description("The comfort of the bed, as 8 for a king's. 0 for no bed.")]
        [DefaultValue(0)]
        public int BedComfort
        {
            get
            {
                return _BedComfort;
            }

            set
            {
                _BedComfort = value;
            }
        }

        #endregion
    }
}
