using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent has a circumstance penalty to its initiative roll, as a foe that the sight of the character unsettles. Goes with Life Sim Before Initiative.
    public sealed class InitiativePenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Initiative Penalty";

        private int _Penalty = 1;

        public InitiativePenaltyEffect()
            : base(Name, false)
        {
        }

        public InitiativePenaltyEffect(LifeSimCharacterParams Params)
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
            CharacterCombat OpponentCombat = Params.BattleContext.Opponent.Combat;
            OpponentCombat.InitiativeCircumstancePenalty = Math.Max(OpponentCombat.InitiativeCircumstancePenalty, _Penalty);
            return "-" + _Penalty + " to initiative";
        }

        protected override BaseEffect DoCopy()
        {
            InitiativePenaltyEffect NewEffect = new InitiativePenaltyEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            InitiativePenaltyEffect CopyEffect = (InitiativePenaltyEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Initiative")]
        [Description("The circumstance penalty. The worst one counts.")]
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
