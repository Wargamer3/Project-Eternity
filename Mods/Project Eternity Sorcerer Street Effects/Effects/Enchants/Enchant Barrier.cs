using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For a few rounds, the player cannot be chosen as the target of spells or territory abilities, except those that remove enchantments.
    public sealed class EnchantBarrierEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Barrier";

        private int _Turns = 5;

        public EnchantBarrierEffect()
            : base(Name, false)
        {
        }

        public EnchantBarrierEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Turns);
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
            long SpellThreat = SpellBoardValue.GetPlayerSpellThreat(Params.Map, SpellContext.Target) * 2;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, SpellThreat));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            PlayerTargetProtectionEffect Protection = new PlayerTargetProtectionEffect(Params);
            Protection.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Protection.Lifetime[0].LifetimeTypeValue = _Turns;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Protection, IconHolder.Icons.sprPlayerAntiMagic);
            return "Barrier";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantBarrierEffect NewEffect = new EnchantBarrierEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantBarrierEffect SourceEffect = (EnchantBarrierEffect)Copy;
            _Turns = SourceEffect._Turns;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(5)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
