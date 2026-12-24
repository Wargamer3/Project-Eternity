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
    /// Names an action of the target of a spell being cast, one line each: a Strike, a Stride, and what the target used in this fight.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterNamedAction : OverworldEncounterPanel
    {
        private readonly SpellNamingChoice Choice;
        private List<NamedAction> ListAction;

        public ActionPanelOverworldEncounterNamedAction(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, SpellNamingChoice Choice)
            : base("OverworldEncounterNamedAction", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Choice = Choice;
            ListAction = new List<NamedAction>();
        }

        public override void OnSelect()
        {
            ListAction = Choice.GetRules().GetActionChoices(Choice.Target);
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
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < ListAction.Count - 1)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ListAction.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                MapManager.sndConfirm.Play();
                NameAction(ListAction[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        private void NameAction(NamedAction ChosenAction)
        {
            RemoveFromPanelList(this);
            SpellNamingChoice NamedChoice = Choice.CreateWithAction(ChosenAction);
            if (NamedChoice.GetRules().MaxCreatures > 0)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterNamedCreature(Owner, MapManager, ListActionMenuChoice, Encounter, Character, NamedChoice));
                return;
            }

            NamedChoice.Cast(Encounter, Character, new List<PlayerCharacter>());
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Which action?";
            if (ListAction.Count == 0)
            {
                Prompt = "It used no action in this fight that the spell can name";
            }

            TextHelper.DrawText(g, Choice.GetTitle(Encounter) + Prompt, new Vector2(40, 48), Color.LightGray);
            for (int A = 0; A < ListAction.Count; A++)
            {
                Color TextColor = Color.LightGray;
                if (A == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListAction[A].Name, new Vector2(40, 78 + A * 24), TextColor);
            }

            EncounterKnowledgeText.Draw(g, Encounter.Fight, Character, Choice.Target, 78 + ListAction.Count * 24);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterNamedAction(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Choice);
        }
    }
}
