using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a fly Speed of its own, as with wings: in a fight, it can Fly without any spell. It falls when it ends its turn in the air without a Fly action.
    // Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveFlySpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Fly Speed";

        private int _Feet = 25;
        private bool _UsesLandSpeed = false;

        public PassiveFlySpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveFlySpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _UsesLandSpeed = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_UsesLandSpeed);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.OwnFlySpeedFeet = Math.Max(Combat.OwnFlySpeedFeet, _Feet);
            Combat.FliesAtLandSpeed = Combat.FliesAtLandSpeed || _UsesLandSpeed;
            return "Flies " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFlySpeedEffect NewEffect = new PassiveFlySpeedEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._UsesLandSpeed = _UsesLandSpeed;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFlySpeedEffect CopyEffect = (PassiveFlySpeedEffect)Copy;
            _Feet = CopyEffect._Feet;
            _UsesLandSpeed = CopyEffect._UsesLandSpeed;
        }

        #region Properties

        [Category("Fly Speed")]
        [Description("The fly Speed in feet.")]
        [DefaultValue(25)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        [Category("Fly Speed")]
        [Description("True to fly at its land Speed when that is higher.")]
        [DefaultValue(false)]
        public bool UsesLandSpeed
        {
            get
            {
                return _UsesLandSpeed;
            }

            set
            {
                _UsesLandSpeed = value;
            }
        }

        #endregion
    }
}
