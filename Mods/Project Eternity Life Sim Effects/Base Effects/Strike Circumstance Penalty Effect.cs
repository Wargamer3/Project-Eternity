using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeCircumstancePenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Circumstance Penalty";

        private int _Penalty = 2;

        public StrikeCircumstancePenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeCircumstancePenaltyEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaiseCircumstancePenalty(_Penalty);

            return "Circumstance penalty " + _Penalty;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCircumstancePenaltyEffect NewEffect = new StrikeCircumstancePenaltyEffect(Params);

            NewEffect._Penalty = _Penalty;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeCircumstancePenaltyEffect CopyEffect = (StrikeCircumstancePenaltyEffect)Copy;

            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Strike")]
        [Description("Circumstance penalty to the attack roll. Only the highest circumstance penalty applies.")]
        [DefaultValue(2)]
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
