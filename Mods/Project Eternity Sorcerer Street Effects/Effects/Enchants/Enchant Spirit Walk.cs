using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target creature can travel to any vacant land within the area when moving.
    public sealed class EnchantSpiritWalkEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Spirit Walk";

        public EnchantSpiritWalkEffect()
            : base(Name, false)
        {
        }

        public EnchantSpiritWalkEffect(SorcererStreetBattleParams Params)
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
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            long BestVacantLandValueGain = 0;
            foreach (TerrainSorcererStreet ActiveDestination in Params.Map.GetTerritoriesWithinCreatureMovementRange(ExpectedCreatureState.Territory, 2, 4))
            {
                if (ActiveDestination.DefendingCreature == null)
                {
                    BestVacantLandValueGain = Math.Max(BestVacantLandValueGain, ActiveDestination.BaseValue - ExpectedCreatureState.Territory.BaseValue);
                }
            }
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, BestVacantLandValueGain);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = LocalContext.SelfCreature.Creature;
            Target.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetEnchantPhaseRequirement(Params), new FreeTravelEffect(Params), IconHolder.Icons.sprCreatureSpiritWalk);

            return "Spirit Walk";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSpiritWalkEffect NewEffect = new EnchantSpiritWalkEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
