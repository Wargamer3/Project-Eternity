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
    /// Chooses the target of a spell whose user then names an action of that target, or creatures.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterNamingTarget : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private List<PlayerCharacter> ListTarget;

        public ActionPanelOverworldEncounterNamingTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterNamingTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            ListTarget = Encounter.GetManeuverTargets(Character, Capability, new CastSpellManeuver(SpellToCast, ActionsSpent), ActionCost);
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
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < ListTarget.Count - 1)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ListTarget.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                MapManager.sndConfirm.Play();
                AskForNames(ListTarget[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        private void AskForNames(PlayerCharacter Target)
        {
            RemoveFromPanelList(this);
            SpellNamingChoice Choice = new SpellNamingChoice(Capability, SpellToCast, ActionsSpent, ActionCost, Target, null);
            if (Choice.GetRules().NamesAction)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterNamedAction(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Choice));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelOverworldEncounterNamedCreature(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Choice));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Choose a target";
            if (ListTarget.Count == 0)
            {
                Prompt = "No available targets for this action";
            }

            TextHelper.DrawText(g, Capability.Name + " (" + ActionCost + ")    " + Prompt, new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color TextColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, Encounter.GetTurnName(ListTarget[T]), new Vector2(40, 78 + T * 24), TextColor);
            }

            if (ActionMenuCursor < ListTarget.Count)
            {
                EncounterKnowledgeText.Draw(g, Encounter.Fight, Character, ListTarget[ActionMenuCursor], 78 + ListTarget.Count * 24);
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
            return new ActionPanelOverworldEncounterNamingTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
