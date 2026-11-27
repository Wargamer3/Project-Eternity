using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A territory ability a creature casts on itself.</summary>
    public sealed class SorcererStreetSelfCreatureTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street Self Creature";

        public SorcererStreetSelfCreatureTargetType()
            : this(null)
        {
        }

        public SorcererStreetSelfCreatureTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetSelfCreatureTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetTerritories(Spell, Params.GlobalSpellContext).Count > 0;
        }

        // The creature casts on itself: there is nothing to pick, only to confirm.
        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureSpellConfirm(Params.Map, SpellContext, Spell, SpellContext.TerritoryAbility.Terrain));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet TargetTerritory in GetTargetTerritories(Spell, SpellContext))
            {
                Preview.ListTargetSpellContext.Add(new SpellActivationContext(SpellContext, TargetTerritory));
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        // Every territory the spell can be cast on.
        public List<TerrainSorcererStreet> GetTargetTerritories(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
            TerrainSorcererStreet AbilityTerritory = SpellContext.TerritoryAbility.Terrain;
            if (CanCastOnTerritory(Spell, new SpellActivationContext(SpellContext, AbilityTerritory)))
            {
                ListTargetTerritory.Add(AbilityTerritory);
            }

            return ListTargetTerritory;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            if (TargetTerritory != TargetSpellContext.TerritoryAbility.Terrain || TargetTerritory.PlayerOwner != TargetSpellContext.SpellUser)
            {
                return false;
            }

            if (TargetTerritory.DefendingCreature == null || TargetTerritory.TerrainTypeIndex == 0)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, true) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }
    }
}
