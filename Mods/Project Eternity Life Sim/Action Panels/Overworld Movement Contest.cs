using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldMovementContest : OverworldEncounterPanel
    {
        internal ActionPanelOverworldMovementContest(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldMovementContest", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime GameTime)
        {
            MovementContestChoice Choice = Encounter.GetMovementContestChoice();
            if (Choice == null || Encounter.GetMovementContestChooser() != Character)
            {
                RemoveFromPanelList(this);
                return;
            }

            if (OverworldEncounter.GetManualUser(Character) != Owner)
            {
                Owner.EndKeys();
                return;
            }

            int OptionCount = 2;
            if (Choice.ChoosingCheck)
            {
                OptionCount = Choice.Contest.ListCheck.Count;
            }

            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < OptionCount)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (Choice.ChoosingCheck)
                {
                    Encounter.ChooseMovementCheck(Character, ActionMenuCursor);
                }
                else
                {
                    Encounter.ChooseMovementContest(Character, ActionMenuCursor == 0);
                }
                MapManager.sndConfirm.Play();
                RemoveFromPanelList(this);
            }
            else if (!Choice.ChoosingCheck && (Owner.CancelPressed()))
            {
                Encounter.ChooseMovementContest(Character, false);
                MapManager.sndCancel.Play();
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MovementContestChoice Choice = Encounter.GetMovementContestChoice();
            if (Choice == null || Encounter.GetMovementContestChooser() != Character)
            {
                return;
            }

            if (OverworldEncounter.GetManualUser(Character) != Owner)
            {
                TextHelper.DrawText(g, "Waiting for " + Character.Name + ".", new Vector2(40, 48), Color.LightGray);
                return;
            }
            if (!Choice.ChoosingCheck)
            {
                TextHelper.DrawText(g, Choice.Mover.Name + " is moving away. Use " + Choice.Contest.Name + "?", new Vector2(40, 48), Color.LightGray);
                DrawOption(g, "Contest movement", 0);
                DrawOption(g, "Allow movement", 1);
                return;
            }

            TextHelper.DrawText(g, "Choose a check against DC " + Choice.Contest.Difficulty, new Vector2(40, 48), Color.LightGray);
            List<MovementContestCheck> ListCheck = Choice.Contest.ListCheck;
            for (int C = 0; C < ListCheck.Count; C++)
            {
                MovementContestCheck Check = ListCheck[C];
                int Modifier = Check.Bonus - Check.Penalty;
                DrawOption(g, Check.Name + " (" + Modifier.ToString("+0;-0;0") + ")", C);
            }
        }

        private void DrawOption(CustomSpriteBatch g, string Text, int Index)
        {
            Color TextColor = Color.LightGray;
            if (Index == ActionMenuCursor)
            {
                TextColor = Color.Yellow;
            }
            TextHelper.DrawText(g, Text, new Vector2(40, 78 + Index * 24), TextColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldMovementContest(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
