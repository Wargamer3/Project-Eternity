using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the spell user is against creatures it talks to: one that does not understand it gives it a circumstance penalty. Added at the Spell Cast moment, after the
    // Spell User Check effect.
    public sealed class SpellCheckLanguagePenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Language Penalty";

        private int _Penalty = 4;

        public SpellCheckLanguagePenaltyEffect()
            : base(Name, false)
        {
        }

        public SpellCheckLanguagePenaltyEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.UserCheck.UnknownLanguagePenalty = _Penalty;
            return "-" + _Penalty + " without a common language";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckLanguagePenaltyEffect NewEffect = new SpellCheckLanguagePenaltyEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckLanguagePenaltyEffect CopyEffect = (SpellCheckLanguagePenaltyEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Check")]
        [Description("The circumstance penalty against a creature that does not understand the spell user or cannot hear it. 0 when words do not matter, as for a glare.")]
        [DefaultValue(4)]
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
