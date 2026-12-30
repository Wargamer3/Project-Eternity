using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a spell with Spell Travel goes to the town: through trees or fires, or on a journey that takes time instead of at once.
    public sealed class SpellTravelWayEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Travel Way";

        private SpellTravel.Passages _Passage = SpellTravel.Passages.None;
        private int _SpeedFeet = 0;
        private int _FlightMultiplier = 0;
        private int _Minutes = 0;

        public SpellTravelWayEffect()
            : base(Name, false)
        {
        }

        public SpellTravelWayEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Passage = (SpellTravel.Passages)BR.ReadByte();
            _SpeedFeet = BR.ReadInt32();
            _FlightMultiplier = BR.ReadInt32();
            _Minutes = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Passage);
            BW.Write(_SpeedFeet);
            BW.Write(_FlightMultiplier);
            BW.Write(_Minutes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellTravel Travel = Params.SpellCastContext.Travel;
            Travel.Passage = _Passage;
            Travel.SpeedFeet = _SpeedFeet;
            Travel.FlightMultiplier = _FlightMultiplier;
            Travel.Hours = _Minutes / 60d;
            return "Way of travel";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTravelWayEffect NewEffect = new SpellTravelWayEffect(Params);
            NewEffect._Passage = _Passage;
            NewEffect._SpeedFeet = _SpeedFeet;
            NewEffect._FlightMultiplier = _FlightMultiplier;
            NewEffect._Minutes = _Minutes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTravelWayEffect CopyEffect = (SpellTravelWayEffect)Copy;
            _Passage = CopyEffect._Passage;
            _SpeedFeet = CopyEffect._SpeedFeet;
            _FlightMultiplier = CopyEffect._FlightMultiplier;
            _Minutes = CopyEffect._Minutes;
        }

        #region Properties

        [Category("Travel")]
        [Description("What its user stands beside to set out, and comes out of near the town: a tree, or the fire of a hearth.")]
        [DefaultValue(SpellTravel.Passages.None)]
        public SpellTravel.Passages Passage
        {
            get
            {
                return _Passage;
            }

            set
            {
                _Passage = value;
            }
        }

        [Category("Travel")]
        [Description("How far the travelers go in a round, in feet. 0 to arrive at once.")]
        [DefaultValue(0)]
        public int SpeedFeet
        {
            get
            {
                return _SpeedFeet;
            }

            set
            {
                _SpeedFeet = value;
            }
        }

        [Category("Travel")]
        [Description("They go that many times as fast as the user of the spell flies, which needs a fly Speed. 0 for a journey on foot.")]
        [DefaultValue(0)]
        public int FlightMultiplier
        {
            get
            {
                return _FlightMultiplier;
            }

            set
            {
                _FlightMultiplier = value;
            }
        }

        [Category("Travel")]
        [Description("How long the journey takes besides.")]
        [DefaultValue(0)]
        public int Minutes
        {
            get
            {
                return _Minutes;
            }

            set
            {
                _Minutes = value;
            }
        }

        #endregion
    }
}
