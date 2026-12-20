using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI expects from an action aimed at a creature it must pass a flat check to target, concealed (DC 5) or hidden (DC 11):
    // the estimate is scaled by the chance the flat check succeeds. An area needs no flat check.
    public static class FlatCheckAI
    {
        public static int ScaleAIEstimate(Skirmish Fight, PlayerCharacter User, PlayerCharacter Target, int Estimate)
        {
            int Difficulty = EncounterSight.GetFlatCheckDifficulty(Fight, User, Target, false);
            if (Difficulty <= 1)
            {
                return Estimate;
            }

            return Estimate * Math.Max(0, 21 - Difficulty) / 20;
        }
    }
}
