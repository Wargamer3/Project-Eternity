using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellTargetDiscards : ActionPanelSpellDiscards
    {
        private readonly SorcererStreetSpellTarget SpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellTargets;
        private readonly TerrainSorcererStreet CastTerritory;

        private ActionPanelSpellTargetDiscards(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets,
            TerrainSorcererStreet CastTerritory, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
            : base(Map, SpellTargets.SpellUser, SpellTargets.CastingCard, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, ExcludedCard)
        {
            this.SpellTarget = SpellTarget;
            this.Spell = Spell;
            this.SpellTargets = SpellTargets;
            this.CastTerritory = CastTerritory;
        }

        public static void Begin(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets, TerrainSorcererStreet CastTerritory)
        {
            int DiscardCost = GetDiscardCost(Map, SpellTargets.HandSpell);
            List<Card> ListDiscardedCard = new List<Card>(DiscardCost);
            if (DiscardCost == 0)
            {
                CastSpell(Map, SpellTarget, Spell, SpellTargets, CastTerritory, ListDiscardedCard);
                return;
            }

            Card ExcludedCard = SpellTargets.SelectedCard;
            if (SpellTargets.SelectedCardType != null && SpellTargets.Location == SpellActivationContext.CardLocations.Hand)
            {
                SpellActivationContext CardTargets = SpellTarget.GetTargetsForCast(Spell, SpellTargets);
                if (CardTargets == null)
                {
                    ShowTargetUnavailable(Map, SpellTargets);
                    return;
                }

                ExcludedCard = CardTargets.SelectedCard;
            }

            Card[] ArrayDiscardChoice = GetDiscardChoices(SpellTargets.SpellUser, SpellTargets.CastingCard, ListDiscardedCard, ExcludedCard);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellTargets.SpellUser, SpellTargets.CastingCard, SpellTargets.TerritoryAbility, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellTargetDiscards(Map, SpellTarget, Spell, SpellTargets, CastTerritory, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, ExcludedCard));
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelSpellTargetDiscards(Map, SpellTarget, Spell, SpellTargets, CastTerritory, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, ExcludedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            CastSpell(Map, SpellTarget, Spell, SpellTargets, CastTerritory, ListDiscardedCard);
        }

        private static void CastSpell(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets, TerrainSorcererStreet CastTerritory,
            IReadOnlyList<Card> ListDiscardedCard)
        {
            if (SpellTarget.PlayerTarget == SorcererStreetSpellTarget.PlayerTargets.RandomEnemy)
            {
                List<Player> ListEnemy = SpellTarget.GetEligiblePlayers(Spell, SpellTargets);
                if (ListEnemy.Count == 0)
                {
                    ShowTargetUnavailable(Map, SpellTargets);
                    return;
                }

                Player TargetEnemy = ListEnemy[RandomHelper.Next(ListEnemy.Count)];
                SpellTargets = new SpellActivationContext(SpellTargets, TargetEnemy, null, SpellTargets.Location);
            }

            SelectedTargetSpellCast SpellCast = new SelectedTargetSpellCast(Map, SpellTarget, Spell, SpellTargets, CastTerritory, ListDiscardedCard);
            if (!Map.IsServer && SpellTargets.HandSpell != null && SpellTargets.HandSpell.Presentation != null)
            {
                SpellActivationContext SpellContext = SpellTarget.GetTargetsForCast(Spell, SpellTargets);
                if (SpellContext == null || !CanDiscardCards(SpellContext, ListDiscardedCard) || !Map.MeetsSpellRequirements(Spell, SpellContext))
                {
                    ShowTargetUnavailable(Map, SpellTargets);
                    return;
                }
                SpellPresentation Presentation = SpellCast.PreparePresentation(Spell, SpellTargets.HandSpell.Presentation).ResolveAssets();
                if (CastTerritory == null)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellPresentation(Map, SpellTargets.Target, Presentation, SpellCast));
                }
                else
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellPresentation(Map, CastTerritory, Presentation, SpellCast));
                }
                return;
            }

            SpellCast.PreparePresentation(Spell, null);
            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }

        private static void ShowTargetUnavailable(SorcererStreetMap Map, SpellActivationContext SpellTargets)
        {
            ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellTargets.SpellUser, SpellTargets.CastingCard, SpellTargets.TerritoryAbility, "The selected spell target is no longer available.");
        }

        private static bool CanDiscardCards(SpellActivationContext SpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            foreach (Card DiscardedCard in ListDiscardedCard)
            {
                if (DiscardedCard == SpellContext.SelectedCard)
                {
                    return false;
                }
            }

            return true;
        }

        private sealed class SelectedTargetSpellCast : MapSpellCast
        {
            private readonly SorcererStreetMap Map;
            private readonly SorcererStreetSpellTarget SpellTarget;
            private readonly ManualSkill Spell;
            private readonly TerrainSorcererStreet CastTerritory;
            private readonly IReadOnlyList<Card> ListDiscardedCard;

            public SelectedTargetSpellCast(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets, TerrainSorcererStreet CastTerritory,
                IReadOnlyList<Card> ListDiscardedCard)
                : base(Map, SpellTargets.SpellUser, SpellTargets.HandSpell, SpellTargets.TerritoryAbility, ListDiscardedCard)
            {
                this.Map = Map;
                this.SpellTarget = SpellTarget;
                this.Spell = Spell;
                this.SpellTargets = SpellTargets;
                this.CastTerritory = CastTerritory;
                this.ListDiscardedCard = ListDiscardedCard;
            }

            private int GetTargetPlayerIndex()
            {
                if (CastTerritory == null)
                {
                    return Map.ListPlayer.IndexOf(SpellTargets.Target);
                }

                return Map.ListPlayer.IndexOf(CastTerritory.PlayerOwner);
            }

            protected override bool CanApplySpell()
            {
                SpellActivationContext SpellContext = SpellTarget.GetTargetsForCast(Spell, SpellTargets);
                if (SpellContext == null || !CanDiscardCards(SpellContext, ListDiscardedCard) || !Map.MeetsSpellRequirements(Spell, SpellContext))
                {
                    return false;
                }

                SpellTargets = SpellContext;
                return true;
            }

            protected override void ExecuteSpell()
            {
                if (CastTerritory == null)
                {
                    EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, GetTargetPlayerIndex(), null, SpellTargets);
                }
                else
                {
                    EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, CastTerritory, GetTargetPlayerIndex(), SpellTargets);
                }
            }
        }
    }
}
