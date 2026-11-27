using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell that moves a creature and applies its effects on the territory the creature leaves.</summary>
    public sealed class CreatureMovementSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetCreatureMovementTarget MovementTarget;
        private readonly ManualSkill Spell;

        public CreatureMovementSpellCast(SorcererStreetMap Map, SorcererStreetCreatureMovementTarget MovementTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.MovementTarget = MovementTarget;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            return MovementTarget.CanMoveCreatureToDestination(Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            TerrainSorcererStreet SourceTerritory = TargetSpellContext.Terrain;
            EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, SourceTerritory, Map.ListPlayer.IndexOf(SourceTerritory.PlayerOwner), TargetSpellContext);
        }
    }
}
