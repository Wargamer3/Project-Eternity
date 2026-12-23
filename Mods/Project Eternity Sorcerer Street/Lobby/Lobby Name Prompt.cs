using System.Collections.Generic;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyNamePrompt
    {
        private enum PromptSteps { Typing, Confirming, NameUsed, Finished, Cancelled }

        private const int YesChoice = 0;
        private const int NoChoice = 1;
        private const int AdjustChoice = 2;

        private readonly LobbyKeyboard NameKeyboard;
        private readonly string ConfirmationText;
        private readonly List<string> ListUsedName;
        private readonly LobbyQuestionBox QuestionBox;

        private PromptSteps PromptStep;
        public string ChosenName;

        public LobbyNamePrompt(string KeyboardTitle, string Description, string ConfirmationText, List<string> ListUsedName, string DefaultName, LobbyQuestionBox QuestionBox)
        {
            NameKeyboard = new LobbyKeyboard(KeyboardTitle, Description);
            this.ConfirmationText = ConfirmationText;
            this.ListUsedName = ListUsedName;
            this.QuestionBox = QuestionBox;
            ChosenName = DefaultName;

            ShowKeyboard();
        }

        private void ShowKeyboard()
        {
            NameKeyboard.Open(ChosenName);
            PromptStep = PromptSteps.Typing;
        }

        public bool IsFinished()
        {
            return PromptStep == PromptSteps.Finished;
        }

        public bool IsCancelled()
        {
            return PromptStep == PromptSteps.Cancelled;
        }

        public void Update()
        {
            switch (PromptStep)
            {
                case PromptSteps.Typing:
                    ReadTypedName();
                    break;

                case PromptSteps.Confirming:
                    QuestionBox.Update();
                    if (QuestionBox.ChosenIndex == YesChoice)
                    {
                        PromptStep = PromptSteps.Finished;
                    }
                    else if (QuestionBox.ChosenIndex == NoChoice)
                    {
                        PromptStep = PromptSteps.Cancelled;
                    }
                    else if (QuestionBox.ChosenIndex == AdjustChoice)
                    {
                        ShowKeyboard();
                    }
                    break;

                case PromptSteps.NameUsed:
                    QuestionBox.Update();
                    if (QuestionBox.ChosenIndex != LobbyQuestionBox.NothingChosen)
                    {
                        ShowKeyboard();
                    }
                    break;
            }
        }

        private void ReadTypedName()
        {
            NameKeyboard.Update();
            if (!NameKeyboard.IsClosed())
            {
                return;
            }

            if (NameKeyboard.WasCancelled())
            {
                PromptStep = PromptSteps.Cancelled;
                return;
            }

            ChosenName = NameKeyboard.GetText();
            if (ChosenName.Length == 0)
            {
                ShowKeyboard();
                return;
            }

            if (ListUsedName.Contains(ChosenName))
            {
                QuestionBox.Ask("The name\n\"" + ChosenName + "\"\nis already used.", 0);
                QuestionBox.ListChoice.Add("Adjust the name");
                PromptStep = PromptSteps.NameUsed;
                return;
            }

            QuestionBox.Ask(ConfirmationText + "\n\"" + ChosenName + "\"\nIs that correct?", NoChoice);
            QuestionBox.ListChoice.Add("Yes");
            QuestionBox.ListChoice.Add("No");
            QuestionBox.ListChoice.Add("Adjust the name");
            PromptStep = PromptSteps.Confirming;
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (PromptStep == PromptSteps.Confirming || PromptStep == PromptSteps.NameUsed)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
