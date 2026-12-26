using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much faster than usual the successes of a creature bring down an affliction it has.
    public sealed class AfflictionRecovery
    {
        private readonly string SaveName;
        // Curse, Disease or Poison, separated by |.
        private readonly string AfflictionTypes;
        public readonly int AddedStages;

        public AfflictionRecovery(string SaveName, string AfflictionTypes, int AddedStages)
        {
            this.SaveName = SaveName;
            this.AfflictionTypes = AfflictionTypes;
            this.AddedStages = AddedStages;
        }

        public bool IsFor(Affliction Asset)
        {
            return Asset.Save == SaveName && Array.IndexOf(AfflictionTypes.Split('|', StringSplitOptions.TrimEntries), Asset.ImmunityType) >= 0;
        }
    }
}
