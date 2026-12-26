using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI expects of the actions whose check is made for a patient, as Battle Medicine.
    public static class TreatmentAI
    {
        // From how many of the 20 natural rolls the AI finds a check worth trying only to keep a dying ally alive.
        private const int LeastStabilizingNaturals = 10;

        // The option that gives back the most Hit Points by the odds of its check, or the first one when none does.
        public static string GetBestChoiceAI(CastableSpell SpellToCast, List<string> ListCastChoice)
        {
            string BestChoice = ListCastChoice[0];
            if (!SpellToCast.CastSpell.IsAction() || ListCastChoice.Count == 1)
            {
                return BestChoice;
            }

            int MostHealing = 0;
            foreach (string CastChoice in ListCastChoice)
            {
                CastableSpell ChosenSpell = SpellToCast.CreateWithChoice(CastChoice);
                LifeSimSpellCastContext SpellCastContext = ChosenSpell.Prepare(ChosenSpell.GetCastRank(), ChosenSpell.CastSpell.MinActions, null);
                if (!IsTreatment(SpellCastContext))
                {
                    return BestChoice;
                }

                int ExpectedHealing = GetTreatmentHealingAI(SpellCastContext, SpellToCast.SpellUser);
                if (ExpectedHealing > MostHealing)
                {
                    MostHealing = ExpectedHealing;
                    BestChoice = CastChoice;
                }
            }

            return BestChoice;
        }

        // The Hit Points the treatment is expected to give back to the patient. One that would only stabilize it is worth 1, once its check is likely to succeed.
        public static int GetExpectedHealingAI(LifeSimSpellCastContext SpellCastContext, PlayerCharacter Patient)
        {
            if (!IsTreatment(SpellCastContext))
            {
                return 0;
            }

            if (SpellCastContext.Outcome.Stabilizes && Patient.Combat.DyingValue > 0)
            {
                AIDegreeOdds Odds = SpellCastContext.Outcome.UserCheck.GetAIDegreeOdds(Patient);
                if (Odds.GetNaturals(StrikeDegree.Success) + Odds.GetNaturals(StrikeDegree.CriticalSuccess) >= LeastStabilizingNaturals)
                {
                    return 1;
                }
            }

            return GetTreatmentHealingAI(SpellCastContext, Patient);
        }

        private static bool IsTreatment(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.Outcome.UserCheck != null && SpellCastContext.Outcome.UserCheck.IsForPatient();
        }

        private static int GetTreatmentHealingAI(LifeSimSpellCastContext SpellCastContext, PlayerCharacter Patient)
        {
            return SpellCastContext.Outcome.Treatment.GetAIExpectedHealing(SpellCastContext.Outcome.UserCheck.GetAIDegreeOdds(Patient));
        }
    }
}
