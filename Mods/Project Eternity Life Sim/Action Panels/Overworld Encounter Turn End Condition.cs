using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterTurnEndCondition : OverworldEncounterPanel
    {
        private string PromptName;
        private List<ActiveCondition> ListCondition;

        internal ActionPanelOverworldEncounterTurnEndCondition(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterTurnEndCondition", Owner, MapManager, Panels, Encounter, Character)
        {
            ListCondition = Encounter.GetTurnEndConditions(Character, out PromptName);
        }

        public override void OnSelect()
        {
            ListCondition = Encounter.GetTurnEndConditions(Character, out PromptName);
            ActionMenuCursor = Math.Min(ActionMenuCursor, ListCondition.Count);
        }

        public override void DoUpdate(GameTime GameTime)
        {
            if (Encounter.GetTurnEndConditionChooser() != Character || !Encounter.HasHostilePair())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                ChooseCondition(null);
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < ListCondition.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                ActiveCondition SelectedCondition = null;
                if (ActionMenuCursor < ListCondition.Count)
                {
                    SelectedCondition = ListCondition[ActionMenuCursor];
                }
                ChooseCondition(SelectedCondition);
            }
            Owner.EndKeys();
        }

        private void ChooseCondition(ActiveCondition SelectedCondition)
        {
            if (Encounter.ChooseTurnEndCondition(Character, SelectedCondition))
            {
                RemoveFromPanelList(this);
                return;
            }
            OnSelect();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, PromptName + "    End one effect or decline", new Vector2(40, 48), Color.LightGray);
            for (int C = 0; C < ListCondition.Count; C++)
            {
                ActiveCondition OfferedCondition = ListCondition[C];
                string Label = OfferedCondition.Name;
                if (OfferedCondition.Speed > 0)
                {
                    Label += "  (-" + OfferedCondition.Speed + " ft. Speed)";
                }
                else if (OfferedCondition.Actions > 0)
                {
                    Label += " " + OfferedCondition.Actions;
                }
                if (OfferedCondition.Source != null)
                {
                    Label += "  (" + OfferedCondition.Source.Name + ")";
                }
                DrawChoice(g, Label, C);
            }
            DrawChoice(g, "Decline", ListCondition.Count);
        }

        private void DrawChoice(CustomSpriteBatch g, string Label, int ChoiceIndex)
        {
            Color ChoiceColor = Color.LightGray;
            if (ChoiceIndex == ActionMenuCursor)
            {
                ChoiceColor = Color.Yellow;
            }
            TextHelper.DrawText(g, Label, new Vector2(40, 76 + ChoiceIndex * 24), ChoiceColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterTurnEndCondition(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
