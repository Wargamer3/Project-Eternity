namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a treatment does to the conditions of its patient on the degree of its check. The reliefs of the same treatment work together: they lower one condition among all
    // they list, by the best of their amounts.
    public sealed class TreatmentConditionRelief
    {
        public readonly string When;
        public readonly string TreatmentName;
        // Separated by |.
        public readonly string ConditionNames;
        public readonly int Amount;
        // It lowers each of the conditions instead of one.
        public readonly bool LowersEach;
        // A patient gets it once a day.
        public readonly bool OncePerDay;
        // Only the first patient of the cast gets it.
        public readonly bool HelpsOnePatient;

        public TreatmentConditionRelief(string When, string TreatmentName, string ConditionNames, int Amount, bool LowersEach, bool OncePerDay, bool HelpsOnePatient)
        {
            this.When = When;
            this.TreatmentName = TreatmentName;
            this.ConditionNames = ConditionNames;
            this.Amount = Amount;
            this.LowersEach = LowersEach;
            this.OncePerDay = OncePerDay;
            this.HelpsOnePatient = HelpsOnePatient;
        }
    }
}
