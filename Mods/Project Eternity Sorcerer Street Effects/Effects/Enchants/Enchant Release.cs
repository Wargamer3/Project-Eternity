using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creatures of the player can use every type of item and be summoned on every element of land.
    /// </summary>
    public sealed class EnchantReleaseEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Release";
        private const int AIRestrictedCreatureValue = 40;

        private int _Turns = 4;

        public EnchantReleaseEffect()
            : this(null)
        {
        }

        public EnchantReleaseEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            int RestrictedCreatureCount = 0;
            for (int C = 0; C < SpellContext.Target.ListCardInHand.Count; C++)
            {
                CreatureCard HandCreature = SpellContext.Target.GetCreatureInHand(C);
                if (HandCreature != null && HandCreature.ArrayLandLimit.Length + HandCreature.ArrayItemLimit.Length > 0)
                {
                    RestrictedCreatureCount++;
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, RestrictedCreatureCount * AIRestrictedCreatureValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            IgnoreCardRestrictionsEffect Release = new IgnoreCardRestrictionsEffect(Params);
            Release.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Release.Lifetime[0].LifetimeTypeValue = _Turns;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Release, IconHolder.Icons.sprPlayerConspiracy);
            return "Release";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantReleaseEffect NewEffect = new EnchantReleaseEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantReleaseEffect Source = (EnchantReleaseEffect)Copy;
            _Turns = Source._Turns;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(4)]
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
