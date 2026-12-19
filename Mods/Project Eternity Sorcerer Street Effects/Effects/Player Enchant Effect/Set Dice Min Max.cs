using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetDiceMinMaxEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Dice Min Max Value";


        private int _DiceMin;
        private int _DiceMax;

        public SetDiceMinMaxEffect()
            : base(Name, false)
        {
        }

        public SetDiceMinMaxEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetDiceMinMaxEffect(SorcererStreetBattleParams Params, int DiceMin, int DiceMax)
            : base(Name, false, Params)
        {
            this.DiceMin = DiceMin;
            this.DiceMax = DiceMax;
        }

        protected override void Load(BinaryReader BR)
        {
            DiceMin = BR.ReadInt32();
            DiceMax = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(DiceMin);
            BW.Write(DiceMax);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetDiceRange(Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase));
            return "Set Dice Min Max Value";
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            Player.PlayerAbilities Abilities = Params.AIEffectPreview.ExpectedPlayerState.GetAbilitiesForEditing();
            SetDiceRange(Abilities);
            return true;
        }

        private void SetDiceRange(Player.PlayerAbilities Abilities)
        {
            Abilities.DiceValueMin = DiceMin;
            Abilities.DiceValueMax = DiceMax;
        }

        protected override BaseEffect DoCopy()
        {
            SetDiceMinMaxEffect NewEffect = new SetDiceMinMaxEffect(Params, DiceMin, DiceMax);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetDiceMinMaxEffect SetDiceValueEffectCopy = (SetDiceMinMaxEffect)Copy;
            DiceMin = SetDiceValueEffectCopy.DiceMin;
            DiceMax = SetDiceValueEffectCopy.DiceMax;
        }

        #region Properties

        [Category("Effects")]
        [Description("The minimum result the player can roll.")]
        [DefaultValue(0)]
        public int DiceMin
        {
            get
            {
                return _DiceMin;
            }
            set
            {
                _DiceMin = value;
            }
        }

        [Category("Effects")]
        [Description("The maximum result the player can roll.")]
        [DefaultValue(0)]
        public int DiceMax
        {
            get
            {
                return _DiceMax;
            }
            set
            {
                _DiceMax = value;
            }
        }

        #endregion
    }

}
