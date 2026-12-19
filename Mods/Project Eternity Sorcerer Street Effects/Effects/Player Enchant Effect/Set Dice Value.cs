using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetDiceValueEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Dice Value";


        private int _DiceValue;

        public SetDiceValueEffect()
            : base(Name, false)
        {
        }

        public SetDiceValueEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetDiceValueEffect(SorcererStreetBattleParams Params, int DiceValue)
            : base(Name, false, Params)
        {
            this.DiceValue = DiceValue;
        }

        protected override void Load(BinaryReader BR)
        {
            DiceValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(DiceValue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetDiceValue(Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase));
            return "Set Dice Value";
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            Player.PlayerAbilities Abilities = Params.AIEffectPreview.ExpectedPlayerState.GetAbilitiesForEditing();
            SetDiceValue(Abilities);
            return true;
        }

        private void SetDiceValue(Player.PlayerAbilities Abilities)
        {
            Abilities.DiceValue = DiceValue;
        }

        protected override BaseEffect DoCopy()
        {
            SetDiceValueEffect NewEffect = new SetDiceValueEffect(Params, DiceValue);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetDiceValueEffect SetDiceValueEffectCopy = (SetDiceValueEffect)Copy;
            DiceValue = SetDiceValueEffectCopy.DiceValue;
        }

        #region Properties

        [Category("Effects")]
        [Description("The value to use for the player's die roll.")]
        [DefaultValue(0)]
        public int DiceValue
        {
            get
            {
                return _DiceValue;
            }
            set
            {
                _DiceValue = value;
            }
        }

        #endregion
    }
}
