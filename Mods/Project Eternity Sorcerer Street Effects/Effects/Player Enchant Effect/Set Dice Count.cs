using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetDiceCountEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Dice Count";

        private int _DiceCount = 2;

        public SetDiceCountEffect()
            : this(null)
        {
        }

        public SetDiceCountEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            Params.AIEffectPreview.ExpectedPlayerState.GetAbilitiesForEditing().DiceCount = _DiceCount;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).DiceCount = _DiceCount;
            return "Roll " + _DiceCount + " dice";
        }

        protected override BaseEffect DoCopy()
        {
            SetDiceCountEffect NewEffect = new SetDiceCountEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetDiceCountEffect SourceEffect = (SetDiceCountEffect)Copy;
            _DiceCount = SourceEffect._DiceCount;
        }

        #region Properties

        [Category("Effects")]
        [Description("Number of dice the player rolls. The player moves the sum of the dice.")]
        [DefaultValue(2)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        #endregion
    }
}
