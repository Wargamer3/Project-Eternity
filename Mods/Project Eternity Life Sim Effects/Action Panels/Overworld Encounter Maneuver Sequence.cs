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
    /// An activity such as Mixed Maneuver: two different maneuvers of a list for the cost of the activity.
    /// Each maneuver is a basic action activated through its own capability, which opens its own panels.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterManeuverSequence : OverworldEncounterPanel
    {
        private const int ManeuverCount = 2;

        private readonly CharacterCapability Capability;
        private readonly List<CharacterCapability> ListManeuverCapability;
        private readonly bool DefersAttackPenalty;
        private readonly List<CharacterCapability> ListUsedManeuver;
        private List<CharacterCapability> ListAvailableManeuver;
        private EncounterActivity Activity;
        private CharacterCapability ActivatedManeuver;
        private int UsedActionCountBeforeActivation;

        public ActionPanelOverworldEncounterManeuverSequence(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, List<CharacterCapability> ListManeuverCapability, bool DefersAttackPenalty)
            : base("OverworldEncounterManeuverSequence", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ListManeuverCapability = ListManeuverCapability;
            this.DefersAttackPenalty = DefersAttackPenalty;
            ListUsedManeuver = new List<CharacterCapability>();
            ListAvailableManeuver = new List<CharacterCapability>();
        }

        /// <summary>
        /// The panels of a maneuver select this panel again when they close: the activity only starts the first time.
        /// </summary>
        public override void OnSelect()
        {
            if (Activity == null)
            {
                Activity = Encounter.StartActivity(Character, Capability, DefersAttackPenalty);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                CloseSequence();
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (Encounter.IsMoving(Character) || Encounter.HasActiveSequence() || Encounter.IsChoosingDisplacement(Owner))
            {
                Owner.EndKeys();
                return;
            }

            RecordActivatedManeuver();
            if (Activity.UsedActionCount >= ManeuverCount)
            {
                CloseSequence();
                Owner.EndKeys();
                return;
            }

            ListAvailableManeuver = GetAvailableManeuvers();
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListAvailableManeuver.Count - 1));
            if (ListAvailableManeuver.Count == 0)
            {
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddText("No other maneuver is available."));
                CloseSequence();
            }
            else if (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                CloseSequence();
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListAvailableManeuver.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                ActivateManeuver(ListAvailableManeuver[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// The activated maneuver was used when the activity counted one more basic action. The player may also have left its panels without using it.
        /// </summary>
        private void RecordActivatedManeuver()
        {
            if (ActivatedManeuver != null && Activity.UsedActionCount > UsedActionCountBeforeActivation)
            {
                ListUsedManeuver.Add(ActivatedManeuver);
            }

            ActivatedManeuver = null;
        }

        private List<CharacterCapability> GetAvailableManeuvers()
        {
            List<CharacterCapability> ListManeuver = new List<CharacterCapability>();
            foreach (CharacterCapability ManeuverCapability in ListManeuverCapability)
            {
                if (!ListUsedManeuver.Contains(ManeuverCapability) && GetMenuEffect(ManeuverCapability) != null)
                {
                    ListManeuver.Add(ManeuverCapability);
                }
            }

            return ListManeuver;
        }

        /// <summary>
        /// The effect of a basic action that the encounter menu would offer now, or null when it offers none.
        /// </summary>
        private ActionEffect GetMenuEffect(CharacterCapability ManeuverCapability)
        {
            ManeuverCapability.Init(Character.SharedMapContex);
            foreach (ActionEffect ManeuverEffect in ManeuverCapability.ListActionEffect)
            {
                if (ManeuverEffect.CanActivate(ManeuverCapability))
                {
                    return ManeuverEffect;
                }
            }

            return null;
        }

        private void ActivateManeuver(CharacterCapability ManeuverCapability)
        {
            ActivatedManeuver = ManeuverCapability;
            UsedActionCountBeforeActivation = Activity.UsedActionCount;
            GetMenuEffect(ManeuverCapability).ActivateFromMenu(ManeuverCapability);
        }

        private void CloseSequence()
        {
            Encounter.EndActivity(Activity);
            RemoveFromPanelList(this);
            if (IsCurrent() && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        protected override void OnCancelPanel()
        {
            Encounter.EndActivity(Activity);
            base.OnCancelPanel();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterManeuverSequence(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ListManeuverCapability, DefersAttackPenalty);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Encounter.IsMoving(Character) || Activity.UsedActionCount >= ManeuverCount)
            {
                TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
                return;
            }

            TextHelper.DrawText(g, Capability.Name + "    Choose maneuver " + (Activity.UsedActionCount + 1) + " of " + ManeuverCount, new Vector2(40, 48), Color.LightGray);
            for (int M = 0; M < ListAvailableManeuver.Count; M++)
            {
                Color ChoiceColor = Color.LightGray;
                if (M == ActionMenuCursor)
                {
                    ChoiceColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListAvailableManeuver[M].Name, new Vector2(40, 72 + M * 24), ChoiceColor);
            }
        }
    }
}
