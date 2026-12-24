using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hit moves the target in a direction the attacker chooses. It stops at the first creature or solid in its way. Runs at the After Strike Hit moment.
    public sealed class StrikeChosenMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Chosen Movement";

        private int _DistanceFeet = 5;
        private bool _MovesUpToDistance = false;
        private bool _CannotMoveAway = false;

        public StrikeChosenMovementEffect()
            : base(Name, false)
        {
        }

        public StrikeChosenMovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
            _MovesUpToDistance = BR.ReadBoolean();
            _CannotMoveAway = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
            BW.Write(_MovesUpToDistance);
            BW.Write(_CannotMoveAway);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0 && Params.BattleContext.Self.Combat.CombatEncounter != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            SpellMovementStopRule StopRule = new SpellMovementStopRule(Attacker, new StrikeRoll());
            Params.BattleContext.Fight.StartSequence(new EncounterChosenMovement(Attacker.Combat.CombatEncounter, Attacker, Target, _DistanceFeet, _MovesUpToDistance, _CannotMoveAway, StopRule),
                Attacker);

            return "Moved " + _DistanceFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeChosenMovementEffect NewEffect = new StrikeChosenMovementEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._MovesUpToDistance = _MovesUpToDistance;
            NewEffect._CannotMoveAway = _CannotMoveAway;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeChosenMovementEffect CopyEffect = (StrikeChosenMovementEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
            _MovesUpToDistance = CopyEffect._MovesUpToDistance;
            _CannotMoveAway = CopyEffect._CannotMoveAway;
        }

        #region Properties

        [Category("Movement")]
        [Description("How far the target is moved, in feet.")]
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

        [Category("Movement")]
        [Description("The attacker can also move it less far.")]
        [DefaultValue(false)]
        public bool MovesUpToDistance
        {
            get
            {
                return _MovesUpToDistance;
            }
            set
            {
                _MovesUpToDistance = value;
            }
        }

        [Category("Movement")]
        [Description("The attacker can move the target toward it or around it, not away from it.")]
        [DefaultValue(false)]
        public bool CannotMoveAway
        {
            get
            {
                return _CannotMoveAway;
            }
            set
            {
                _CannotMoveAway = value;
            }
        }

        #endregion
    }
}
