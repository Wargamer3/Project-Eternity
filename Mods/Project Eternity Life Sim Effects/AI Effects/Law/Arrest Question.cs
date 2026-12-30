using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a guard asks someone the town looks for: to pay, to come along, or to refuse.
    public sealed class ArrestQuestion
    {
        public readonly PlayerCharacter Guard;
        public readonly PlayerCharacter Suspect;
        private readonly TownRecord Town;
        private PlayerOverseer AskedPlayer;
        private ActionPanel QuestionPanel;
        public bool IsAnswered;

        public ArrestQuestion(PlayerCharacter Guard, PlayerCharacter Suspect)
        {
            this.Guard = Guard;
            this.Suspect = Suspect;
            Town = GuardRules.GetTown(Guard);
        }

        public void Ask()
        {
            foreach (PlayerOverseer LocalPlayer in TownLife.Game.ListLocalPlayer)
            {
                if (LocalPlayer.ListControlledCharacter.Contains(Suspect))
                {
                    AskedPlayer = LocalPlayer;
                }
            }

            int Fine = GuardRules.GetFine(Guard, Suspect);
            NavMapGameManager MapManager = TownLife.Game;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            if (HouseholdPurse.CanPay(Suspect, Fine))
            {
                ListChoice.Add(new ActionPanelArrestChoice(AskedPlayer, MapManager, AskedPlayer.ActionHolder, this, ArrestAnswers.Pay, "Pay " + Fine + " coins"));
            }

            ListChoice.Add(new ActionPanelArrestChoice(AskedPlayer, MapManager, AskedPlayer.ActionHolder, this, ArrestAnswers.Surrender,
                "Come along: " + WorldTimeText.GetText(Arrest.GetHours(Fine)) + " in a cell"));
            ListChoice.Add(new ActionPanelArrestChoice(AskedPlayer, MapManager, AskedPlayer.ActionHolder, this, ArrestAnswers.Refuse, "Refuse"));
            QuestionPanel = new ActionPanelExplorationChoice(AskedPlayer, MapManager, AskedPlayer.ActionHolder, Guard.Name + ": halt! " + Town.Name + " wants " + Fine + " coins from you.", ListChoice);
            AskedPlayer.ActionHolder.AddToPanelListAndSelect(QuestionPanel);
        }

        // False once the player closed the question without an answer.
        public bool IsShown()
        {
            return AskedPlayer.ActionHolder.GetActionPanels().Contains(QuestionPanel);
        }

        public void Answer(ArrestAnswers ChosenAnswer)
        {
            if (IsAnswered)
            {
                return;
            }

            IsAnswered = true;
            switch (ChosenAnswer)
            {
                case ArrestAnswers.Pay:
                    Arrest.Pay(Suspect, Guard);
                    break;

                case ArrestAnswers.Surrender:
                    Arrest.Jail(Suspect, Guard);
                    break;

                default:
                    Arrest.Resist(Suspect, Guard);
                    break;
            }
        }

        public void Refuse()
        {
            if (IsShown())
            {
                AskedPlayer.ActionHolder.Remove(QuestionPanel);
            }

            Answer(ArrestAnswers.Refuse);
        }
    }
}
