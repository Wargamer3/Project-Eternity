using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the character steps with the Step its reaction gave it outside its turn. Escape keeps it where it stands.
    public sealed class ActionPanelOverworldEncounterReactionStep : OverworldEncounterPanel
    {
        private bool HasDestination;
        private string StepError = "";

        public ActionPanelOverworldEncounterReactionStep(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterReactionStep", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            HasDestination = false;
            StepError = string.Empty;
        }

        public override void DoUpdate(GameTime Time)
        {
            ReactionStepChoice Choice = Encounter.GetReactionStep();
            if (Choice == null || Choice.Stepper != Character)
            {
                RemoveFromPanelList(this);
            }
            else if (!Choice.Stepping)
            {
                if (Owner.CancelPressed())
                {
                    Encounter.DeclineReactionStep(Character);
                    RemoveFromPanelList(this);
                }
                else
                {
                    if (PointCursor())
                    {
                        HasDestination = true;
                        StepError = string.Empty;
                    }

                    if (HasDestination && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
                    {
                        if (!Encounter.ChooseReactionStep(Character, GetCursorGroundForCharacter()))
                        {
                            StepError = Encounter.Fight.LastResult;
                        }
                    }
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ReactionStepChoice Choice = Encounter.GetReactionStep();
            if (Choice == null || Choice.Stepper != Character)
            {
                return;
            }

            TextHelper.DrawText(g, Choice.ReactionName, new Vector2(40, 48), Color.LightGray);
            if (Choice.Stepping)
            {
                TextHelper.DrawText(g, "Stepping...", new Vector2(40, 76), Color.LightGray);
                return;
            }

            TextHelper.DrawText(g, "Choose a Step destination. Enter confirms. Escape stays.", new Vector2(40, 76), Color.LightGray);
            if (!string.IsNullOrEmpty(StepError))
            {
                TextHelper.DrawText(g, StepError, new Vector2(40, 104), Color.LightGray);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterReactionStep(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
