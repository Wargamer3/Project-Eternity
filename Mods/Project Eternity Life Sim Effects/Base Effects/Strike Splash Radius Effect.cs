using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The splash damage of the Strike, if it has any, reaches farther. Runs at the After Strike Hit moment.
    public sealed class StrikeSplashRadiusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Splash Radius";

        private int _RadiusFeet = 10;

        public StrikeSplashRadiusEffect()
            : base(Name, false)
        {
        }

        public StrikeSplashRadiusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RadiusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RadiusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.SplashRadiusFeet = Math.Max(Roll.SplashRadiusFeet, _RadiusFeet);

            return "Splash within " + Roll.SplashRadiusFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeSplashRadiusEffect NewEffect = new StrikeSplashRadiusEffect(Params);

            NewEffect._RadiusFeet = _RadiusFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeSplashRadiusEffect CopyEffect = (StrikeSplashRadiusEffect)Copy;

            _RadiusFeet = CopyEffect._RadiusFeet;
        }

        #region Properties

        [Category("Damage")]
        [Description("Radius of the splash damage, in feet.")]
        [DefaultValue(10)]
        public int RadiusFeet
        {
            get
            {
                return _RadiusFeet;
            }
            set
            {
                _RadiusFeet = value;
            }
        }

        #endregion
    }
}
