using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 3 rounds, the player cannot use card shops, temples and fortune tellers.
    public sealed class EnchantBabbleEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Babble";

        public EnchantBabbleEffect()
            : base(Name, false)
        {
        }

        public EnchantBabbleEffect(SorcererStreetBattleParams Params)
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
            int TerrainCount = 0;
            int LimitedTerrainCount = 0;
            foreach (Area ActiveArea in Params.Map.ListArea)
            {
                foreach (TerrainSorcererStreet AreaTerrain in ActiveArea.ListTerrainInArea)
                {
                    TerrainCount++;
                    if (AreaTerrain is CardShopTerrain || AreaTerrain is TempleTerrain || AreaTerrain is FortuneTellerTerrain
                        || AreaTerrain is SpellCircleTerrain || AreaTerrain is SiegeTowerTerrain || AreaTerrain is PathSwitchTerrain)
                    {
                        LimitedTerrainCount++;
                    }
                }
            }

            long LostValue = SpellBoardValue.GetExpectedDrawValue(SpellContext.Target.ListRemainingCardInDeck) * 3 * LimitedTerrainCount / Math.Max(1, TerrainCount);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -LostValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpecialTerrainLimitEffect TerrainLimit = new SpecialTerrainLimitEffect(Params);
            TerrainLimit.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            TerrainLimit.Lifetime[0].LifetimeTypeValue = 3;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, TerrainLimit, IconHolder.Icons.sprPlayerSilence);
            return "Babble";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantBabbleEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
