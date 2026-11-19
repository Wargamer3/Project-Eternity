using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellTargetChoice : ActionPanelSpellChoice
    {

        private readonly CardLabels CardLabel;
        private readonly SorcererStreetSpellTarget SpellTarget;
        private readonly ManualSkill Spell;
        private readonly List<SpellActivationContext> ListSpellTargets;
        public enum CardLabels { Name, NameAndType }

        private ActionPanelSpellTargetChoice(SorcererStreetMap Map, Player SpellUser, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, string Prompt,
            List<SpellActivationContext> ListSpellTargets, CardLabels CardLabel)
            : base(Map, SpellUser, Prompt, ListSpellTargets.Count)
        {
            this.CardLabel = CardLabel;
            this.SpellTarget = SpellTarget;
            this.Spell = Spell;
            this.ListSpellTargets = ListSpellTargets;
        }

        protected override void Choose(int ChoiceIndex)
        {
            SpellTarget.ChooseTarget(Spell, ListSpellTargets[ChoiceIndex]);
        }

        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext Planned = Map.PendingAISpellContext;
            if (Planned == null || ListSpellTargets.Count == 0)
            {
                return 0;
            }

            bool HasDifferentPlayerTargets = false;
            Player FirstTarget = ListSpellTargets[0].Target;
            for (int S = 1; S < ListSpellTargets.Count; S++)
            {
                if (ListSpellTargets[S].Target != FirstTarget)
                {
                    HasDifferentPlayerTargets = true;
                    break;
                }
            }

            for (int ChoiceIndex = 0; ChoiceIndex < ListSpellTargets.Count; ChoiceIndex++)
            {
                if (IsChoiceForPlannedSpell(ListSpellTargets[ChoiceIndex], Planned, HasDifferentPlayerTargets))
                {
                    return ChoiceIndex;
                }
            }

            return 0;
        }

        private static bool IsChoiceForPlannedSpell(SpellActivationContext Choice, SpellActivationContext Planned, bool HasDifferentPlayerTargets)
        {
            if (HasDifferentPlayerTargets && Choice.Target != Planned.Target)
            {
                return false;
            }
            if (Choice.SelectedCard != null && Choice.SelectedCard != Planned.SelectedCard)
            {
                return false;
            }
            if (Choice.SelectedCardType != null && Choice.SelectedCardType != Planned.SelectedCardType)
            {
                return false;
            }
            if (Choice.Terrain != null && Choice.Terrain != Planned.Terrain)
            {
                return false;
            }
            if (Choice.SecondaryTerrain != null && Choice.SecondaryTerrain != Planned.SecondaryTerrain)
            {
                return false;
            }
            if (Choice.TerrainType != null && Choice.TerrainType != Planned.TerrainType)
            {
                return false;
            }
            return true;
        }

        public static void ChoosePlayer(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListEligiblePlayer)
        {
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>(ListEligiblePlayer.Count);
            foreach (Player TargetPlayer in ListEligiblePlayer)
            {
                ListSpellTargets.Add(new SpellActivationContext(SpellContext, TargetPlayer, null, SpellContext.Location));
            }
            Show(Map, SpellContext, SpellTarget, Spell, "Choose a Cepter", ListSpellTargets);
        }

        public static void ChooseTerritory(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets,
            IEnumerable<TerrainSorcererStreet> ListEligibleTerritory)
        {
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet Territory in ListEligibleTerritory)
            {
                ListSpellTargets.Add(new SpellActivationContext(SpellTargets, SpellTargets.Target, null, SpellTargets.Location, Territory));
            }
            Show(Map, SpellTargets, SpellTarget, Spell, "Choose a territory", ListSpellTargets);
        }

        public static void ChooseSecondTerritory(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets,
            IEnumerable<TerrainSorcererStreet> ListEligibleTerritory)
        {
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet Territory in ListEligibleTerritory)
            {
                ListSpellTargets.Add(new SpellActivationContext(SpellTargets, SpellTargets.Target, null, SpellTargets.Location, SpellTargets.Terrain, Territory));
            }
            Show(Map, SpellTargets, SpellTarget, Spell, "Choose a second territory", ListSpellTargets);
        }

        public static void ChooseCreature(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets, IEnumerable<Card> ListEligibleCreature,
            string Prompt)
        {
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (Card Creature in ListEligibleCreature)
            {
                ListSpellTargets.Add(new SpellActivationContext(SpellTargets, SpellTargets.Target, Creature, SpellTargets.Location, SpellTargets.Terrain));
            }
            Show(Map, SpellTargets, SpellTarget, Spell, Prompt, ListSpellTargets);
        }

        public static void Show(SorcererStreetMap Map, SpellActivationContext SpellContext, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, string Prompt,
            List<SpellActivationContext> ListSpellTargets, CardLabels CardLabel = CardLabels.Name)
        {
            if (ListSpellTargets.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellTargetChoice(Map, SpellContext.SpellUser, SpellTarget, Spell, Prompt, ListSpellTargets, CardLabel));
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            SpellActivationContext Choice = ListSpellTargets[ChoiceIndex];
            if (Choice.SelectedCardType != null)
            {
                return Choice.SelectedCardType;
            }
            if (Choice.SelectedCard != null)
            {
                Card ChoiceCard = Choice.SelectedCard;
                if (CardLabel == CardLabels.NameAndType)
                {
                    return ChoiceCard.Name + " [" + ChoiceCard.CardType + "]";
                }

                return ChoiceCard.Name;
            }
            if (Choice.SecondaryTerrain != null)
            {
                return GetTerritoryLabel(Choice.SecondaryTerrain);
            }
            if (Choice.Terrain != null)
            {
                return GetTerritoryLabel(Choice.Terrain);
            }

            return Choice.Target.Name;
        }

        private static string GetTerritoryLabel(TerrainSorcererStreet Territory)
        {
            string CreatureName = "Vacant land";
            if (Territory.DefendingCreature != null)
            {
                CreatureName = Territory.DefendingCreature.Name;
            }
            return CreatureName + " [" + Territory.GridPosition + "]";
        }
    }

    public sealed class ActionPanelConfirmSpellTarget : ActionPanelSpellChoice
    {
        private readonly SorcererStreetSpellTarget SpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellTargets;
        private readonly TerrainSorcererStreet CastTerritory;

        public ActionPanelConfirmSpellTarget(SorcererStreetMap Map, SorcererStreetSpellTarget SpellTarget, ManualSkill Spell, SpellActivationContext SpellTargets, string Prompt,
            TerrainSorcererStreet CastTerritory = null)
            : base(Map, SpellTargets.SpellUser, Prompt, 2)
        {
            this.SpellTarget = SpellTarget;
            this.Spell = Spell;
            this.SpellTargets = SpellTargets;
            this.CastTerritory = CastTerritory;
            HoldsForConfirm = true;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                return "Yes";
            }

            return "No";
        }

        protected override void Choose(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                ActionPanelSpellTargetDiscards.Begin(Map, SpellTarget, Spell, SpellTargets, CastTerritory);
            }
            else if (SpellTarget.PlayerTarget != SorcererStreetSpellTarget.PlayerTargets.RandomEnemy)
            {
                SpellTarget.ChooseTarget(Spell, new SpellActivationContext(SpellTargets, SpellTargets.Target, null, SpellTargets.Location));
            }
        }
    }
}
