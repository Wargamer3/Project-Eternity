using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell jumps from its target to another enemy near it, then to one near that one, and so on, as a lightning bolt, in the order its user
    // chooses them. It stops at a creature that critically succeeds at its save. Goes with a Spell Targets effect, which says how many creatures it can strike.
    public sealed class SpellChainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Chain";

        private int _JumpFeet = 30;

        public SpellChainEffect()
            : base(Name, false)
        {
        }

        public SpellChainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _JumpFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_JumpFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Spread.JumpFeet = _JumpFeet;
            SpellCastContext.Outcome.StopsAtCriticalSuccess = true;
            return "Jumps " + _JumpFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellChainEffect NewEffect = new SpellChainEffect(Params);
            NewEffect._JumpFeet = _JumpFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellChainEffect CopyEffect = (SpellChainEffect)Copy;
            _JumpFeet = CopyEffect._JumpFeet;
        }

        #region Properties

        [Category("Targets")]
        [Description("How far from the last creature the next one can be, in feet.")]
        [DefaultValue(30)]
        public int JumpFeet
        {
            get
            {
                return _JumpFeet;
            }

            set
            {
                _JumpFeet = value;
            }
        }

        #endregion
    }
}
