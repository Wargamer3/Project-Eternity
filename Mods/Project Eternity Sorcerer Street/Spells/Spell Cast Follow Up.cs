using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The panels the effects of a spell keep for after the spell. Once the spell ended, a panel is added to the turn right away.</summary>
    public sealed class SpellCastFollowUp
    {
        private readonly SorcererStreetMap Map;
        private readonly Player SpellUser;
        public readonly List<ActionPanel> ListPanelAfterSpell;
        public readonly List<ActionPanelCreatureReturnAnimation> ListReturnAnimation;
        public readonly List<ActionPanelSpellChoice> ListEffectChoice;
        public bool SpellUserNeedsLanding;
        public bool SpellEnded;

        public SpellCastFollowUp(SorcererStreetMap Map, Player SpellUser)
        {
            this.Map = Map;
            this.SpellUser = SpellUser;
            ListPanelAfterSpell = new List<ActionPanel>();
            ListReturnAnimation = new List<ActionPanelCreatureReturnAnimation>();
            ListEffectChoice = new List<ActionPanelSpellChoice>();
        }

        public void AddPanel(ActionPanel Panel)
        {
            if (!SpellEnded)
            {
                ListPanelAfterSpell.Add(Panel);
            }
            else
            {
                Map.ListActionMenuChoice.Add(Panel);
            }
        }

        public void QueueSpellUserLanding()
        {
            if (!SpellEnded)
            {
                SpellUserNeedsLanding = true;
            }

            AddPanel(new ActionPanelSpellLanding(Map, Map.ListPlayer.IndexOf(SpellUser)));
        }

        public void AddEffectChoice(ActionPanelSpellChoice Choice)
        {
            ListEffectChoice.Add(Choice);
        }

        public void AddReturnAnimation(ActionPanelCreatureReturnAnimation ReturnAnimation)
        {
            if (!SpellEnded)
            {
                ListReturnAnimation.Add(ReturnAnimation);
            }
            else
            {
                Map.ListActionMenuChoice.Add(ReturnAnimation);
            }
        }
    }
}
