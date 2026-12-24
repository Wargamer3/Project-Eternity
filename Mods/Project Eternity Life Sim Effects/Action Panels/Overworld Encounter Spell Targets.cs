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
    /// Chooses the creatures a spell that targets several of them is cast at: each line adds or removes a creature, up to the most the spell targets with its actions,
    /// and the last line casts the spell at the ones chosen, the first one chosen as the target of the cast.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellTargets : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private readonly int MaxTargets;
        private readonly List<PlayerCharacter> ListChosenTarget;
        private List<PlayerCharacter> ListTarget;

        public ActionPanelOverworldEncounterSpellTargets(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellTargets", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            MaxTargets = SpellToCast.GetMaxTargets(ActionsSpent);
            ListChosenTarget = new List<PlayerCharacter>();
            ListTarget = new List<PlayerCharacter>();
        }

        // The panel that chooses where the spell goes: the one that chooses its weapon first for a spell cast on one, the one that then asks what its user names, this one for a
        // spell that targets several creatures with these actions, the one that draws its lines or places its areas one by one for a spell with several, the maneuver panel
        // otherwise, which also offers a point of the ground for a spell with an area.
        public static ActionPanel CreateTargetPanel(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
        {
            if (SpellToCast.NeedsWeapon(ActionsSpent))
            {
                return new ActionPanelOverworldEncounterSpellWeapon(Owner, MapManager, Panels, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
            }

            if (SpellToCast.GetNamingRules(ActionsSpent).IsRequested())
            {
                return new ActionPanelOverworldEncounterNamingTarget(Owner, MapManager, Panels, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
            }

            if (SpellToCast.GetMaxTargets(ActionsSpent) > 1)
            {
                return new ActionPanelOverworldEncounterSpellTargets(Owner, MapManager, Panels, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
            }

            if (SpellToCast.GetAnchorLineCount(ActionsSpent) > 0)
            {
                return new ActionPanelOverworldEncounterSpellLines(Owner, MapManager, Panels, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
            }

            if (SpellToCast.GetAreaCount(ActionsSpent, new List<Vector3>()) > 1)
            {
                return new ActionPanelOverworldEncounterSpellPoint(Owner, MapManager, Panels, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
            }

            CastSpellManeuver SpellManeuver = new CastSpellManeuver(SpellToCast, ActionsSpent);
            if (SpellManeuver.NeedsTarget && SpellToCast.CanAimAtPoint(ActionsSpent))
            {
                return new ActionPanelOverworldEncounterManeuver(Owner, MapManager, Panels, Encounter, Character, Capability, SpellManeuver, ActionCost,
                    new ActionPanelOverworldEncounterSpellPoint(Owner, MapManager, Panels, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost));
            }

            return new ActionPanelOverworldEncounterManeuver(Owner, MapManager, Panels, Encounter, Character, Capability, SpellManeuver, ActionCost, null);
        }

        public override void OnSelect()
        {
            ListTarget = Encounter.GetManeuverTargets(Character, Capability, new CastSpellManeuver(SpellToCast, ActionsSpent), ActionCost);
            ListChosenTarget.Clear();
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
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < ListTarget.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor < ListTarget.Count)
                {
                    ToggleTarget(ListTarget[ActionMenuCursor]);
                }
                else if (ListChosenTarget.Count >= SpellToCast.GetMinimumTargets(ActionsSpent))
                {
                    CastAtChosenTargets();
                }
            }

            Owner.EndKeys();
        }

        private void ToggleTarget(PlayerCharacter PointedTarget)
        {
            if (ListChosenTarget.Contains(PointedTarget))
            {
                ListChosenTarget.Remove(PointedTarget);
            }
            else if (ListChosenTarget.Count < MaxTargets && SpellToCast.FitsChosenTargets(Encounter.Fight, ListChosenTarget, PointedTarget, ActionsSpent))
            {
                ListChosenTarget.Add(PointedTarget);
            }

            MapManager.sndConfirm.Play();
        }

        private void CastAtChosenTargets()
        {
            Encounter.UseManeuver(Character, Capability, new CastSpellManeuver(SpellToCast, ActionsSpent, ListChosenTarget), ListChosenTarget[0], ActionCost);
            MapManager.sndConfirm.Play();
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + ActionCost + ")    Choose up to " + MaxTargets + " targets", new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T <= ListTarget.Count; T++)
            {
                Color TextColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                string Line = "Cast at " + ListChosenTarget.Count + " of " + MaxTargets + " targets";
                if (T < ListTarget.Count)
                {
                    string Mark = "[ ] ";
                    if (ListChosenTarget.Contains(ListTarget[T]))
                    {
                        Mark = "[" + (ListChosenTarget.IndexOf(ListTarget[T]) + 1) + "] ";
                    }

                    Line = Mark + ListTarget[T].Name;
                }

                TextHelper.DrawText(g, Line, new Vector2(40, 78 + T * 24), TextColor);
            }

            if (ActionMenuCursor < ListTarget.Count)
            {
                EncounterKnowledgeText.Draw(g, Encounter.Fight, Character, ListTarget[ActionMenuCursor], 78 + (ListTarget.Count + 1) * 24);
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
            return new ActionPanelOverworldEncounterSpellTargets(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
