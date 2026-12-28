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
    /// Chooses the target of a maneuver, then uses it, and stays open until the maneuver took effect. A maneuver that needs no target is used as soon as the panel opens.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterManeuver : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterManeuver Maneuver;
        private readonly int ActionCost;
        // The panel that aims the maneuver at a point of the ground instead of a creature, the last line of the list. Null when only creatures can be chosen.
        private readonly ActionPanel PointPanel;
        private List<PlayerCharacter> ListTarget;
        // What the spells on the character would answer to the action against each target, for those whose trigger it knows.
        private readonly List<string> ListWarning;
        // The maneuver was used on its target and hasn't reached it yet, or waits for an answer.
        private bool WaitsForResult;
        // The panel that aims at the ground is open over this one.
        private bool IsAimingAtPoint;

        public ActionPanelOverworldEncounterManeuver(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterManeuver Maneuver, int ActionCost)
            : this(Owner, MapManager, Panels, Encounter, Character, Capability, Maneuver, ActionCost, null)
        {
        }

        public ActionPanelOverworldEncounterManeuver(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterManeuver Maneuver, int ActionCost, ActionPanel PointPanel)
            : base("OverworldEncounterManeuver", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Maneuver = Maneuver;
            this.ActionCost = ActionCost;
            this.PointPanel = PointPanel;
            ListTarget = new List<PlayerCharacter>();
            ListWarning = new List<string>();
        }

        public override void OnSelect()
        {
            if (IsAimingAtPoint)
            {
                // The maneuver went to the point: there is nothing left to choose here.
                ReturnToEncounterMenu();
                return;
            }

            if (!Maneuver.NeedsTarget)
            {
                Encounter.UseManeuver(Character, Capability, Maneuver, null, ActionCost);
                ReturnToEncounterMenu();
                return;
            }

            ListTarget = Encounter.GetManeuverTargets(Character, Capability, Maneuver, ActionCost);
            ListWarning.Clear();
            CreatureAction.Kinds ActionKind = Character.Combat.GetActionKind(Capability);
            foreach (PlayerCharacter ManeuverTarget in ListTarget)
            {
                CreatureAction ConsideredAction = new CreatureAction(Encounter.Fight, Character, ActionKind, CreatureAction.Scopes.Whole, Capability, ManeuverTarget);
                ListWarning.Add(KnownSpellTriggers.GetWarning(Encounter.Fight, ConsideredAction));
            }

            ActionMenuCursor = 0;
        }

        private int GetLineCount()
        {
            if (PointPanel != null)
            {
                return ListTarget.Count + 1;
            }

            return ListTarget.Count;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            IsAimingAtPoint = false;
            if (!IsCurrent() || (!WaitsForResult && (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())))
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (WaitsForResult)
            {
                FollowResult();
                Owner.EndKeys();
                return;
            }

            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < GetLineCount())
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (GetLineCount() > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                if (ActionMenuCursor < ListTarget.Count)
                {
                    UseOnTarget(ListTarget[ActionMenuCursor]);
                }
                else
                {
                    IsAimingAtPoint = true;
                    AddToPanelListAndSelect(PointPanel);
                }
            }

            Owner.EndKeys();
        }

        private void UseOnTarget(PlayerCharacter ManeuverTarget)
        {
            if (!Encounter.UseManeuver(Character, Capability, Maneuver, ManeuverTarget, ActionCost))
            {
                ReturnToEncounterMenu();
                return;
            }

            WaitsForResult = true;
            FollowResult();
        }

        /// <summary>
        /// A maneuver that grants a Stride lets the player take it. The encounter itself asks where a maneuver moves its target.
        /// </summary>
        private void FollowResult()
        {
            if (Encounter.HasActiveSequence())
            {
                return;
            }

            RemoveFromPanelList(this);
            if (Character.Combat.GrantedStrideFeet > 0 && !Character.Combat.Immobilized && !Character.Combat.Prone)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterStride(Owner, MapManager, ListActionMenuChoice, Encounter, Character, null, true));
            }
            else if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        private void ReturnToEncounterMenu()
        {
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string CapabilityLabel = Capability.Name;
            if (ActionCost < Capability.ActionCost)
            {
                CapabilityLabel = Capability.Name + " (" + ActionCost + ")";
            }

            string Prompt = "Choose a target";
            if (WaitsForResult)
            {
                TextHelper.DrawText(g, CapabilityLabel, new Vector2(40, 48), Color.LightGray);
                return;
            }

            if (GetLineCount() == 0)
            {
                Prompt = "No available targets for this action";
            }

            TextHelper.DrawText(g, CapabilityLabel + "    " + Prompt, new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color TextColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, GetTargetLabel(ListTarget[T]) + "    " + ListWarning[T], new Vector2(40, 78 + T * 24), TextColor);
            }

            if (PointPanel != null)
            {
                Color PointColor = Color.LightGray;
                if (ActionMenuCursor == ListTarget.Count)
                {
                    PointColor = Color.Yellow;
                }

                TextHelper.DrawText(g, "A point on the ground", new Vector2(40, 78 + ListTarget.Count * 24), PointColor);
            }

            if (ActionMenuCursor < ListTarget.Count)
            {
                EncounterKnowledgeText.Draw(g, Encounter.Fight, Character, ListTarget[ActionMenuCursor], 78 + GetLineCount() * 24);
            }
        }

        /// <summary>
        /// A maneuver used on its own user, such as Escape, shows the condition it acts on.
        /// </summary>
        private string GetTargetLabel(PlayerCharacter ManeuverTarget)
        {
            if (ManeuverTarget == Character)
            {
                ActiveCondition Binding = Character.Combat.GetEscapableCondition();
                if (Binding != null)
                {
                    return Binding.Name;
                }
            }

            return ManeuverTarget.Name;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Maneuver, ActionCost, PointPanel);
        }
    }
}
