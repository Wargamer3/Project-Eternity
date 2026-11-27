using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell cast on one territory and applies its effects on that territory and its creature.</summary>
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

        // The target type already decided which territories can be picked. This checks what can still change before paying.
        protected override bool CanApplySpell()
        {
            return MapSpellCast.AllowsTerrainSpell(Spell, TargetSpellContext.Terrain, TargetSpellContext.SpellType, true) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, TargetSpellContext.Terrain, Map.ListPlayer.IndexOf(TargetSpellContext.Target), TargetSpellContext);
        }
    }
}
