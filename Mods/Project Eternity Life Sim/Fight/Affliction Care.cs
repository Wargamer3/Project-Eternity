using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The help an active spell or action gives the saves of its patient against the afflictions it has of some types, as a treated poison.
    public sealed class AfflictionCare
    {
        // Curse, Disease or Poison, separated by |.
        private readonly string AfflictionTypes;
        // The circumstance bonus to the save, or penalty when negative.
        public readonly int CircumstanceModifier;
        // A success is a critical success.
        public readonly bool ImprovesSuccess;
        // It ends once the patient made one such save.
        public readonly bool EndsAfterSave;
        // How long the patient cured under this care resists the same affliction better. 0 for a care that leaves nothing.
        public readonly int InoculationHours;

        public AfflictionCare(string AfflictionTypes, int CircumstanceModifier, bool ImprovesSuccess, bool EndsAfterSave, int InoculationHours)
        {
            this.AfflictionTypes = AfflictionTypes;
            this.CircumstanceModifier = CircumstanceModifier;
            this.ImprovesSuccess = ImprovesSuccess;
            this.EndsAfterSave = EndsAfterSave;
            this.InoculationHours = InoculationHours;
        }

        public bool IsFor(Affliction Asset)
        {
            return Array.IndexOf(AfflictionTypes.Split('|', StringSplitOptions.TrimEntries), Asset.ImmunityType) >= 0;
        }
    }
}
