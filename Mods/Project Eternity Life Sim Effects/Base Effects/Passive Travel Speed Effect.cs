using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character travels faster outside a fight. The best of these bonuses counts.
    public sealed class PassiveTravelSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Travel Speed";

        private int _BonusFeet = 10;

        public PassiveTravelSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveTravelSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BonusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BonusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterMovement Movement = Params.BattleContext.Self.Movement;
            Movement.TravelSpeedBonusFeet = Math.Max(Movement.TravelSpeedBonusFeet, _BonusFeet);
            return "Travels at +" + _BonusFeet;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTravelSpeedEffect NewEffect = new PassiveTravelSpeedEffect(Params);
            NewEffect._BonusFeet = _BonusFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTravelSpeedEffect CopyEffect = (PassiveTravelSpeedEffect)Copy;
            _BonusFeet = CopyEffect._BonusFeet;
        }

        #region Properties

        [Category("Travel")]
        [Description("The feet added to its Speed on a journey.")]
        [DefaultValue(10)]
        public int BonusFeet
        {
            get
            {
                return _BonusFeet;
            }

            set
            {
                _BonusFeet = value;
            }
        }

        #endregion
    }
}
