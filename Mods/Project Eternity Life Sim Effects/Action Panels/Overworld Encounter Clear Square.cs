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
    /// Chooses the square of a spell's zone the character clears with an Interact action, among those adjacent to it: up and down go through them, the chosen one is
    /// outlined on the ground, and confirming clears it. Escape declines.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterClearSquare : OverworldEncounterPanel
    {
        private static readonly Color ChosenColor = new Color(255, 220, 80, 220);

        private readonly CharacterCapability Capability;
        private readonly int ActionCost;
        private List<SpellZoneSquareTarget> ListTarget;

        public ActionPanelOverworldEncounterClearSquare(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, int ActionCost)
            : base("OverworldEncounterClearSquare", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ActionCost = ActionCost;
            ListTarget = new List<SpellZoneSquareTarget>();
        }

        public override void OnSelect()
        {
            ListTarget = SpellZoneClearing.GetInteractTargets(Encounter.Fight, Character);
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListTarget.Count - 1));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || ListTarget.Count == 0 || Owner.CancelPressed())
            {
                CloseChoice();
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListTarget.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                SpellZoneClearing.ClearWithInteract(Encounter, Character, Capability, ListTarget[ActionMenuCursor], ActionCost);
                MapManager.sndConfirm.Play();
                CloseChoice();
            }

            if (ListTarget.Count > 0)
            {
                EncounterSpellZoneOutlines.AddSquare(ListTarget[ActionMenuCursor], MapManager, ChosenColor);
            }

            Owner.EndKeys();
        }

        private void CloseChoice()
        {
            RemoveFromPanelList(this);
            if (IsCurrent() && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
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
            return new ActionPanelOverworldEncounterClearSquare(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ActionCost);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + ActionCost + ")   Choose a square to clear", new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color ChoiceColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    ChoiceColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListTarget[T].Zone.SourceSpell.CastSpell.Name + ": square " + (T + 1), new Vector2(40, 72 + T * 24), ChoiceColor);
            }
        }
    }
}
