using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The choices of its features a character can make again while it plays, as the feat its flexibility gives it each day. The traits and feats of the character allow them
    // again each time they are read (PlayerCharacter.ApplyTraitUnlockables). Once made, a choice can change after some hours, or after the next daily preparations.
    public sealed class DailyChoices
    {
        private const string WaitKeyPrefix = "Daily Choice: ";

        private readonly PlayerCharacter Owner;
        private readonly Dictionary<string, double> DicWaitHoursByChoiceName;

        public DailyChoices(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            DicWaitHoursByChoiceName = new Dictionary<string, double>();
        }

        public void Clear()
        {
            DicWaitHoursByChoiceName.Clear();
        }

        // The shortest wait counts for a choice allowed several times. Infinite until the next daily preparations.
        public void Allow(string ChoiceName, double WaitHours)
        {
            double KnownWaitHours;
            if (!DicWaitHoursByChoiceName.TryGetValue(ChoiceName, out KnownWaitHours) || WaitHours < KnownWaitHours)
            {
                DicWaitHoursByChoiceName[ChoiceName] = WaitHours;
            }
        }

        // Each with the option it was made for: PlayerCharacter.GetLevelUpChoice lists the others.
        public List<LevelUpChoice> GetChoices()
        {
            List<LevelUpChoice> ListChoice = new List<LevelUpChoice>();
            foreach (LevelUpChoice OfferedChoice in Owner.GetOfferedLevelUpChoices())
            {
                if (DicWaitHoursByChoiceName.ContainsKey(OfferedChoice.Name))
                {
                    ListChoice.Add(OfferedChoice);
                }
            }

            return ListChoice;
        }

        // Not in a fight, nor before the wait is over.
        public bool CanChange(LevelUpChoice DailyChoice)
        {
            return Owner.Combat.CombatEncounter == null && !Owner.Combat.HasTemporaryImmunity(WaitKeyPrefix + DailyChoice.Name);
        }

        public void Change(LevelUpChoice DailyChoice, string Selection)
        {
            Owner.SetLevelUpSelection(DailyChoice, Selection);
            Owner.UpdateStats();
            Owner.Combat.SetTemporaryImmunity(WaitKeyPrefix + DailyChoice.Name, DicWaitHoursByChoiceName[DailyChoice.Name]);
        }
    }
}
