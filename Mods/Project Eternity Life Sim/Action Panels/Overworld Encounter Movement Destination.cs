using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the character sends the hindered Stride of another creature. Escape lets the Stride go as planned.
    public sealed class ActionPanelOverworldEncounterMovementDestination : OverworldEncounterPanel
    {
        private bool HasDestination;
        private string DestinationError = "";

        public ActionPanelOverworldEncounterMovementDestination(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterMovementDestination", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            HasDestination = false;
            DestinationError = string.Empty;
        }

        public override void DoUpdate(GameTime Time)
        {
            MovementDestinationChoice Choice = Encounter.GetMovementDestinationChoice();
            if (Choice == null || Choice.Chooser != Character)
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                Encounter.KeepMovementDestination(Character);
                RemoveFromPanelList(this);
            }
            else
            {
                if (PointCursor())
                {
                    HasDestination = true;
                    DestinationError = string.Empty;
                }

                if (HasDestination && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
                {
                    if (!Encounter.ChooseMovementDestination(Character, GetCursorGroundForCharacter()))
                    {
                        DestinationError = Encounter.Fight.LastResult;
                    }
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MovementDestinationChoice Choice = Encounter.GetMovementDestinationChoice();
            if (Choice == null || Choice.Chooser != Character)
            {
                return;
            }

            TextHelper.DrawText(g, "Choose where " + Choice.Mover.Name + "'s Stride goes. Enter confirms. Escape lets it go as planned.", new Vector2(40, 48), Color.LightGray);
            if (!string.IsNullOrEmpty(DestinationError))
            {
                TextHelper.DrawText(g, DestinationError, new Vector2(40, 76), Color.LightGray);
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
            return new ActionPanelOverworldEncounterMovementDestination(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
