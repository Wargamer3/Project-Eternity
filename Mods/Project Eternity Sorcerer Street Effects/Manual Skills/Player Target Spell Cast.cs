using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell cast on a player and applies its effects on that player.</summary>
    public sealed class PlayerSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetPlayerTargetType PlayerTargetType;
        private readonly ManualSkill Spell;

        public PlayerSpellCast(SorcererStreetMap Map, SorcererStreetPlayerTargetType PlayerTargetType, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.PlayerTargetType = PlayerTargetType;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            return PlayerTargetType.CanCastOnPlayer(Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(TargetSpellContext.Target), null, TargetSpellContext);
        }
    }
}
