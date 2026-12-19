using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the destination of a Step.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterStep : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterStep Step;
        private readonly int ActionCost;
        private bool HasDestination;

        public ActionPanelOverworldEncounterStep(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterStep Step, int ActionCost)
            : base("OverworldEncounterStep", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Step = Step;
            this.ActionCost = ActionCost;
        }

        public override void OnSelect()
        {
            Encounter.Fight.LastResult = "Choose a clear destination within " + Step.GetDistance(Character) + " feet.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor())
            {
                HasDestination = true;
            }

            if (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
            }
            else if (HasDestination && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                if (Encounter.UseStep(Character, Capability, Step, GetCursorGroundForCharacter(), ActionCost))
                {
                    RemoveFromPanelList(this);
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at a destination. Enter confirms; Escape returns.", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterStep(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Step, ActionCost);
        }
    }
}
