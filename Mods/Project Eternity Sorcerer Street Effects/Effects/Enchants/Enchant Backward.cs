using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target Player moves backward instead of forward upon rolling the die.
    public sealed class EnchantBackwardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Backward";

        private string _LifetimeType = SkillEffect.LifetimeTypeTurns;

        public EnchantBackwardEffect()
            : base(Name, false)
        {
        }

        public EnchantBackwardEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LifetimeType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LifetimeType);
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

            Player.PlayerAbilities Abilities = Params.AIEffectPreview.ExpectedPlayerState.GetAbilitiesForEditing();
            Abilities.Backward = true;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BackwardEffect NewBackwardEffect = new BackwardEffect(Params);
            NewBackwardEffect.Lifetime[0].LifetimeType = _LifetimeType;
            NewBackwardEffect.Lifetime[0].LifetimeTypeValue = 1;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewBackwardEffect, IconHolder.Icons.sprPlayerMovement);
            return "Backward";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantBackwardEffect NewEffect = new EnchantBackwardEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantBackwardEffect SourceEffect = (EnchantBackwardEffect)Copy;
            _LifetimeType = SourceEffect._LifetimeType;
        }

        #region Properties

        [Category("Enchant")]
        [Description("How the rounds are counted: Turns counts the current turn, Next Move starts at the next turn of the player.")]
        [DefaultValue(SkillEffect.LifetimeTypeTurns)]
        public string LifetimeType
        {
            get
            {
                return _LifetimeType;
            }
            set
            {
                _LifetimeType = value;
            }
        }

        #endregion
    }

    public sealed class BackwardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Backward";

        public BackwardEffect()
            : base(Name, false)
        {
        }

        public BackwardEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player ActivePlayer = Params.GlobalPlayerContext.ActivePlayer;
            ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).Backward = true;
            return "Backward";
        }

        protected override BaseEffect DoCopy()
        {
            return new BackwardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
