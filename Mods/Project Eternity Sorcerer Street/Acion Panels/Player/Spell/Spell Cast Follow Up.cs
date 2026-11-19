using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    internal sealed class SpellCastFollowUp
    {
        private readonly SorcererStreetMap Map;
        private readonly Player SpellUser;
        private readonly SpellCard HandSpell;
        private readonly TerritoryAbilityCast Territory;
        private readonly List<ActionPanel> ListFollowUp;
        private readonly List<ActionPanelCreatureReturnPresentation> ListReturnPresentation;
        private readonly List<ActionPanelSpellChoice> ListEffectChoice;
        private IReadOnlyList<ActionPanelCreatureReturnPresentation> ListDeathPresentation;
        private bool SpellUserNeedsLanding;
        internal bool TurnContinued;

        internal SpellCastFollowUp(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast Territory)
        {
            this.Map = Map;
            this.SpellUser = SpellUser;
            this.HandSpell = HandSpell;
            this.Territory = Territory;
            ListFollowUp = new List<ActionPanel>();
            ListReturnPresentation = new List<ActionPanelCreatureReturnPresentation>();
            ListEffectChoice = new List<ActionPanelSpellChoice>();
        }

        internal void AddPanel(ActionPanel Panel)
        {
            if (!TurnContinued)
            {
                ListFollowUp.Add(Panel);
            }
            else
            {
                Map.ListActionMenuChoice.Add(Panel);
            }
        }

        internal void QueueSpellUserLanding()
        {
            if (!TurnContinued)
            {
                SpellUserNeedsLanding = true;
            }
            AddPanel(new ActionPanelSpellLanding(Map, Map.ListPlayer.IndexOf(SpellUser)));
        }

        internal void AddEffectChoice(ActionPanelSpellChoice Choice)
        {
            ListEffectChoice.Add(Choice);
        }

        internal void AddReturnPresentation(ActionPanelCreatureReturnPresentation Presentation)
        {
            if (!TurnContinued)
            {
                ListReturnPresentation.Add(Presentation);
            }
            else
            {
                Map.ListActionMenuChoice.Add(Presentation);
            }
        }

        internal void ContinueAfterEffectChoice()
        {
            ContinueTurn(ListDeathPresentation);
        }

        internal void ContinueTurn(IReadOnlyList<ActionPanelCreatureReturnPresentation> ListDeathPresentation)
        {
            if (TurnContinued)
            {
                return;
            }
            ActionPanel Root = Map.ListActionMenuChoice.GetMainPanel();
            if (ListEffectChoice.Count > 0)
            {
                this.ListDeathPresentation = ListDeathPresentation;
                int ChoiceIndex = ListEffectChoice.Count - 1;
                ActionPanelSpellChoice Choice = ListEffectChoice[ChoiceIndex];
                ListEffectChoice.RemoveAt(ChoiceIndex);
                Choice.SpellFollowUp = this;
                Map.ListActionMenuChoice.Set(new[] { Root });
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Choice);
                return;
            }

            TurnContinued = true;
            if (SpellUserNeedsLanding)
            {
                Map.ListActionMenuChoice.Set(Array.Empty<ActionPanel>());
            }
            else
            {
                Map.ListActionMenuChoice.Set(new[] { Root });
                if (Root is ActionPanelSpellCardSelectionPhase CardSelection)
                {
                    if (HandSpell != null && HandSpell.Doublecast)
                    {
                        SorcererStreetAudio.PlayCastAgain(Map);
                        CardSelection.ResumeAfterCast();
                    }
                    else
                    {
                        CardSelection.PrepareToRollDice();
                    }
                }
            }
            if (Territory != null)
            {
                Map.EndPlayerPhase();
            }

            foreach (ActionPanel Panel in ListFollowUp)
            {
                Map.ListActionMenuChoice.Add(Panel);
            }
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player Player = Map.ListPlayer[P];
                if (Player.Inventory != null && Player.ListCardInHand.Count > 6)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelDiscardCardPhase(Map, P, 6));
                }
            }
            if (ListDeathPresentation != null)
            {
                ListReturnPresentation.AddRange(ListDeathPresentation);
            }
            for (int P = ListReturnPresentation.Count - 1; P >= 0; P--)
            {
                Map.ListActionMenuChoice.Add(ListReturnPresentation[P]);
            }
        }

    }
}
