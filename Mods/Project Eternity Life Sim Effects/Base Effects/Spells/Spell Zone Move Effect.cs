using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user moves the spell's zone each time it Sustains the spell, as a rolling orb. The Spell Zone Moved moment runs for the creatures it moved over, or
    // those it stops on. Added at the Spell Cast moment, after the Spell Zone effect.
    public sealed class SpellZoneMoveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Move";

        private int _DistanceFeet = 10;
        private bool _MovesOnCast = false;
        private bool _ActsAlongTheWay = true;
        private bool _StaysInRange = false;
        private string _CarriedCondition = "";

        public SpellZoneMoveEffect()
            : base(Name, false)
        {
        }

        public SpellZoneMoveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
            _MovesOnCast = BR.ReadBoolean();
            _ActsAlongTheWay = BR.ReadBoolean();
            _StaysInRange = BR.ReadBoolean();
            _CarriedCondition = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
            BW.Write(_MovesOnCast);
            BW.Write(_ActsAlongTheWay);
            BW.Write(_StaysInRange);
            BW.Write(_CarriedCondition);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellSustainRules Rules = Params.SpellCastContext.LastingSpell.SustainRules;
            Rules.ZoneMoveFeet = _DistanceFeet;
            Rules.MovesOnCast = _MovesOnCast;
            Rules.ActsAlongTheWay = _ActsAlongTheWay;
            Rules.StaysInRange = _StaysInRange;
            Rules.CarriedCondition = _CarriedCondition;

            return "Moving zone";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneMoveEffect NewEffect = new SpellZoneMoveEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._MovesOnCast = _MovesOnCast;
            NewEffect._ActsAlongTheWay = _ActsAlongTheWay;
            NewEffect._StaysInRange = _StaysInRange;
            NewEffect._CarriedCondition = _CarriedCondition;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneMoveEffect CopyEffect = (SpellZoneMoveEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
            _MovesOnCast = CopyEffect._MovesOnCast;
            _ActsAlongTheWay = CopyEffect._ActsAlongTheWay;
            _StaysInRange = CopyEffect._StaysInRange;
            _CarriedCondition = CopyEffect._CarriedCondition;
        }

        #region Properties

        [Category("Move")]
        [Description("How far the zone moves, in feet.")]
        [DefaultValue(10)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Move")]
        [Description("True when the zone moves as the spell is cast too.")]
        [DefaultValue(false)]
        public bool MovesOnCast
        {
            get
            {
                return _MovesOnCast;
            }
            set
            {
                _MovesOnCast = value;
            }
        }

        [Category("Move")]
        [Description("True when the move acts on every creature the zone passes over, false for only those where it stops.")]
        [DefaultValue(true)]
        public bool ActsAlongTheWay
        {
            get
            {
                return _ActsAlongTheWay;
            }
            set
            {
                _ActsAlongTheWay = value;
            }
        }

        [Category("Move")]
        [Description("True when the zone can't move past the spell's range.")]
        [DefaultValue(false)]
        public bool StaysInRange
        {
            get
            {
                return _StaysInRange;
            }
            set
            {
                _StaysInRange = value;
            }
        }

        [Category("Move")]
        [Description("The creatures in the zone with this condition from the spell move with it. Empty for none.")]
        [DefaultValue("")]
        public string CarriedCondition
        {
            get
            {
                return _CarriedCondition;
            }
            set
            {
                _CarriedCondition = value;
            }
        }

        #endregion
    }
}
