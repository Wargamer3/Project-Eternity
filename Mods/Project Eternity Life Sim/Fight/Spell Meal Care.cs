using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell turns the meals laid on the table of the home into better ones, the poorest first.
    public sealed class SpellMealCare : SpellDeed
    {
        private readonly int MealCount;
        private readonly int Quality;

        public SpellMealCare(int MealCount, int Quality)
        {
            this.MealCount = MealCount;
            this.Quality = Quality;
        }

        // Null when every meal is as good.
        private PreparedMeal FindPoorestMeal(PlayerCharacter SpellUser)
        {
            PreparedMeal PoorestMeal = null;
            NavMapGameManager MapManager = SpellUser.SharedMapContex.RootMapContainer;
            if (MapManager == null)
            {
                return null;
            }

            foreach (PreparedMeal LaidMeal in MapManager.Home.Meals)
            {
                if (LaidMeal.OnTable && LaidMeal.Quality < Quality && (PoorestMeal == null || LaidMeal.Quality < PoorestMeal.Quality))
                {
                    PoorestMeal = LaidMeal;
                }
            }

            return PoorestMeal;
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            return FindPoorestMeal(SpellUser) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            for (int M = 0; M < MealCount; M++)
            {
                PreparedMeal ChangedMeal = FindPoorestMeal(DoingSpell.SpellUser);
                if (ChangedMeal == null)
                {
                    return;
                }

                ChangedMeal.Quality = Quality;
                DoingSpell.SpellUser.Logs.AddLog("The " + ChangedMeal.Name + " on the table becomes a treat.");
            }
        }
    }
}
