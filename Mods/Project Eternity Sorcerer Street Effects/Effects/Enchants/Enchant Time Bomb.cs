using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Leaves a bomb on the land where the player stands. After 3 rounds, every player close to it loses half of their magic.
    public sealed class EnchantTimeBombEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Time Bomb";

        private const int NearbyPercentForAI = 15;

        public EnchantTimeBombEffect()
            : base(Name, false)
        {
        }

        public EnchantTimeBombEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long ExpectedGoldValue = 0;
            foreach (Player BoardPlayer in Params.Map.ListPlayer)
            {
                if (BoardPlayer.TeamIndex < 0)
                {
                    continue;
                }

                SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
                PlayerSpellContext.Target = BoardPlayer;
                ExpectedGoldValue += SpellBoardValue.GetTargetGoldEstimateForSpellUser(PlayerSpellContext, -Math.Max(0, BoardPlayer.Gold) / 2) * NearbyPercentForAI / 100;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(ExpectedGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            NearbyGoldLossEffect Explosion = new NearbyGoldLossEffect(Params);
            Explosion.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Explosion.Lifetime[0].LifetimeTypeValue = 3;

            Enchant BombEnchant = EnchantHelper.CreatePassiveEnchant(Name, Explosion, IconHolder.Icons.sprCreatureQuicksand);
            EnchantHelper.EnchantLandUnderPlayer(Params.Map, Params.GlobalContext, LocalContext.SelfCreature.Owner, BombEnchant);

            return "Time Bomb";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantTimeBombEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
