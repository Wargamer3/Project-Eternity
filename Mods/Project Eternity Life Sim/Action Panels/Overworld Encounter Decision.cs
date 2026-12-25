using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterDecision : OverworldEncounterPanel
    {
        private readonly EncounterDecision Decision;

        internal ActionPanelOverworldEncounterDecision(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterDecision", Owner, MapManager, Panels, Encounter, Character)
        {
            Decision = Encounter.GetEncounterDecision();
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime Time)
        {
            if (Decision != Encounter.GetEncounterDecision())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Encounter.CompleteEncounterDecision(Decision, false);
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                MoveCursor(-1);
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                MoveCursor(1);
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                RemoveFromPanelList(this);
                if (ActionMenuCursor < Decision.ListAcceptLabel.Count)
                {
                    Encounter.AcceptEncounterDecision(Decision, ActionMenuCursor);
                }
                else
                {
                    Encounter.CompleteEncounterDecision(Decision, false);
                }
            }

            Owner.EndKeys();
        }

        // The ways to accept, then the one to decline.
        private void MoveCursor(int Lines)
        {
            int LineCount = Decision.ListAcceptLabel.Count + 1;
            ActionMenuCursor = (ActionMenuCursor + Lines + LineCount) % LineCount;
            MapManager.sndSelection.Play();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            TextHelper.DrawText(Batch, Decision.Prompt, new Vector2(40, 48), Color.LightGray);
            for (int L = 0; L < Decision.ListAcceptLabel.Count; L++)
            {
                DrawLine(Batch, Decision.ListAcceptLabel[L], L);
            }

            DrawLine(Batch, Decision.DeclineLabel, Decision.ListAcceptLabel.Count);
        }

        private void DrawLine(CustomSpriteBatch Batch, string Label, int LineIndex)
        {
            Color LineColor = Color.White;
            if (LineIndex == ActionMenuCursor)
            {
                LineColor = Color.Yellow;
            }

            TextHelper.DrawText(Batch, Label, new Vector2(40, 76 + LineIndex * 24), LineColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterDecision(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
