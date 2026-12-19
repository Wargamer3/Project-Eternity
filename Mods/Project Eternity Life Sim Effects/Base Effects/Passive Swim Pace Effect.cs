using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the character swim faster.
    public sealed class PassiveSwimPaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Swim Pace";

        private float _Pace = 1.6f;

        public PassiveSwimPaceEffect()
            : base(Name, false)
        {
        }

        public PassiveSwimPaceEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Movement.SwimPace = Math.Max(TraitOwner.Movement.SwimPace, _Pace);

            return "Swim x" + _Pace;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSwimPaceEffect NewEffect = new PassiveSwimPaceEffect(Params);

            NewEffect._Pace = _Pace;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSwimPaceEffect CopyEffect = (PassiveSwimPaceEffect)Copy;

            _Pace = CopyEffect._Pace;
        }

        #region Properties

        [Category("Movement")]
        [Description("How many times faster than normal the character swims.")]
        [DefaultValue(1.6f)]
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
