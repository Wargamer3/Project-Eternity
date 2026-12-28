using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a burrow Speed as high as its land Speed, or a part of it. The best burrow Speed counts.
    public sealed class PassiveBurrowsAtLandSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Burrows At Land Speed";

        private int _LandSpeedDivisor = 1;

        public PassiveBurrowsAtLandSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveBurrowsAtLandSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LandSpeedDivisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LandSpeedDivisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Burrower = Params.BattleContext.Self;
            int BurrowFeet = PracticeMath.GetOwnLandSpeedFeet(Burrower) / _LandSpeedDivisor;
            Burrower.Combat.BurrowSpeedFeet = Math.Max(Burrower.Combat.BurrowSpeedFeet, BurrowFeet);
            return "Burrows " + BurrowFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBurrowsAtLandSpeedEffect NewEffect = new PassiveBurrowsAtLandSpeedEffect(Params);
            NewEffect._LandSpeedDivisor = _LandSpeedDivisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBurrowsAtLandSpeedEffect CopyEffect = (PassiveBurrowsAtLandSpeedEffect)Copy;
            _LandSpeedDivisor = CopyEffect._LandSpeedDivisor;
        }

        #region Properties

        [Category("Effects")]
        [Description("Its land Speed is divided by this number, as 2 for half of it.")]
        [DefaultValue(1)]
        public int LandSpeedDivisor
        {
            get
            {
                return _LandSpeedDivisor;
            }

            set
            {
                _LandSpeedDivisor = value;
            }
        }

        #endregion
    }
}
