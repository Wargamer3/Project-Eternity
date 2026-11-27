using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell cast on a player through one of that player's creatures and applies its effects on that player.</summary>
    public sealed class PlayerCreatureSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetPlayerCreatureTarget PlayerCreatureTarget;
        private readonly ManualSkill Spell;

        public PlayerCreatureSpellCast(SorcererStreetMap Map, SorcererStreetPlayerCreatureTarget PlayerCreatureTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.PlayerCreatureTarget = PlayerCreatureTarget;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            return PlayerCreatureTarget.CanCastOnTerritory(Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(TargetSpellContext.Target), null, TargetSpellContext);
        }
    }
}
