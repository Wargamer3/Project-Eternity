using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An ability its user can't use again for a time: a number of its turns in the fight, and of hours of the world. Dice rolled as it starts can add turns, as the breath of
    // a dragon, and as much time of the world.
    public sealed class AbilityCooldown
    {
        private const double RoundsPerHour = 600d;

        public readonly string Key;
        public readonly int Rounds;
        public readonly double Hours;
        public readonly int DiceCount;
        public readonly int DiceFaces;

        public AbilityCooldown(string Key, int Rounds, double Hours)
        {
            this.Key = Key;
            this.Rounds = Rounds;
            this.Hours = Hours;
            DiceCount = 0;
            DiceFaces = 0;
        }

        public AbilityCooldown(string Key, int DiceCount, int DiceFaces)
        {
            this.Key = Key;
            this.DiceCount = DiceCount;
            this.DiceFaces = DiceFaces;
            Rounds = 0;
            Hours = 0d;
        }

        public void Start(PlayerCharacter AbilityUser)
        {
            int RolledRounds = 0;
            for (int D = 0; D < DiceCount; D++)
            {
                RolledRounds += RandomHelper.Next(DiceFaces) + 1;
            }

            AbilityUser.Combat.StartAbilityCooldown(Key, Rounds + RolledRounds, Hours + RolledRounds / RoundsPerHour);
        }
    }
}
