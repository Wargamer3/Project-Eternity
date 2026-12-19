using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeMultipleAttackPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Multiple Attack Penalty";

        private int _SecondStrikePenalty = 4;
        private int _LaterStrikePenalty = 8;

        public StrikeMultipleAttackPenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeMultipleAttackPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SecondStrikePenalty = BR.ReadInt32();
            _LaterStrikePenalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SecondStrikePenalty);
            BW.Write(_LaterStrikePenalty);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Roll.StrikesAlreadyMade > 0;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int StrikePenalty = _LaterStrikePenalty;
            if (Roll.StrikesAlreadyMade == 1)
            {
                StrikePenalty = _SecondStrikePenalty;
            }

            if (StrikePenalty < Roll.UntypedPenalty)
            {
                Roll.UntypedPenalty = StrikePenalty;
            }

            return "Multiple attack penalty " + StrikePenalty;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMultipleAttackPenaltyEffect NewEffect = new StrikeMultipleAttackPenaltyEffect(Params);

            NewEffect._SecondStrikePenalty = _SecondStrikePenalty;
            NewEffect._LaterStrikePenalty = _LaterStrikePenalty;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeMultipleAttackPenaltyEffect CopyEffect = (StrikeMultipleAttackPenaltyEffect)Copy;

            _SecondStrikePenalty = CopyEffect._SecondStrikePenalty;
            _LaterStrikePenalty = CopyEffect._LaterStrikePenalty;
        }

        #region Properties

        [Category("Strike")]
        [Description("Multiple attack penalty of the second strike of the turn, when lower than the usual one.")]
        [DefaultValue(4)]
        public int SecondStrikePenalty
        {
            get
            {
                return _SecondStrikePenalty;
            }
            set
            {
                _SecondStrikePenalty = value;
            }
        }

        [Category("Strike")]
        [Description("Multiple attack penalty of the third and later strikes of the turn, when lower than the usual one.")]
        [DefaultValue(8)]
        public int LaterStrikePenalty
        {
            get
            {
                return _LaterStrikePenalty;
            }
            set
            {
                _LaterStrikePenalty = value;
            }
        }

        #endregion
    }
}
