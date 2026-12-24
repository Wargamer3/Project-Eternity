using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A move that is part of the spell, made without its cost: at the Spell Cast moment, once the spell did what it does or before, at the Spell Sustain moment, each time it
    // is Sustained, and at the start and the end of the turns of its user. Each effect of this kind gives one move, in their order: two of them for a creature that Strides
    // twice. The creature chooses one of the kinds of moves allowed.
    public sealed class SpellMoveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move";
        // The land Speed a creature needs to Step, and how far a Step goes.
        private const int StepSpeedFeet = 10;
        private const int StepFeet = 5;

        private GrantedMoveRules.Moves _Moves = GrantedMoveRules.Moves.Stride;
        private GrantedMoveRules.Movers _Mover = GrantedMoveRules.Movers.SpellUser;
        private bool _ComesBeforeEffects = false;
        private bool _IsNeeded = false;
        private GrantedMoveRules.Distances _Distance = GrantedMoveRules.Distances.Speed;
        private int _DistanceFeet = 0;
        private int _DistanceFeetPerHeighten = 0;
        private int _IgnoredMoveCost = 0;
        private bool _IgnoresHazards = false;
        private bool _CrossesClearBarriers = false;
        private bool _IgnoresSpeedPenalties = false;
        private bool _ProvokesReactions = true;
        private GrantedMoveRules.Crossings _Crossing = GrantedMoveRules.Crossings.Nothing;
        private bool _GivesFlight = false;
        private GrantedMoveRules.Endings _Ending = GrantedMoveRules.Endings.Anywhere;
        private GrantedMoveRules.Destinations _Destination = GrantedMoveRules.Destinations.Chosen;
        private int _PickedDestinations = 0;
        private int _DestinationSpacingFeet = 0;
        private bool _CentersArea = false;
        private bool _CarriesCaughtCreatures = false;

        public SpellMoveEffect()
            : base(Name, false)
        {
        }

        public SpellMoveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Moves = (GrantedMoveRules.Moves)BR.ReadByte();
            _Mover = (GrantedMoveRules.Movers)BR.ReadByte();
            _ComesBeforeEffects = BR.ReadBoolean();
            _IsNeeded = BR.ReadBoolean();
            _Distance = (GrantedMoveRules.Distances)BR.ReadByte();
            _DistanceFeet = BR.ReadInt32();
            _DistanceFeetPerHeighten = BR.ReadInt32();
            _IgnoredMoveCost = BR.ReadInt32();
            _IgnoresHazards = BR.ReadBoolean();
            _CrossesClearBarriers = BR.ReadBoolean();
            _IgnoresSpeedPenalties = BR.ReadBoolean();
            _ProvokesReactions = BR.ReadBoolean();
            _Crossing = (GrantedMoveRules.Crossings)BR.ReadByte();
            _GivesFlight = BR.ReadBoolean();
            _Ending = (GrantedMoveRules.Endings)BR.ReadByte();
            _Destination = (GrantedMoveRules.Destinations)BR.ReadByte();
            _PickedDestinations = BR.ReadInt32();
            _DestinationSpacingFeet = BR.ReadInt32();
            _CentersArea = BR.ReadBoolean();
            _CarriesCaughtCreatures = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Moves);
            BW.Write((byte)_Mover);
            BW.Write(_ComesBeforeEffects);
            BW.Write(_IsNeeded);
            BW.Write((byte)_Distance);
            BW.Write(_DistanceFeet);
            BW.Write(_DistanceFeetPerHeighten);
            BW.Write(_IgnoredMoveCost);
            BW.Write(_IgnoresHazards);
            BW.Write(_CrossesClearBarriers);
            BW.Write(_IgnoresSpeedPenalties);
            BW.Write(_ProvokesReactions);
            BW.Write((byte)_Crossing);
            BW.Write(_GivesFlight);
            BW.Write((byte)_Ending);
            BW.Write((byte)_Destination);
            BW.Write(_PickedDestinations);
            BW.Write(_DestinationSpacingFeet);
            BW.Write(_CentersArea);
            BW.Write(_CarriesCaughtCreatures);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            GrantedMoveRules MoveRules = new GrantedMoveRules();
            MoveRules.AllowedMoves = _Moves;
            MoveRules.Mover = _Mover;
            MoveRules.ComesBeforeEffects = _ComesBeforeEffects;
            MoveRules.IsNeeded = _IsNeeded;
            MoveRules.Distance = _Distance;
            MoveRules.DistanceFeet = _DistanceFeet + _DistanceFeetPerHeighten * SpellCastContext.HeightenSteps;
            MoveRules.IgnoredMoveCost = _IgnoredMoveCost;
            MoveRules.IgnoresHazards = _IgnoresHazards;
            MoveRules.CrossesClearBarriers = _CrossesClearBarriers;
            MoveRules.IgnoresSpeedPenalties = _IgnoresSpeedPenalties;
            MoveRules.ProvokesReactions = _ProvokesReactions;
            MoveRules.Crossing = _Crossing;
            MoveRules.GivesFlight = _GivesFlight;
            MoveRules.Ending = _Ending;
            MoveRules.Destination = _Destination;
            MoveRules.PickedDestinations = _PickedDestinations;
            MoveRules.DestinationSpacingFeet = _DestinationSpacingFeet;
            MoveRules.CentersArea = _CentersArea;
            MoveRules.CarriesCaughtCreatures = _CarriesCaughtCreatures;
            MoveRules.Step = new StepDistance(StepSpeedFeet, StepFeet);
            MoveRules.Leap = new JumpRules(EncounterJumpEffect.Jumps.Leap);
            if (_Distance == GrantedMoveRules.Distances.Feet)
            {
                MoveRules.Leap = new FixedLeap(MoveRules.DistanceFeet);
            }

            SpellCastContext.ListGrantedMove.Add(MoveRules);
            return "Move";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveEffect NewEffect = new SpellMoveEffect(Params);
            NewEffect._Moves = _Moves;
            NewEffect._Mover = _Mover;
            NewEffect._ComesBeforeEffects = _ComesBeforeEffects;
            NewEffect._IsNeeded = _IsNeeded;
            NewEffect._Distance = _Distance;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._DistanceFeetPerHeighten = _DistanceFeetPerHeighten;
            NewEffect._IgnoredMoveCost = _IgnoredMoveCost;
            NewEffect._IgnoresHazards = _IgnoresHazards;
            NewEffect._CrossesClearBarriers = _CrossesClearBarriers;
            NewEffect._IgnoresSpeedPenalties = _IgnoresSpeedPenalties;
            NewEffect._ProvokesReactions = _ProvokesReactions;
            NewEffect._Crossing = _Crossing;
            NewEffect._GivesFlight = _GivesFlight;
            NewEffect._Ending = _Ending;
            NewEffect._Destination = _Destination;
            NewEffect._PickedDestinations = _PickedDestinations;
            NewEffect._DestinationSpacingFeet = _DestinationSpacingFeet;
            NewEffect._CentersArea = _CentersArea;
            NewEffect._CarriesCaughtCreatures = _CarriesCaughtCreatures;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveEffect CopyEffect = (SpellMoveEffect)Copy;
            _Moves = CopyEffect._Moves;
            _Mover = CopyEffect._Mover;
            _ComesBeforeEffects = CopyEffect._ComesBeforeEffects;
            _IsNeeded = CopyEffect._IsNeeded;
            _Distance = CopyEffect._Distance;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _DistanceFeetPerHeighten = CopyEffect._DistanceFeetPerHeighten;
            _IgnoredMoveCost = CopyEffect._IgnoredMoveCost;
            _IgnoresHazards = CopyEffect._IgnoresHazards;
            _CrossesClearBarriers = CopyEffect._CrossesClearBarriers;
            _IgnoresSpeedPenalties = CopyEffect._IgnoresSpeedPenalties;
            _ProvokesReactions = CopyEffect._ProvokesReactions;
            _Crossing = CopyEffect._Crossing;
            _GivesFlight = CopyEffect._GivesFlight;
            _Ending = CopyEffect._Ending;
            _Destination = CopyEffect._Destination;
            _PickedDestinations = CopyEffect._PickedDestinations;
            _DestinationSpacingFeet = CopyEffect._DestinationSpacingFeet;
            _CentersArea = CopyEffect._CentersArea;
            _CarriesCaughtCreatures = CopyEffect._CarriesCaughtCreatures;
        }

        #region Properties

        [Category("Move")]
        [Description("The kinds of moves the creature chooses from: Stride, Step, Leap, Fly, Stand, Teleport, Travel for a move along the ground that is not a Stride, as riding a wave, or Carry for one that is lifted over what is in the way and set down, as by a wind.")]
        [DefaultValue(GrantedMoveRules.Moves.Stride)]
        public GrantedMoveRules.Moves Moves
        {
            get
            {
                return _Moves;
            }
            set
            {
                _Moves = value;
            }
        }

        [Category("Move")]
        [Description("Who moves: the spell user, or each creature the spell affects.")]
        [DefaultValue(GrantedMoveRules.Movers.SpellUser)]
        public GrantedMoveRules.Movers Mover
        {
            get
            {
                return _Mover;
            }
            set
            {
                _Mover = value;
            }
        }

        [Category("Move")]
        [Description("True when the move comes before what the spell does, as a Stride through a creature the spell then acts on. Not used when the spell is Sustained.")]
        [DefaultValue(false)]
        public bool ComesBeforeEffects
        {
            get
            {
                return _ComesBeforeEffects;
            }
            set
            {
                _ComesBeforeEffects = value;
            }
        }

        [Category("Move")]
        [Description("True when the spell is lost without the move, or when it does not end where it must. After the effects, a spell that lasts ends.")]
        [DefaultValue(false)]
        public bool IsNeeded
        {
            get
            {
                return _IsNeeded;
            }
            set
            {
                _IsNeeded = value;
            }
        }

        [Category("Distance")]
        [Description("How far the move goes: the Speed of the creature, half of it, twice, a number of feet, which is that of a Leap too, or what its previous move for the spell left of its distance. A Step is 5 feet.")]
        [DefaultValue(GrantedMoveRules.Distances.Speed)]
        public GrantedMoveRules.Distances Distance
        {
            get
            {
                return _Distance;
            }
            set
            {
                _Distance = value;
            }
        }

        [Category("Distance")]
        [Description("The number of feet, for a distance in feet.")]
        [DefaultValue(0)]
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

        [Category("Distance")]
        [Description("Feet added for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int DistanceFeetPerHeighten
        {
            get
            {
                return _DistanceFeetPerHeighten;
            }
            set
            {
                _DistanceFeetPerHeighten = value;
            }
        }

        [Category("Ground")]
        [Description("The extra feet per foot that difficult terrain does not cost the move: 1 for difficult terrain, 2 for greater difficult terrain too. A flight then climbs at no extra cost.")]
        [DefaultValue(0)]
        public int IgnoredMoveCost
        {
            get
            {
                return _IgnoredMoveCost;
            }
            set
            {
                _IgnoredMoveCost = value;
            }
        }

        [Category("Ground")]
        [Description("True when the squares that harm whoever moves into them, as spikes, do not act on the creature.")]
        [DefaultValue(false)]
        public bool IgnoresHazards
        {
            get
            {
                return _IgnoresHazards;
            }
            set
            {
                _IgnoresHazards = value;
            }
        }

        [Category("Ground")]
        [Description("True when the creature goes through the barriers of spells it can see through.")]
        [DefaultValue(false)]
        public bool CrossesClearBarriers
        {
            get
            {
                return _CrossesClearBarriers;
            }
            set
            {
                _CrossesClearBarriers = value;
            }
        }

        [Category("Distance")]
        [Description("True when the circumstance and status penalties to Speed do not count for the move.")]
        [DefaultValue(false)]
        public bool IgnoresSpeedPenalties
        {
            get
            {
                return _IgnoresSpeedPenalties;
            }
            set
            {
                _IgnoresSpeedPenalties = value;
            }
        }

        [Category("Creatures")]
        [Description("False when no creature reacts to the move.")]
        [DefaultValue(true)]
        public bool ProvokesReactions
        {
            get
            {
                return _ProvokesReactions;
            }
            set
            {
                _ProvokesReactions = value;
            }
        }

        [Category("Creatures")]
        [Description("The creatures the move can pass through: none, one enemy or every creature. Before the effects, one enemy is the target of what the spell does.")]
        [DefaultValue(GrantedMoveRules.Crossings.Nothing)]
        public GrantedMoveRules.Crossings Crossing
        {
            get
            {
                return _Crossing;
            }
            set
            {
                _Crossing = value;
            }
        }

        [Category("Move")]
        [Description("True when a creature that cannot fly can for this move, at its Speed. It falls once the spell is over.")]
        [DefaultValue(false)]
        public bool GivesFlight
        {
            get
            {
                return _GivesFlight;
            }
            set
            {
                _GivesFlight = value;
            }
        }

        [Category("Destination")]
        [Description("Where the move must end: anywhere, next to an enemy, next to the target of the spell, where an enemy is within the melee reach of the creature, on the ground, somewhere safe on a way no nearer to an enemy, or in the direction the creature that triggered the reaction moved.")]
        [DefaultValue(GrantedMoveRules.Endings.Anywhere)]
        public GrantedMoveRules.Endings Ending
        {
            get
            {
                return _Ending;
            }
            set
            {
                _Ending = value;
            }
        }

        [Category("Destination")]
        [Description("Where the move goes. Chosen by the creature. Drawn from the spaces it picks. KeptForLater: it picks spaces but does not move yet. KeptSpace: the next of these, then the space it left first. EndOfArea: the end of the line of the spell. StraightUp and RandomDirection.")]
        [DefaultValue(GrantedMoveRules.Destinations.Chosen)]
        public GrantedMoveRules.Destinations Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

        [Category("Destination")]
        [Description("How many spaces the creature picks, for Drawn and KeptForLater.")]
        [DefaultValue(0)]
        public int PickedDestinations
        {
            get
            {
                return _PickedDestinations;
            }
            set
            {
                _PickedDestinations = value;
            }
        }

        [Category("Destination")]
        [Description("How far apart these spaces are, in feet.")]
        [DefaultValue(0)]
        public int DestinationSpacingFeet
        {
            get
            {
                return _DestinationSpacingFeet;
            }
            set
            {
                _DestinationSpacingFeet = value;
            }
        }

        [Category("Area")]
        [Description("True when the area of the spell is around where the move ends, as a splash, instead of around the spell user. For a move before the effects.")]
        [DefaultValue(false)]
        public bool CentersArea
        {
            get
            {
                return _CentersArea;
            }
            set
            {
                _CentersArea = value;
            }
        }

        [Category("Area")]
        [Description("True when the creatures that failed their save against the spell are carried along, keeping their places around the creature that moves.")]
        [DefaultValue(false)]
        public bool CarriesCaughtCreatures
        {
            get
            {
                return _CarriesCaughtCreatures;
            }
            set
            {
                _CarriesCaughtCreatures = value;
            }
        }

        #endregion
    }
}
