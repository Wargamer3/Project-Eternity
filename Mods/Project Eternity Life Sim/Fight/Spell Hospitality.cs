namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the guests of a spell get for the day, as in a conjured house: the bonuses of a meal and those of a night in a bed.
    public sealed class SpellHospitality
    {
        // From 1 to 5, as a cooked meal. 0 for no meal.
        public readonly int MealQuality;
        // The comfort of the bed, as 8 for a king's. 0 for no bed.
        public readonly int BedComfort;

        public SpellHospitality(int MealQuality, int BedComfort)
        {
            this.MealQuality = MealQuality;
            this.BedComfort = BedComfort;
        }

        public void Welcome(PlayerCharacter Guest)
        {
            if (Guest.Life == null)
            {
                return;
            }

            if (MealQuality > 0)
            {
                PreparedMeal ServedMeal = new PreparedMeal();
                ServedMeal.Quality = MealQuality;
                Kitchen.Eat(Guest.Life, ServedMeal, Guest.SimHour, Guest);
            }

            if (BedComfort > 0)
            {
                Resting.Sleep(Guest.Life, BedComfort, Guest.SimHour, Guest);
            }

            Guest.DayAttackBonus = Guest.Life.AttackNow(Guest.SimHour);
            Guest.DayCraftBonus = Guest.Life.CraftNow(Guest.SimHour);
        }
    }
}
