using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureGroupSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly ManualSkill Spell;
        private readonly List<TerrainSorcererStreet> ListAffectedTerritory;

        public CreatureGroupSpellCast(SorcererStreetMap Map, ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListAffectedTerritory, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, SpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
            this.ListAffectedTerritory = ListAffectedTerritory;
        }

        protected override bool CanApplySpell()
        {
            foreach (TerrainSorcererStreet AffectedTerritory in ListAffectedTerritory)
            {
                if (CanApplyOnTerritory(AffectedTerritory))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void ExecuteSpell()
        {
            List<TerrainSorcererStreet> ListTerritoryToAffect = new List<TerrainSorcererStreet>(ListAffectedTerritory);
            foreach (TerrainSorcererStreet AffectedTerritory in ListTerritoryToAffect)
            {
                if (CanApplyOnTerritory(AffectedTerritory))
                {
                    SpellActivationContext CreatureSpellContext = new SpellActivationContext(TargetSpellContext, AffectedTerritory);
                    int CreatureOwnerIndex = Map.ListPlayer.IndexOf(AffectedTerritory.PlayerOwner);
                    EnchantHelper.ActivateEnchantOnCreature(Map, Map.GlobalSorcererStreetBattleContext, Spell, CreatureOwnerIndex, AffectedTerritory.DefendingCreature, CreatureSpellContext);
                }
            }
        }

        private bool CanApplyOnTerritory(TerrainSorcererStreet AffectedTerritory)
        {
            if (AffectedTerritory.DefendingCreature == null)
            {
                return false;
            }

            SpellActivationContext CreatureSpellContext = new SpellActivationContext(TargetSpellContext, AffectedTerritory);

            return MapSpellCast.AllowsTerrainSpell(Map, Spell, AffectedTerritory, TargetSpellContext.SpellType, false) && MapSpellCast.CanActivateSpellEffects(Map, Spell, CreatureSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, CreatureSpellContext);
        }
    }
}
