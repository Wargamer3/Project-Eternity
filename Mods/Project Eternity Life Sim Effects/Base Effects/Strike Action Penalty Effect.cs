using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A penalty without a type to the attack roll, on top of the multiple attack penalty and whatever lowers it. Runs at the Before Strike Roll moment.
    public sealed class StrikeActionPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Action Penalty";

        private int _Penalty = 0;

        public StrikeActionPenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeActionPenaltyEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.ActionPenalty += _Penalty;
            return "-" + _Penalty + " to the attack";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeActionPenaltyEffect NewEffect = new StrikeActionPenaltyEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeActionPenaltyEffect CopyEffect = (StrikeActionPenaltyEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Strike")]
        [Description("How much the attack roll loses.")]
        [DefaultValue(0)]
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
