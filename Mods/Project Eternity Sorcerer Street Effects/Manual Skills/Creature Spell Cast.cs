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
            return MapSpellCast.AllowsTerrainSpell(Spell, TargetSpellContext.Terrain, TargetSpellContext.SpellType, true) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, TargetSpellContext.Terrain, Map.ListPlayer.IndexOf(TargetSpellContext.Target), TargetSpellContext);
        }
    }
}
