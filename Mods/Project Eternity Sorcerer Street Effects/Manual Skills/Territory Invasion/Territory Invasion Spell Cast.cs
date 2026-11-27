using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for an invasion spell and applies its effects on the invaded territory.</summary>
    public sealed class TerritoryInvasionSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetTerritoryInvasionTarget InvasionTarget;
        private readonly ManualSkill Spell;
        private readonly IReadOnlyList<Card> ListDiscardedCard;

        public TerritoryInvasionSpellCast(SorcererStreetMap Map, SorcererStreetTerritoryInvasionTarget InvasionTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.InvasionTarget = InvasionTarget;
            this.Spell = Spell;
            this.ListDiscardedCard = ListDiscardedCard;
        }

        protected override bool CanApplySpell()
        {
            foreach (Card DiscardedCard in ListDiscardedCard)
            {
                if (DiscardedCard == TargetSpellContext.SelectedCard)
                {
                    return false;
                }
            }

            return InvasionTarget.CanInvadeTerritory(Spell, TargetSpellContext) && InvasionTarget.GetInvadingCreatures(TargetSpellContext.SpellUser).Contains(TargetSpellContext.SelectedCard);
        }

        protected override void ExecuteSpell()
        {
            TerrainSorcererStreet InvadedTerritory = TargetSpellContext.Terrain;
            EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, InvadedTerritory, Map.ListPlayer.IndexOf(InvadedTerritory.PlayerOwner), TargetSpellContext);
        }
    }
}
