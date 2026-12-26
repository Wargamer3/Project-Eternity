using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character dies at a higher dying value, or recovers from dying more easily.
    public sealed class PassiveDyingEnduranceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Dying Endurance";

        private int _AddedDyingLimit = 0;
        private int _RecoveryDifficultyReduction = 0;

        public PassiveDyingEnduranceEffect()
            : base(Name, false)
        {
        }

        public PassiveDyingEnduranceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AddedDyingLimit = BR.ReadInt32();
            _RecoveryDifficultyReduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AddedDyingLimit);
            BW.Write(_RecoveryDifficultyReduction);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.AddedDyingLimit = Math.Max(Combat.AddedDyingLimit, _AddedDyingLimit);
            Combat.RecoveryDifficultyReduction = Math.Max(Combat.RecoveryDifficultyReduction, _RecoveryDifficultyReduction);
            return "Dies at dying " + FightRoll.GetMaximumDying(Params.BattleContext.Self);
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDyingEnduranceEffect NewEffect = new PassiveDyingEnduranceEffect(Params);
            NewEffect._AddedDyingLimit = _AddedDyingLimit;
            NewEffect._RecoveryDifficultyReduction = _RecoveryDifficultyReduction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveDyingEnduranceEffect CopyEffect = (PassiveDyingEnduranceEffect)Copy;
            _AddedDyingLimit = CopyEffect._AddedDyingLimit;
            _RecoveryDifficultyReduction = CopyEffect._RecoveryDifficultyReduction;
        }

        #region Properties

        [Category("Dying")]
        [Description("How much higher the dying value the character dies at is.")]
        [DefaultValue(0)]
        public int AddedDyingLimit
        {
            get
            {
                return _AddedDyingLimit;
            }

            set
            {
                _AddedDyingLimit = value;
            }
        }

        [Category("Dying")]
        [Description("How much lower the DC of its recovery checks is.")]
        [DefaultValue(0)]
        public int RecoveryDifficultyReduction
        {
            get
            {
                return _RecoveryDifficultyReduction;
            }

            set
            {
                _RecoveryDifficultyReduction = value;
            }
        }

        #endregion
    }
}
