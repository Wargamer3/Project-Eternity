using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReplaceCreatureFromHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Replace Creature From Hand";

        public ReplaceCreatureFromHandEffect()
            : base(Name, false)
        {
        }

        public ReplaceCreatureFromHandEffect(SorcererStreetBattleParams Params)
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
            long EstimatedGoldValue = 0;
            CreatureCard Replacement = SpellContext.Target.GetCreatureInHand(SpellContext.Target.ListCardInHand.IndexOf(SpellContext.SelectedCard));
            CreatureCard Defender = SpellContext.Terrain.DefendingCreature;

            long Gain = AIExpectedCreatureState.GetDefenderChangeValue(Params.Map, SpellContext.Terrain,
                Replacement) + SpellBoardValue.GetCardValueForAI(Defender) - SpellBoardValue.GetCardValueForAI(Replacement);

            EstimatedGoldValue = Gain;
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex)
            {
                EstimatedGoldValue = -Gain;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            Player CreatureOwner = TargetSpellContext.Target;
            int ReplacementIndex = CreatureOwner.ListCardInHand.IndexOf(TargetSpellContext.SelectedCard);
            CreatureCard Replacement = CreatureOwner.GetCreatureInHand(ReplacementIndex);
            CreatureCard ReturnedCreature = (CreatureCard)TargetTerritory.DefendingCreature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            ReturnedCreature.ClearAbilities();
            Replacement.ClearAbilities();
            CreatureOwner.ListCardInHand.RemoveAt(ReplacementIndex);
            Params.Map.RemoveSummonedCreature(TargetTerritory);
            Params.Map.PlaceSpellCreature(TargetTerritory, CreatureOwner, Replacement, true);
            CreatureOwner.ListCardInHand.Add(ReturnedCreature);

            return "Replace creature from hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReplaceCreatureFromHandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
