using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on a creature of another player.</summary>
    public sealed class SorcererStreetEnemyCreatureTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street Enemy Creature";

        public SorcererStreetEnemyCreatureTargetType()
            : this(null)
        {
        }

        public SorcererStreetEnemyCreatureTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetEnemyCreatureTargetType(Params);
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
            foreach (TerrainSorcererStreet SummonedTerritory in Params.Map.ListSummonedCreature)
            {
                if (CanCastOnTerritory(Spell, new SpellActivationContext(SpellContext, SummonedTerritory)))
                {
                    ListTargetTerritory.Add(SummonedTerritory);
                }
            }

            return ListTargetTerritory;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            if (TargetTerritory.PlayerOwner == null || TargetTerritory.PlayerOwner == TargetSpellContext.SpellUser)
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
