using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The High Jumps and the Long Jumps of the character are easier, and its successful Long Jumps go farther. The best amounts are kept. Runs at the Refresh Passive Bonuses
    // moment.
    public sealed class PassiveJumpCheckBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Jump Check Bonus";

        private int _DifficultyReduction = 10;
        private int _LongJumpFeet = 0;

        public PassiveJumpCheckBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveJumpCheckBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DifficultyReduction = BR.ReadInt32();
            _LongJumpFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DifficultyReduction);
            BW.Write(_LongJumpFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat JumperCombat = Params.BattleContext.Self.Combat;
            JumperCombat.JumpDifficultyReduction = Math.Max(JumperCombat.JumpDifficultyReduction, _DifficultyReduction);
            JumperCombat.LongJumpBonusFeet = Math.Max(JumperCombat.LongJumpBonusFeet, _LongJumpFeet);
            return "Easier jumps";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveJumpCheckBonusEffect NewEffect = new PassiveJumpCheckBonusEffect(Params);
            NewEffect._DifficultyReduction = _DifficultyReduction;
            NewEffect._LongJumpFeet = _LongJumpFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveJumpCheckBonusEffect CopyEffect = (PassiveJumpCheckBonusEffect)Copy;
            _DifficultyReduction = CopyEffect._DifficultyReduction;
            _LongJumpFeet = CopyEffect._LongJumpFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("How much lower the difficulty of both jumps is.")]
        [DefaultValue(10)]
        public int DifficultyReduction
        {
            get
            {
                return _DifficultyReduction;
            }
            set
            {
                _DifficultyReduction = value;
            }
        }

        [Category("Movement")]
        [Description("Feet added to a successful Long Jump.")]
        [DefaultValue(0)]
        public int LongJumpFeet
        {
            get
            {
                return _LongJumpFeet;
            }
            set
            {
                _LongJumpFeet = value;
            }
        }

        #endregion
    }
}
