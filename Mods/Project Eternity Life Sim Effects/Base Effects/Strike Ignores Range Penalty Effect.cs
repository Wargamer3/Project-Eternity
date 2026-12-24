using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack takes no penalty up to a range increment beyond the first. Runs at the Before Strike Roll moment.
    public sealed class StrikeIgnoresRangePenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Range Penalty";

        private int _LastIncrement = 2;

        public StrikeIgnoresRangePenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresRangePenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LastIncrement = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LastIncrement);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.LastUnpenalizedIncrement = Math.Max(Roll.LastUnpenalizedIncrement, _LastIncrement);
            return "No penalty up to range increment " + _LastIncrement;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresRangePenaltyEffect NewEffect = new StrikeIgnoresRangePenaltyEffect(Params);
            NewEffect._LastIncrement = _LastIncrement;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeIgnoresRangePenaltyEffect CopyEffect = (StrikeIgnoresRangePenaltyEffect)Copy;
            _LastIncrement = CopyEffect._LastIncrement;
        }

        #region Properties

        [Category("Attack")]
        [Description("The last range increment without a penalty.")]
        [DefaultValue(2)]
        public int LastIncrement
        {
            get
            {
                return _LastIncrement;
            }
            set
            {
                _LastIncrement = value;
            }
        }

        #endregion
    }
}
