using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the character jump again in the air before landing.
    public sealed class PassiveAirJumpEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Air Jump";

        private int _AirJumps = 1;

        public PassiveAirJumpEffect()
            : base(Name, false)
        {
        }

        public PassiveAirJumpEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AirJumps = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AirJumps);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Movement.AirJumps = Math.Max(TraitOwner.Movement.AirJumps, _AirJumps);

            return "Air jumps +" + _AirJumps;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAirJumpEffect NewEffect = new PassiveAirJumpEffect(Params);

            NewEffect._AirJumps = _AirJumps;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAirJumpEffect CopyEffect = (PassiveAirJumpEffect)Copy;

            _AirJumps = CopyEffect._AirJumps;
        }

        #region Properties

        [Category("Movement")]
        [Description("How many jumps the character can make in the air before landing again.")]
        [DefaultValue(1)]
        public int AirJumps
        {
            get
            {
                return _AirJumps;
            }
            set
            {
                _AirJumps = value;
            }
        }

        #endregion
    }
}
