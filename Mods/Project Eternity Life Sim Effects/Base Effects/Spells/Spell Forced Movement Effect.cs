using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell pushes or pulls the creature it affects, by the degree of its save or of the spell attack: away from the spell user or the origin of the area,
    // toward them, or along a line or cone. The creature moves in steps of 5 feet and stops at the first creature or solid in its way; a condition with the When
    // MoveStopped follows a movement cut short, MoveStoppedBySolid one a solid cut short.
    public sealed class SpellForcedMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Forced Movement";

        private string _When = "Failure";
        private SpellForcedMovement.Directions _Direction = SpellForcedMovement.Directions.AwayFromSpellUser;
        private int _DistanceFeet = 5;
        private bool _DistanceChosen = false;

        public SpellForcedMovementEffect()
            : base(Name, false)
        {
        }

        public SpellForcedMovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Direction = (SpellForcedMovement.Directions)BR.ReadByte();
            _DistanceFeet = BR.ReadInt32();
            _DistanceChosen = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write((byte)_Direction);
            BW.Write(_DistanceFeet);
            BW.Write(_DistanceChosen);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListForcedMovement.Add(new SpellForcedMovement(_When, _Direction, _DistanceFeet, _DistanceChosen));
            return "Forced movement";
        }

        protected override BaseEffect DoCopy()
        {
            SpellForcedMovementEffect NewEffect = new SpellForcedMovementEffect(Params);
            NewEffect._When = _When;
            NewEffect._Direction = _Direction;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._DistanceChosen = _DistanceChosen;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellForcedMovementEffect CopyEffect = (SpellForcedMovementEffect)Copy;
            _When = CopyEffect._When;
            _Direction = CopyEffect._Direction;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _DistanceChosen = CopyEffect._DistanceChosen;
        }

        #region Properties

        [Category("Forced Movement")]
        [Description("For a save, the target's degree that moves it: Critical, Success, FailureOnly, Failure (failure or critical failure) or CriticalFailure. For a spell attack: Hit or Critical. Always moves it whatever the degree.")]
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

        [Category("Forced Movement")]
        [Description("Which way the creature moves: away from or toward the spell user or the origin of the area, or along a line or cone. A pull stops before it passes the spell user or the origin. The spell user can also choose the direction, or a free space the creature teleports to.")]
        [DefaultValue(SpellForcedMovement.Directions.AwayFromSpellUser)]
        public SpellForcedMovement.Directions Direction
        {
            get
            {
                return _Direction;
            }
            set
            {
                _Direction = value;
            }
        }

        [Category("Forced Movement")]
        [Description("How far the creature moves, in feet, by steps of 5 feet.")]
        [DefaultValue(5)]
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

        [Category("Forced Movement")]
        [Description("True when the spell user chooses how far, up to the distance, as \"you can push it up to 10 feet\". A player chooses on their turn; the AI moves the creature the whole distance.")]
        [DefaultValue(false)]
        public bool DistanceChosen
        {
            get
            {
                return _DistanceChosen;
            }
            set
            {
                _DistanceChosen = value;
            }
        }

        #endregion
    }
}
