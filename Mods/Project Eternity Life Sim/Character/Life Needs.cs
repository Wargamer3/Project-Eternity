using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The needs of a character: 0 for one that is satisfied, 100 for one at its worst.
    public enum LifeNeeds : byte { Hunger, Hygiene, Sleep, Social, Comfort, Fun, Bladder }

    // Reads a need of a character and lowers it.
    public static class LifeNeedCare
    {
        public static int GetNeed(PlayerCharacter Character, LifeNeeds Need)
        {
            switch (Need)
            {
                case LifeNeeds.Hunger:
                    return Character.Hunger;

                case LifeNeeds.Hygiene:
                    return Character.Hygiene;

                case LifeNeeds.Sleep:
                    return Character.Sleep;

                case LifeNeeds.Social:
                    return Character.Social;

                case LifeNeeds.Comfort:
                    return Character.Comfort;

                case LifeNeeds.Fun:
                    return Character.Fun;

                default:
                    return Character.Bladder;
            }
        }

        private static void SetNeed(PlayerCharacter Character, LifeNeeds Need, int Value)
        {
            switch (Need)
            {
                case LifeNeeds.Hunger:
                    Character.Hunger = Value;
                    break;

                case LifeNeeds.Hygiene:
                    Character.Hygiene = Value;
                    break;

                case LifeNeeds.Sleep:
                    Character.Sleep = Value;
                    break;

                case LifeNeeds.Social:
                    Character.Social = Value;
                    break;

                case LifeNeeds.Comfort:
                    Character.Comfort = Value;
                    break;

                case LifeNeeds.Fun:
                    Character.Fun = Value;
                    break;

                default:
                    Character.Bladder = Value;
                    break;
            }
        }

        // LeastLeft: what is left of the need at best, for something that only helps a little.
        public static void Ease(PlayerCharacter Character, LifeNeeds Need, int Amount, int LeastLeft)
        {
            int Value = GetNeed(Character, Need);
            if (Value > LeastLeft)
            {
                SetNeed(Character, Need, Math.Max(LeastLeft, Value - Amount));
            }
        }
    }
}
