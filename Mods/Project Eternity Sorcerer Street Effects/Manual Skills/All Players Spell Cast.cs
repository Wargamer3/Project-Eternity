using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AllPlayersSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly ManualSkill Spell;

        public AllPlayersSpellCast(SorcererStreetMap Map, ManualSkill Spell, SpellActivationContext SpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, SpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            foreach (int TargetPlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(TargetSpellContext);
                PlayerSpellContext.Target = Map.ListPlayer[TargetPlayerIndex];
                if (MapSpellCast.MeetsSpellRequirements(Map, Spell, PlayerSpellContext))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void ExecuteSpell()
        {
            List<SpellActivationContext> ListPlayerSpellContext = new List<SpellActivationContext>();
            foreach (int TargetPlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(TargetSpellContext);
                PlayerSpellContext.Target = Map.ListPlayer[TargetPlayerIndex];
                if (MapSpellCast.MeetsSpellRequirements(Map, Spell, PlayerSpellContext))
                {
                    ListPlayerSpellContext.Add(PlayerSpellContext);
                }
            }

            foreach (SpellActivationContext PlayerSpellContext in ListPlayerSpellContext)
            {
                EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(PlayerSpellContext.Target), null, PlayerSpellContext);
            }
        }
    }
}
