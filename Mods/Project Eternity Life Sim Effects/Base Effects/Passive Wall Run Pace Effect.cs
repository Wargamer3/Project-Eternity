using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the character run along walls faster.
    public sealed class PassiveWallRunPaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Wall Run Pace";

        private float _Pace = 1.35f;

        public PassiveWallRunPaceEffect()
            : base(Name, false)
        {
        }

        public PassiveWallRunPaceEffect(LifeSimCharacterParams Params)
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
            TraitOwner.Movement.WallRunPace = Math.Max(TraitOwner.Movement.WallRunPace, _Pace);

            return "Wall run x" + _Pace;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWallRunPaceEffect NewEffect = new PassiveWallRunPaceEffect(Params);

            NewEffect._Pace = _Pace;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWallRunPaceEffect CopyEffect = (PassiveWallRunPaceEffect)Copy;

            _Pace = CopyEffect._Pace;
        }

        #region Properties

        [Category("Movement")]
        [Description("How many times faster than normal the character runs along walls.")]
        [DefaultValue(1.35f)]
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
