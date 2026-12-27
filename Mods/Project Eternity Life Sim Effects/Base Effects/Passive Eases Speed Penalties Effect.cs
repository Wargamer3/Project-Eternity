using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What slows the character slows it less, as one used to march in heavy armor. Only one of its penalties is reduced. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveEasesSpeedPenaltiesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Eases Speed Penalties";

        private bool _IgnoresArmor = true;
        private int _ReliefFeet = 5;

        public PassiveEasesSpeedPenaltiesEffect()
            : base(Name, false)
        {
        }

        public PassiveEasesSpeedPenaltiesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IgnoresArmor = BR.ReadBoolean();
            _ReliefFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IgnoresArmor);
            BW.Write(_ReliefFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.IgnoresArmorSpeedPenalty = Combat.IgnoresArmorSpeedPenalty || _IgnoresArmor;
            Combat.SpeedPenaltyReliefFeet = Math.Max(Combat.SpeedPenaltyReliefFeet, _ReliefFeet);
            return "Eases its Speed penalties";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveEasesSpeedPenaltiesEffect NewEffect = new PassiveEasesSpeedPenaltiesEffect(Params);
            NewEffect._IgnoresArmor = _IgnoresArmor;
            NewEffect._ReliefFeet = _ReliefFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveEasesSpeedPenaltiesEffect CopyEffect = (PassiveEasesSpeedPenaltiesEffect)Copy;
            _IgnoresArmor = CopyEffect._IgnoresArmor;
            _ReliefFeet = CopyEffect._ReliefFeet;
        }

        #region Properties

        [Category("Speed")]
        [Description("True when its armor doesn't slow it.")]
        [DefaultValue(true)]
        public bool IgnoresArmor
        {
            get
            {
                return _IgnoresArmor;
            }

            set
            {
                _IgnoresArmor = value;
            }
        }

        [Category("Speed")]
        [Description("How many feet one of its other penalties loses.")]
        [DefaultValue(5)]
        public int ReliefFeet
        {
            get
            {
                return _ReliefFeet;
            }

            set
            {
                _ReliefFeet = value;
            }
        }

        #endregion
    }
}
