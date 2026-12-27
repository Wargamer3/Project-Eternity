using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a burrow Speed: how far its moves under the ground go (Life Sim Spell Move Can Burrow). Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveBurrowSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Burrow Speed";

        private int _Feet = 15;

        public PassiveBurrowSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveBurrowSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.BurrowSpeedFeet = Math.Max(Combat.BurrowSpeedFeet, _Feet);
            return "Burrows " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBurrowSpeedEffect NewEffect = new PassiveBurrowSpeedEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBurrowSpeedEffect CopyEffect = (PassiveBurrowSpeedEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Burrow Speed")]
        [Description("The burrow Speed in feet.")]
        [DefaultValue(15)]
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

        #endregion
    }
}
