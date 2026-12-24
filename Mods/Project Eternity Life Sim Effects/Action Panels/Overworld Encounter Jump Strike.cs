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
    /// <summary>
    /// Chooses the run-up of a jump that ends with a Strike, when it has one, then its endpoint and the height of that endpoint. Once the jump ends, chooses the foe to Strike.
    /// A jump with several Strikes asks for their foes itself as it goes (EncounterJumpStrikes).
    /// </summary>
    public sealed class ActionPanelOverworldEncounterJumpStrike : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterJump Jump;
        private readonly EncounterJumpStrike JumpStrike;
        private readonly JumpLandingProtection LandingProtection;
        private bool SelectingRunUp;
        private Vector3 RunUpTarget;
        private string Prompt;
        private int AirHeightFeet;
        private EncounterJumpStep JumpStep;
        private List<PlayerCharacter> ListStrikeTarget;

        public ActionPanelOverworldEncounterJumpStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterJump Jump, EncounterJumpStrike JumpStrike, JumpLandingProtection LandingProtection)
            : base("OverworldEncounterJumpStrike", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Jump = Jump;
            this.JumpStrike = JumpStrike;
            this.LandingProtection = LandingProtection;
            ListStrikeTarget = new List<PlayerCharacter>();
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
                if (JumpStep != null)
                {
                    JumpStep.DeclineStrike();
                }

                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (JumpStep != null)
            {
                UpdateStrikeChoice();
                Owner.EndKeys();
                return;
            }

            if (!SelectingRunUp)
            {
                if (Owner.KeyPressed(Keys.PageUp) || ActiveInputManager.InputRButtonPressed())
                {
                    AirHeightFeet++;
                }
                else if (AirHeightFeet > 0 && (Owner.KeyPressed(Keys.PageDown) || ActiveInputManager.InputLButtonPressed()))
                {
                    AirHeightFeet--;
                }
            }

            if (PointCursor(null, true) && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                Vector3 Point = GetCursorGroundForCharacter();
                if (SelectingRunUp)
                {
                    RunUpTarget = Point;
                    SelectingRunUp = false;
                    Prompt = "Choose the jump endpoint.";
                }
                else
                {
                    Point.Z += PracticeMath.ToUnits(AirHeightFeet);
                    StartJump(Point);
                }
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// The panel stays open while the jump is in flight, to ask for the foe to Strike when the jump ends.
        /// </summary>
        private void StartJump(Vector3 Endpoint)
        {
            if (!Encounter.UseJump(Character, Capability, Jump, RunUpTarget, Endpoint, JumpStrike, true, LandingProtection))
            {
                Prompt = Encounter.Fight.LastResult;
                return;
            }

            JumpStep = Encounter.GetActiveJump(Character);
            Prompt = "Jumping...";
            if (JumpStep == null || JumpStrike.StrikeCount > 1)
            {
                RemoveFromPanelList(this);
            }
        }

        private void UpdateStrikeChoice()
        {
            if (Encounter.GetActiveJump(Character) != JumpStep)
            {
                RemoveFromPanelList(this);
                return;
            }

            if (!JumpStep.WaitingForStrike)
            {
                return;
            }

            ListStrikeTarget = JumpStep.GetStrikeTargets();
            ActionMenuCursor = Math.Min(ActionMenuCursor, ListStrikeTarget.Count);
            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < ListStrikeTarget.Count)
            {
                ActionMenuCursor++;
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                // The line after the last foe skips the Strike.
                PlayerCharacter StrikeTarget = null;
                if (ActionMenuCursor < ListStrikeTarget.Count)
                {
                    StrikeTarget = ListStrikeTarget[ActionMenuCursor];
                }

                if (JumpStep.CompleteStrike(StrikeTarget))
                {
                    RemoveFromPanelList(this);
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (JumpStep != null && JumpStep.WaitingForStrike)
            {
                TextHelper.DrawText(g, "Choose a foe to Strike, or skip the Strike.", new Vector2(40, 48), Color.LightGray);
                for (int T = 0; T <= ListStrikeTarget.Count; T++)
                {
                    string Choice = "Skip Strike";
                    if (T < ListStrikeTarget.Count)
                    {
                        Choice = ListStrikeTarget[T].Name;
                    }

                    Color ChoiceColor = Color.LightGray;
                    if (T == ActionMenuCursor)
                    {
                        ChoiceColor = Color.Yellow;
                    }

                    TextHelper.DrawText(g, Choice, new Vector2(40, 76 + T * 24), ChoiceColor);
                }

                return;
            }

            TextHelper.DrawText(g, Capability.Name + " (" + Capability.ActionCost + ")   " + Prompt, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at the map. Enter confirms. Escape cancels.", new Vector2(40, 76), Color.LightGray);
            if (!SelectingRunUp && JumpStep == null)
            {
                TextHelper.DrawText(g, "Height above surface: " + AirHeightFeet + " ft (Page Up / Page Down or triggers)", new Vector2(40, 100), Color.LightGray);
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
            return new ActionPanelOverworldEncounterJumpStrike(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Jump, JumpStrike, LandingProtection);
        }
    }
}
