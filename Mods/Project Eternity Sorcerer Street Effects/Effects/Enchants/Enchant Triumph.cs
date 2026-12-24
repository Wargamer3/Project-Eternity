using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//User's next lap bonus is increased to 1.5x. Effect ends when user reaches the castle.
    public sealed class EnchantTriumphEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Triumph";

        private float _Multiplier = 1.5f;

        public EnchantTriumphEffect()
            : base(Name, false)
        {
        }

        public EnchantTriumphEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Multiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Multiplier);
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

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long AddedBonus = (long)(SpellBoardValue.GetNextLapBonus(Params.Map, SpellContext.Target) * (_Multiplier - 1f));
            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, AddedBonus);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetCastleValueEffect NewSetCastleValueEffect = new SetCastleValueEffect(Params, _Multiplier);
            NewSetCastleValueEffect.Lifetime[0].LifetimeType = CastleTerrain.CastleReachedLifetimeType;
            NewSetCastleValueEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewSetCastleValueEffect, IconHolder.Icons.sprPlayerTriumph);
            return "Triumph";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantTriumphEffect NewEffect = new EnchantTriumphEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantTriumphEffect SourceEffect = (EnchantTriumphEffect)Copy;
            _Multiplier = SourceEffect._Multiplier;
        }

        #region Properties

        [Category("Enchant")]
        [Description("Multiplier applied to the next castle bonus of the player.")]
        [DefaultValue(1.5f)]
        public float Multiplier
        {
            get
            {
                return _Multiplier;
            }
            set
            {
                _Multiplier = value;
            }
        }

        #endregion
    }
}
