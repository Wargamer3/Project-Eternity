using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellCastFollowUp
    {
        private readonly SorcererStreetMap Map;
        public readonly List<ActionPanel> ListPanelAfterSpell;
        public readonly List<ActionPanelCreatureReturnAnimation> ListReturnAnimation;
        public readonly List<ActionPanelSpellChoice> ListEffectChoice;
        public ActionPanelSystemMessage EndMessage;//Shown before the other results of the spell.
        public bool SpellEnded;

        public SpellCastFollowUp(SorcererStreetMap Map)
        {
            this.Map = Map;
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
