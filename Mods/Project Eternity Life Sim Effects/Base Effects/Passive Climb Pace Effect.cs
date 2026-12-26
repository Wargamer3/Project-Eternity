using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character climbs walls, ropes and ladders faster.
    public sealed class PassiveClimbPaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Climb Pace";

        private float _Pace = 2f;

        public PassiveClimbPaceEffect()
            : base(Name, false)
        {
        }

        public PassiveClimbPaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Pace = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Pace);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Climber = Params.BattleContext.Self;
            Climber.Movement.ClimbPace = Math.Max(Climber.Movement.ClimbPace, _Pace);
            return "Climbs x" + _Pace;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveClimbPaceEffect NewEffect = new PassiveClimbPaceEffect(Params);
            NewEffect._Pace = _Pace;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveClimbPaceEffect CopyEffect = (PassiveClimbPaceEffect)Copy;
            _Pace = CopyEffect._Pace;
        }

        #region Properties

        [Category("Climb")]
        [Description("How many times the usual pace it climbs. The best one counts.")]
        [DefaultValue(2f)]
        public float Pace
        {
            get
            {
                return _Pace;
            }

            set
            {
                _Pace = value;
            }
        }

        #endregion
    }
}
