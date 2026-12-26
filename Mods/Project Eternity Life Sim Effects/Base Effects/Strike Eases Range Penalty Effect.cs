using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The penalty of the ranged Strike beyond the first range increment of the weapon is lower.
    public sealed class StrikeEasesRangePenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Eases Range Penalty";

        private int _Amount = 1;

        public StrikeEasesRangePenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeEasesRangePenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.RangePenaltyReduction = Math.Max(Roll.RangePenaltyReduction, _Amount);
            return "Range penalty -" + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeEasesRangePenaltyEffect NewEffect = new StrikeEasesRangePenaltyEffect(Params);
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeEasesRangePenaltyEffect CopyEffect = (StrikeEasesRangePenaltyEffect)Copy;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Strike")]
        [Description("How much lower the penalty is, down to nothing.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
