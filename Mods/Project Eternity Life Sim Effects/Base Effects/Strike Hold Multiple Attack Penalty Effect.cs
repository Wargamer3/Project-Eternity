using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike does not count toward the multiple attack penalty of the attacks that follow it, whatever its result or only when it fails.
    public sealed class StrikeHoldMultipleAttackPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Hold Multiple Attack Penalty";

        private bool _OnlyOnFailure = false;

        public StrikeHoldMultipleAttackPenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeHoldMultipleAttackPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OnlyOnFailure = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OnlyOnFailure);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (_OnlyOnFailure)
            {
                Params.BattleContext.Roll.HoldsPenaltyOnFailure = true;
            }
            else
            {
                Params.BattleContext.Roll.HoldPenalty = true;
            }

            return "Holds the multiple attack penalty";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHoldMultipleAttackPenaltyEffect NewEffect = new StrikeHoldMultipleAttackPenaltyEffect(Params);

            NewEffect._OnlyOnFailure = _OnlyOnFailure;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeHoldMultipleAttackPenaltyEffect CopyEffect = (StrikeHoldMultipleAttackPenaltyEffect)Copy;
            _OnlyOnFailure = CopyEffect._OnlyOnFailure;
        }

        #region Properties

        [Category("Strike")]
        [Description("True when only a Strike that fails, without critically failing, is not counted.")]
        [DefaultValue(false)]
        public bool OnlyOnFailure
        {
            get
            {
                return _OnlyOnFailure;
            }
            set
            {
                _OnlyOnFailure = value;
            }
        }

        #endregion
    }
}
