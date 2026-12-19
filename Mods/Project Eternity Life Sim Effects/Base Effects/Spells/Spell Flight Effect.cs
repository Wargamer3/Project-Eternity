using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the user of the spell, or each creature it reaches, fly for its duration, at a fly Speed equal to its land Speed.
    public sealed class SpellFlightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Flight";

        private bool _RequiresFlyAction = false;
        private int _LandSpeedDivisor = 1;
        private bool _FreeVerticalMovement = false;
        private float _PassableThicknessFeet = 0f;
        private bool _FallsAtTurnEnd = false;
        private string _HoldSkill = "Acrobatics";
        private int _HoldDifficulty = 30;
        private int _HoldMinimumRank = 0;
        private int _SpeedFeet = 0;
        private EncounterFlightRule.Flyers _Flyer = EncounterFlightRule.Flyers.SpellUser;
        private int _MinimumSpeedFeet = 0;
        private bool _LandsGentlyAtEnd = false;

        public SpellFlightEffect()
            : base(Name, false)
        {
        }

        public SpellFlightEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RequiresFlyAction = BR.ReadBoolean();
            _LandSpeedDivisor = BR.ReadInt32();
            _FreeVerticalMovement = BR.ReadBoolean();
            _PassableThicknessFeet = BR.ReadSingle();
            _FallsAtTurnEnd = BR.ReadBoolean();
            _HoldSkill = BR.ReadString();
            _HoldDifficulty = BR.ReadInt32();
            _HoldMinimumRank = BR.ReadInt32();
            _SpeedFeet = BR.ReadInt32();
            _Flyer = (EncounterFlightRule.Flyers)BR.ReadByte();
            _MinimumSpeedFeet = BR.ReadInt32();
            _LandsGentlyAtEnd = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RequiresFlyAction);
            BW.Write(_LandSpeedDivisor);
            BW.Write(_FreeVerticalMovement);
            BW.Write(_PassableThicknessFeet);
            BW.Write(_FallsAtTurnEnd);
            BW.Write(_HoldSkill);
            BW.Write(_HoldDifficulty);
            BW.Write(_HoldMinimumRank);
            BW.Write(_SpeedFeet);
            BW.Write((byte)_Flyer);
            BW.Write(_MinimumSpeedFeet);
            BW.Write(_LandsGentlyAtEnd);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.FlightRule = new EncounterFlightRule(_Flyer, _RequiresFlyAction, _LandSpeedDivisor, _FreeVerticalMovement, _PassableThicknessFeet,
                _FallsAtTurnEnd, _HoldSkill, _HoldDifficulty, _HoldMinimumRank, _SpeedFeet, _MinimumSpeedFeet, _LandsGentlyAtEnd);
            return "Flight";
        }

        protected override BaseEffect DoCopy()
        {
            SpellFlightEffect NewEffect = new SpellFlightEffect(Params);
            NewEffect._RequiresFlyAction = _RequiresFlyAction;
            NewEffect._LandSpeedDivisor = _LandSpeedDivisor;
            NewEffect._FreeVerticalMovement = _FreeVerticalMovement;
            NewEffect._PassableThicknessFeet = _PassableThicknessFeet;
            NewEffect._FallsAtTurnEnd = _FallsAtTurnEnd;
            NewEffect._HoldSkill = _HoldSkill;
            NewEffect._HoldDifficulty = _HoldDifficulty;
            NewEffect._HoldMinimumRank = _HoldMinimumRank;
            NewEffect._SpeedFeet = _SpeedFeet;
            NewEffect._Flyer = _Flyer;
            NewEffect._MinimumSpeedFeet = _MinimumSpeedFeet;
            NewEffect._LandsGentlyAtEnd = _LandsGentlyAtEnd;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFlightEffect CopyEffect = (SpellFlightEffect)Copy;
            _RequiresFlyAction = CopyEffect._RequiresFlyAction;
            _LandSpeedDivisor = CopyEffect._LandSpeedDivisor;
            _FreeVerticalMovement = CopyEffect._FreeVerticalMovement;
            _PassableThicknessFeet = CopyEffect._PassableThicknessFeet;
            _FallsAtTurnEnd = CopyEffect._FallsAtTurnEnd;
            _HoldSkill = CopyEffect._HoldSkill;
            _HoldDifficulty = CopyEffect._HoldDifficulty;
            _HoldMinimumRank = CopyEffect._HoldMinimumRank;
            _SpeedFeet = CopyEffect._SpeedFeet;
            _Flyer = CopyEffect._Flyer;
            _MinimumSpeedFeet = CopyEffect._MinimumSpeedFeet;
            _LandsGentlyAtEnd = CopyEffect._LandsGentlyAtEnd;
        }

        #region Properties

        [Category("Flight")]
        [Description("Who flies: the user of the spell, as with a spell that attacks a target and lifts its user, or each creature the spell reaches: its targets, or its user when it has none.")]
        [DefaultValue(EncounterFlightRule.Flyers.SpellUser)]
        public EncounterFlightRule.Flyers Flyer
        {
            get
            {
                return _Flyer;
            }
            set
            {
                _Flyer = value;
            }
        }

        [Category("Flight")]
        [Description("The user falls at the end of a turn in which it did not use a Fly action.")]
        [DefaultValue(false)]
        public bool RequiresFlyAction
        {
            get
            {
                return _RequiresFlyAction;
            }
            set
            {
                _RequiresFlyAction = value;
            }
        }

        [Category("Flight")]
        [Description("The land Speed of the user is divided by this number while it flies.")]
        [DefaultValue(1)]
        public int LandSpeedDivisor
        {
            get
            {
                return _LandSpeedDivisor;
            }
            set
            {
                _LandSpeedDivisor = value;
            }
        }

        [Category("Flight")]
        [Description("Flying up costs no more movement than flying in any other direction.")]
        [DefaultValue(false)]
        public bool FreeVerticalMovement
        {
            get
            {
                return _FreeVerticalMovement;
            }
            set
            {
                _FreeVerticalMovement = value;
            }
        }

        [Category("Flight")]
        [Description("The user flies through solid objects up to this thick, in feet. 0 for a flight that does not.")]
        [DefaultValue(0f)]
        public float PassableThicknessFeet
        {
            get
            {
                return _PassableThicknessFeet;
            }
            set
            {
                _PassableThicknessFeet = value;
            }
        }

        [Category("Flight")]
        [Description("The user falls when it ends its turn in the air, unless it succeeds at the hold check.")]
        [DefaultValue(false)]
        public bool FallsAtTurnEnd
        {
            get
            {
                return _FallsAtTurnEnd;
            }
            set
            {
                _FallsAtTurnEnd = value;
            }
        }

        [Category("Hold")]
        [Description("Skill of the check that keeps the user in the air at the end of its turn.")]
        [DefaultValue("Acrobatics")]
        public string HoldSkill
        {
            get
            {
                return _HoldSkill;
            }
            set
            {
                _HoldSkill = value;
            }
        }

        [Category("Hold")]
        [Description("DC of the check that keeps the user in the air at the end of its turn.")]
        [DefaultValue(30)]
        public int HoldDifficulty
        {
            get
            {
                return _HoldDifficulty;
            }
            set
            {
                _HoldDifficulty = value;
            }
        }

        [Category("Hold")]
        [Description("The cast rank from which the user can attempt the hold check. 0 for a flight without one.")]
        [DefaultValue(0)]
        public int HoldMinimumRank
        {
            get
            {
                return _HoldMinimumRank;
            }
            set
            {
                _HoldMinimumRank = value;
            }
        }

        [Category("Flight")]
        [Description("The fly Speed the spell gives, in feet, such as 15. 0 for a fly Speed equal to the user's land Speed.")]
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

        [Category("Flight")]
        [Description("The least fly Speed, in feet, of a flight at the land Speed, as \"your Speed or 20 feet, whichever is greater\". 0 for none.")]
        [DefaultValue(0)]
        public int MinimumSpeedFeet
        {
            get
            {
                return _MinimumSpeedFeet;
            }
            set
            {
                _MinimumSpeedFeet = value;
            }
        }

        [Category("Flight")]
        [Description("When the spell ends while the creature is still flying, it floats to the ground and takes no damage from the fall, as gentle landing.")]
        [DefaultValue(false)]
        public bool LandsGentlyAtEnd
        {
            get
            {
                return _LandsGentlyAtEnd;
            }
            set
            {
                _LandsGentlyAtEnd = value;
            }
        }

        #endregion
    }
}
