using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on a land where creatures can stand, with or without a creature on it.</summary>
    public sealed class SorcererStreetTerritoryTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street Territory";

        public SorcererStreetTerritoryTargetType()
            : this(null)
        {
        }

        public SorcererStreetTerritoryTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetTerritoryTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetTerritories(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            List<TerrainSorcererStreet> ListTargetTerritory = GetTargetTerritories(Spell, SpellContext);
            if (ListTargetTerritory.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSelectCreatureSpell(Map, SpellContext, Spell, ListTargetTerritory));
            }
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
            foreach (MapLayer ActiveLayer in Params.Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet LayerTerritory in ActiveLayer.ArrayTerrain)
                {
                    if (LayerTerritory != null && CanCastOnTerritory(Spell, new SpellActivationContext(SpellContext, LayerTerritory)))
                    {
                        ListTargetTerritory.Add(LayerTerritory);
                    }
                }
            }

            return ListTargetTerritory;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            string TerrainType = Map.TerrainHolder.ListTerrainType[TargetTerritory.TerrainTypeIndex];
            if (!TerrainSorcererStreet.IsCreatureLand(TerrainType))
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, true) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }
    }
}
