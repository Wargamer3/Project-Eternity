using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature that uses the territory ability goes to the target player's hand.
    /// </summary>
    public sealed class GiveAbilityCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Give Ability Creature";

        public GiveAbilityCreatureEffect()
            : this(null)
        {
        }

        public GiveAbilityCreatureEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            TerrainSorcererStreet AbilityTerritory = SpellContext.TerritoryAbility.Terrain;
            Params.AIEffectPreview.SpellWideEstimates.SetSourceLossGoldEstimate(AIExpectedCreatureState.GetVacatingValue(AbilityTerritory, AbilityTerritory.DefendingCreature));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            CreatureCard GivenCreature = SpellContext.TerritoryAbility.AbilityCreature.CopyForHand(Params);
            Params.Map.RemoveSummonedCreature(SpellContext.TerritoryAbility.Terrain);
            SpellContext.Target.ListCardInHand.Add(GivenCreature);
            Params.Map.UpdateTotalMagic();
            return GivenCreature.Name + " goes to " + SpellContext.Target.Name + "'s hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new GiveAbilityCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
