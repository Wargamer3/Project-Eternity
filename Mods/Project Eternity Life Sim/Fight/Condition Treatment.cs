using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reliefs of one treatment that the degree of its check gives, joined for a patient.
    public sealed class ConditionTreatment
    {
        private const double HoursPerDay = 24d;

        private readonly string TreatmentName;
        private readonly List<string> ListConditionName;
        private int Amount;
        private bool LowersEach;
        private bool OncePerDay;
        public bool HelpsOnePatient;

        public ConditionTreatment(string TreatmentName)
        {
            this.TreatmentName = TreatmentName;
            ListConditionName = new List<string>();
        }

        public void Add(TreatmentConditionRelief AddedRelief)
        {
            ListConditionName.AddRange(AddedRelief.ConditionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Amount = Math.Max(Amount, AddedRelief.Amount);
            LowersEach = LowersEach || AddedRelief.LowersEach;
            OncePerDay = OncePerDay || AddedRelief.OncePerDay;
            HelpsOnePatient = HelpsOnePatient || AddedRelief.HelpsOnePatient;
        }

        // Returns whether it lowered something.
        public bool ApplyTo(PlayerCharacter Patient, Skirmish Fight)
        {
            if (OncePerDay && Patient.Combat.HasTemporaryImmunity(TreatmentName))
            {
                return false;
            }

            List<ActiveCondition> ListHeldCondition = GetHeldConditions(Patient);
            if (ListHeldCondition.Count == 0)
            {
                return false;
            }

            foreach (ActiveCondition LoweredCondition in ListHeldCondition)
            {
                Lower(Patient, LoweredCondition, Fight);
            }

            if (OncePerDay)
            {
                Patient.Combat.SetTemporaryImmunity(TreatmentName, HoursPerDay);
            }

            return true;
        }

        // Each listed condition the patient has, or only the worst of them.
        private List<ActiveCondition> GetHeldConditions(PlayerCharacter Patient)
        {
            List<ActiveCondition> ListHeldCondition = new List<ActiveCondition>();
            foreach (string ConditionName in ListConditionName)
            {
                ActiveCondition HeldCondition = Patient.Combat.FindCondition(ConditionName);
                if (HeldCondition == null || ListHeldCondition.Contains(HeldCondition))
                {
                    continue;
                }

                if (LowersEach || ListHeldCondition.Count == 0)
                {
                    ListHeldCondition.Add(HeldCondition);
                }
                else if (HeldCondition.Value > ListHeldCondition[0].Value)
                {
                    ListHeldCondition[0] = HeldCondition;
                }
            }

            return ListHeldCondition;
        }

        private void Lower(PlayerCharacter Patient, ActiveCondition LoweredCondition, Skirmish Fight)
        {
            string ConditionName = LoweredCondition.Name.ToLowerInvariant();
            Patient.Combat.LowerCondition(LoweredCondition, Amount);
            ConditionRules.RefreshDrainedHitPoints(Patient);
            if (Patient.Combat.Conditions.Contains(LoweredCondition))
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText("'s ").AddCondition(ConditionName).AddText(" falls to ").AddNumber(LoweredCondition.Value).AddText("."));
                return;
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText(" is no longer ").AddCondition(ConditionName).AddText("."));
        }
    }
}
