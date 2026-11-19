using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetCreatureSpellTarget : SorcererStreetTarget
    {
        protected SorcererStreetCreatureSpellTarget(string Name, bool IsSingleTarget, SorcererStreetBattleParams Params)
            : base(Name, true, IsSingleTarget, Params)
        {
        }

        protected virtual List<TerrainSorcererStreet> GetSpellTerritories()
        {
            return Params.Map.ListSummonedCreature;
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            RandomPlayer = false;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet Territory in GetSpellTerritories())
            {
                SpellActivationContext SpellTargets = new SpellActivationContext(SpellContext, Territory);
                if (Params.CanActivateSpellOnTarget(Spell, this, SpellTargets))
                {
                    ListSpellTargets.Add(SpellTargets);
                }
            }
            return ListSpellTargets;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            TerrainSorcererStreet Territory = SpellContext.Terrain;
            if (Territory == null)
            {
                foreach (TerrainSorcererStreet SpellTerritory in GetSpellTerritories())
                {
                    if (Params.CanActivateSpellOnTarget(Spell, this, new SpellActivationContext(SpellContext, SpellTerritory)))
                    {
                        return true;
                    }
                }
                return false;
            }

            return Territory.DefendingCreature != null && Territory.TerrainTypeIndex != 0 && Params.Map.AllowsTerrainSpell(Spell, Territory, SpellContext.SpellType, IsSingleTarget)
                && CanActivateSpellEffects(Spell);
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            SorcererStreetMap Map = Params.Map;
            if (!CanActivateOnTarget(Spell))
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else if (SpellContext.Terrain == null)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSelectCreatureSpell(Map, SpellContext, Spell, true, true));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureSpellConfirm(Map, SpellContext, Spell, SpellContext.Terrain));
            }
        }
    }
}
