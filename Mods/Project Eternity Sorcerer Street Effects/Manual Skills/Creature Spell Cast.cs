using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly ManualSkill Spell;

        public CreatureSpellCast(SorcererStreetMap Map, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            return MapSpellCast.AllowsTerrainSpell(Map, Spell, TargetSpellContext.Terrain, TargetSpellContext.SpellType, true) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            CreatureCard TargetCreature = TargetSpellContext.Terrain.DefendingCreature;
            Enchant PreviousEnchant = null;
            if (TargetCreature != null)
            {
                PreviousEnchant = TargetCreature.Enchant;
            }

            EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, TargetSpellContext.Terrain, Map.ListPlayer.IndexOf(TargetSpellContext.Target), TargetSpellContext);
            if (TargetSpellContext.SpellType == SpellCard.SpellTypes.SingleEnchant && TargetCreature != null && TargetCreature == TargetSpellContext.Terrain.DefendingCreature
                && TargetCreature.Enchant != null && TargetCreature.Enchant != PreviousEnchant)
            {
                Map.ActivateCreatureEnchanted(TargetSpellContext.Terrain);
            }
        }
    }
}
