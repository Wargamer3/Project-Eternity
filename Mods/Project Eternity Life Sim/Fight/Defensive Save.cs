namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A saving throw the defender may reroll. Skirmish.RollDefensiveSave makes it; its result is read once the defender has chosen, which HasResult says.
    /// </summary>
    public sealed class DefensiveSave
    {
        public readonly int DC;
        private readonly PlayerCharacter Defender;
        private readonly string Save;
        private readonly int Natural;
        private readonly int Bonus;
        private readonly int Penalty;
        private readonly int EffectStatusBonus;
        private readonly SavingThrowResult OriginalResult;
        // Null when the defender has no reroll to choose.
        private readonly DefensiveRollChoice RerollChoice;

        public DefensiveSave(PlayerCharacter Defender, string Save, int Natural, int Bonus, int Penalty, int DC, int EffectStatusBonus,
            SavingThrowResult OriginalResult, DefensiveRollChoice RerollChoice)
        {
            this.Defender = Defender;
            this.Save = Save;
            this.Natural = Natural;
            this.Bonus = Bonus;
            this.Penalty = Penalty;
            this.DC = DC;
            this.EffectStatusBonus = EffectStatusBonus;
            this.OriginalResult = OriginalResult;
            this.RerollChoice = RerollChoice;
        }

        public bool HasResult()
        {
            return RerollChoice == null || RerollChoice.Completed;
        }

        public SavingThrowResult GetResult()
        {
            if (RerollChoice == null || RerollChoice.SelectedNatural == Natural)
            {
                return OriginalResult;
            }

            return Defender.Combat.GetSaveResult(Save, RerollChoice.SelectedNatural, Bonus, Penalty, DC, EffectStatusBonus);
        }
    }
}
