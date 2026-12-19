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
    /// Chooses the target of a maneuver, then uses it. A maneuver that needs no target is used as soon as the panel opens.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterManeuver : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterManeuver Maneuver;
        private readonly int ActionCost;
        private List<PlayerCharacter> ListTarget;

        public ActionPanelOverworldEncounterManeuver(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterManeuver Maneuver, int ActionCost)
            : base("OverworldEncounterManeuver", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Maneuver = Maneuver;
            this.ActionCost = ActionCost;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            if (!Maneuver.NeedsTarget)
            {
                Encounter.UseManeuver(Character, Capability, Maneuver, null, ActionCost);
                ReturnToEncounterMenu();
                return;
            }

            ListTarget = Encounter.GetManeuverTargets(Character, Capability, Maneuver, ActionCost);
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListTarget.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ListTarget.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                UseOnTarget(ListTarget[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// A maneuver that moves its target lets the player choose where, and a maneuver that grants a Stride lets the player take it.
        /// </summary>
        private void UseOnTarget(PlayerCharacter ManeuverTarget)
        {
            if (!Encounter.UseManeuver(Character, Capability, Maneuver, ManeuverTarget, ActionCost))
            {
                ReturnToEncounterMenu();
                return;
            }

            RemoveFromPanelList(this);
            if (Encounter.HasDisplacementChoice() && (Encounter.DisplacementChooser() == Character || Encounter.DisplacementChooser().SharedMapContex.User == Owner))
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterDisplacement(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
            }
            else if (Character.Combat.GrantedStrideFeet > 0 && !Character.Combat.Immobilized && !Character.Combat.Prone)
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
            if (ListTarget.Count == 0)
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

                TextHelper.DrawText(g, GetTargetLabel(ListTarget[T]), new Vector2(40, 78 + T * 24), TextColor);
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
            return new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Maneuver, ActionCost);
        }
    }
}
