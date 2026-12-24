using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hit knocks the target away from the attacker. It stops at the first creature or solid in its way. Runs at the After Strike Hit moment.
    public sealed class StrikePushEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Push";

        private int _DistanceFeet = 5;
        private bool _ChoosesDistance = false;

        public StrikePushEffect()
            : base(Name, false)
        {
        }

        public StrikePushEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
            _ChoosesDistance = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
            BW.Write(_ChoosesDistance);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0 && Params.BattleContext.Self.Combat.CombatEncounter != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Vector3 Away = CombatFrame.PositionSeenBy(Attacker, Target) - Attacker.Position;
            SpellMovementStopRule StopRule = new SpellMovementStopRule(Attacker, new StrikeRoll());
            Attacker.Combat.CombatEncounter.ForceCombatantMovement(Attacker, Target, Away, _DistanceFeet / 5, _ChoosesDistance, StopRule);

            return "Knocked away " + _DistanceFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            StrikePushEffect NewEffect = new StrikePushEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._ChoosesDistance = _ChoosesDistance;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikePushEffect CopyEffect = (StrikePushEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
            _ChoosesDistance = CopyEffect._ChoosesDistance;
        }

        #region Properties

        [Category("Movement")]
        [Description("How far the target is knocked away, in feet.")]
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
        [Description("A player taking its turn chooses how far, up to the distance.")]
        [DefaultValue(false)]
        public bool ChoosesDistance
        {
            get
            {
                return _ChoosesDistance;
            }
            set
            {
                _ChoosesDistance = value;
            }
        }

        #endregion
    }
}
