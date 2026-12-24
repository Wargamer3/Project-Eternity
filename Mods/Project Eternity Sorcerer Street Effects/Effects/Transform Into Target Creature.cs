using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature that uses the territory ability becomes a copy of the target creature.
    /// </summary>
    public sealed class TransformIntoTargetCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Transform Into Target Creature";

        public TransformIntoTargetCreatureEffect()
            : this(null)
        {
        }

        public TransformIntoTargetCreatureEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return SpellContext.Terrain != null && SpellContext.Terrain.DefendingCreature.Path != SpellContext.TerritoryAbility.AbilityCreature.Path;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null || SpellContext.Terrain == null)
            {
                return false;
            }

            TerrainSorcererStreet AbilityTerritory = SpellContext.TerritoryAbility.Terrain;
            CreatureCard AbilityCreature = AbilityTerritory.DefendingCreature;
            CreatureCard TargetCreature = SpellContext.Terrain.DefendingCreature;
            long CardValueChange = SpellBoardValue.GetCardValueForAI(TargetCreature) - SpellBoardValue.GetCardValueForAI(AbilityCreature);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(CardValueChange + AIExpectedCreatureState.GetDefenderChangeValue(Params.Map, AbilityTerritory, TargetCreature));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TerritoryAbilitySource TerritoryAbility = LocalContext.SpellContext.TerritoryAbility;
            CreatureCard ReplacementCreature = LocalContext.SelfCreature.Creature.CopyForHand(Params);
            TransformCreatureEffect.TransformSummonedCreature(Params.Map, TerritoryAbility.Terrain, ReplacementCreature);
            Params.Map.UpdateTotalMagic();
            return "Transformed into " + ReplacementCreature.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new TransformIntoTargetCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
