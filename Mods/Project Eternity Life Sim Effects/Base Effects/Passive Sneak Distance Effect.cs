using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Sneaks farther than half its Speed, up to its Speed.
    public sealed class PassiveSneakDistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Sneak Distance";

        private int _Feet = 5;

        public PassiveSneakDistanceEffect()
            : base(Name, false)
        {
        }

        public PassiveSneakDistanceEffect(LifeSimCharacterParams Params)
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
            Combat.SneakBonusFeet = Math.Max(Combat.SneakBonusFeet, _Feet);
            return "Sneaks " + _Feet + " feet farther";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSneakDistanceEffect NewEffect = new PassiveSneakDistanceEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSneakDistanceEffect CopyEffect = (PassiveSneakDistanceEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Sneak")]
        [Description("How many feet farther.")]
        [DefaultValue(5)]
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
