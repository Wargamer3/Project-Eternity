using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes one of the daily choices of the character again, in a fight too, as a skill it draws from a long life. Once a day.
    public sealed class ChangeDailyChoiceEffect : ActionEffect
    {
        public const string Name = "Change Daily Choice";
        private const int DayRounds = 14400;
        private const double DayHours = 24d;

        private string _ChoiceNames = "";

        public ChangeDailyChoiceEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            bool CanAct = Encounter == null || (Encounter.CanAct(User) && User.Combat.ActionsLeft >= Capability.ActionCost);
            return CanAct && !User.Combat.HasAbilityCooldown(Capability.RelativePath) && GetDailyChoices(User).Count > 0;
        }

        private List<LevelUpChoice> GetDailyChoices(PlayerCharacter User)
        {
            List<LevelUpChoice> ListDailyChoice = new List<LevelUpChoice>();
            List<string> ListChoiceName = new List<string>(_ChoiceNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            foreach (LevelUpChoice OfferedChoice in User.DailyChoices.GetChoices())
            {
                if (ListChoiceName.Contains(OfferedChoice.Name))
                {
                    ListDailyChoice.Add(OfferedChoice);
                }
            }

            return ListDailyChoice;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            List<ActionPanel> ListOptionChoice = new List<ActionPanel>();
            foreach (LevelUpChoice DailyChoice in GetDailyChoices(User))
            {
                foreach (LevelUpChoiceOption OtherOption in DailyChoice.ListOption)
                {
                    if (OtherOption.Value != User.GetLevelUpSelection(DailyChoice.Name))
                    {
                        ListOptionChoice.Add(new ActionPanelDailyChoiceOption(Params.User, Params.RootMapContainer, Params.User.ActionHolder, User, Capability, DailyChoice, OtherOption));
                    }
                }
            }

            string Prompt = Capability.Name + "    Choose again";
            if (Encounter == null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Prompt, ListOptionChoice));
            }
            else
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, User,
                    Prompt, ListOptionChoice));
            }
        }

        // The cost is paid once the option is chosen.
        public static void ChooseOption(PlayerCharacter User, CharacterCapability Capability, LevelUpChoice DailyChoice, LevelUpChoiceOption ChosenOption)
        {
            if (User.Combat.CombatEncounter != null)
            {
                User.Combat.SpendEncounterActions(Capability.ActionCost);
                User.Combat.CombatEncounter.Fight.Report(new CombatLogLine().AddCombatant(User).AddText(" uses ").AddAction(Capability.Name).AddText(": " + ChosenOption.Label + "."));
            }

            User.DailyChoices.Change(DailyChoice, ChosenOption.Value);
            User.Combat.StartAbilityCooldown(Capability.RelativePath, DayRounds, DayHours);
        }

        // The AI has no use for another skill in a fight.
        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceNames);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ChangeDailyChoiceEffect NewEffect = new ChangeDailyChoiceEffect();
            NewEffect._ChoiceNames = BR.ReadString();
            return NewEffect;
        }

        #region Properties

        [Category("Daily Choice")]
        [Description("Names of the daily choices it can make again, separated by |.")]
        [DefaultValue("")]
        public string ChoiceNames
        {
            get
            {
                return _ChoiceNames;
            }

            set
            {
                _ChoiceNames = value;
            }
        }

        #endregion
    }
}
