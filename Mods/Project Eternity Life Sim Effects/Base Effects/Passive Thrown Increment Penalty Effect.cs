using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The penalty of the character for each range increment a thrown weapon flies beyond the first is lower. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveThrownIncrementPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Thrown Increment Penalty";

        private int _Penalty = 1;

        public PassiveThrownIncrementPenaltyEffect()
            : base(Name, false)
        {
        }

        public PassiveThrownIncrementPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Penalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Penalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            OwnCombat.ThrownIncrementPenalty = Math.Min(OwnCombat.ThrownIncrementPenalty, _Penalty);
            return "Throw penalty " + _Penalty;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveThrownIncrementPenaltyEffect NewEffect = new PassiveThrownIncrementPenaltyEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveThrownIncrementPenaltyEffect CopyEffect = (PassiveThrownIncrementPenaltyEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Throw")]
        [Description("The penalty for each increment beyond the first, instead of 2.")]
        [DefaultValue(1)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }
            set
            {
                _Penalty = value;
            }
        }

        #endregion
    }
}
