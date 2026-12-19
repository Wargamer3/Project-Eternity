using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the run-up of a jump, when it has one, then its endpoint.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterJump : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterJump Jump;
        private bool SelectingRunUp;
        private Vector3 RunUpTarget;
        private string Prompt;

        public ActionPanelOverworldEncounterJump(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterJump Jump)
            : base("OverworldEncounterJump", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Jump = Jump;
        }

        public override void OnSelect()
        {
            SelectingRunUp = Jump.HasRunUp;
            RunUpTarget = Character.Position;
            Prompt = "Choose the jump endpoint.";
            if (SelectingRunUp)
            {
                Prompt = "Choose the takeoff point for your run-up.";
            }
        }

        public override void DoUpdate(GameTime Time)
        {
            if (!IsCurrent() || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor(null, true) && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                Vector3 Point = GetCursorGroundForCharacter();
                if (SelectingRunUp)
                {
                    RunUpTarget = Point;
                    SelectingRunUp = false;
                    Prompt = "Choose the jump endpoint.";
                }
                else if (Encounter.UseJump(Character, Capability, Jump, RunUpTarget, Point, null, false, null))
                {
                    RemoveFromPanelList(this);
                }
                else
                {
                    Prompt = Encounter.Fight.LastResult;
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + Capability.ActionCost + ")   " + Prompt, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at the map. Enter confirms. Escape cancels.", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterJump(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Jump);
        }
    }
}
