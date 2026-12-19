using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The first Strike of each turn of the character cannot roll under the minimum roll.
    public sealed class PassiveFirstStrikeFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive First Strike Fortune";

        private byte _MinimumRoll;

        public PassiveFirstStrikeFortuneEffect()
            : base(Name, false)
        {
        }

        public PassiveFirstStrikeFortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRoll = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumRoll);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.FirstStrikeFortuneFloor = Math.Max(TraitOwner.Combat.FirstStrikeFortuneFloor, Math.Min(20, Convert.ToInt32(_MinimumRoll)));

            return "First Strike of the turn rolls at least " + _MinimumRoll;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFirstStrikeFortuneEffect NewEffect = new PassiveFirstStrikeFortuneEffect(Params);

            NewEffect._MinimumRoll = _MinimumRoll;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFirstStrikeFortuneEffect CopyEffect = (PassiveFirstStrikeFortuneEffect)Copy;

            _MinimumRoll = CopyEffect._MinimumRoll;
        }

        #region Properties

        [Category("Strike")]
        [Description("Lowest natural roll for the first Strike of the turn when this effect is enabled.")]
        [DefaultValue(typeof(byte), "0")]
        public byte MinimumRoll
        {
            get
            {
                return _MinimumRoll;
            }

            set
            {
                _MinimumRoll = value;
            }
        }

        #endregion
    }
}
