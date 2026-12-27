using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The feet of the character are fins: it swims at its land Speed, and moves slowly on land.
    public sealed class PassiveFinsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Fins";

        private int _LandSpeedFeet = 5;

        public PassiveFinsEffect()
            : base(Name, false)
        {
        }

        public PassiveFinsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LandSpeedFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LandSpeedFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.SwimSpeedFeet = Math.Max(Combat.SwimSpeedFeet, PracticeMath.GetOwnLandSpeedFeet(Params.BattleContext.Self));
            Combat.FinnedLandSpeedFeet = _LandSpeedFeet;
            return "Fins";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFinsEffect NewEffect = new PassiveFinsEffect(Params);
            NewEffect._LandSpeedFeet = _LandSpeedFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFinsEffect CopyEffect = (PassiveFinsEffect)Copy;
            _LandSpeedFeet = CopyEffect._LandSpeedFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("Its Speed on land.")]
        [DefaultValue(5)]
        public int LandSpeedFeet
        {
            get
            {
                return _LandSpeedFeet;
            }

            set
            {
                _LandSpeedFeet = value;
            }
        }

        #endregion
    }
}
