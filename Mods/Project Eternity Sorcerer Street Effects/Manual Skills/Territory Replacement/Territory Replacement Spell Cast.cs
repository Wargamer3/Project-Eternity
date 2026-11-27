using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a replacement spell and applies its effects on the territory whose creature is replaced.</summary>
    public sealed class TerritoryReplacementSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetTerritoryReplacementTarget ReplacementTarget;
        private readonly ManualSkill Spell;
        private readonly IReadOnlyList<Card> ListDiscardedCard;

        public TerritoryReplacementSpellCast(SorcererStreetMap Map, SorcererStreetTerritoryReplacementTarget ReplacementTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.ReplacementTarget = ReplacementTarget;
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

            return ReplacementTarget.CanReplaceCreatureOnTerritory(Spell, TargetSpellContext)
                && ReplacementTarget.GetReplacementCreatures(TargetSpellContext.Target).Contains(TargetSpellContext.SelectedCard);
        }

        protected override void ExecuteSpell()
        {
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, TargetTerritory, Map.ListPlayer.IndexOf(TargetTerritory.PlayerOwner), TargetSpellContext);
        }
    }
}
