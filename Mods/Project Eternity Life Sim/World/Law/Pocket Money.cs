using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The coins a resident carries: what their work leaves them, a little more or less for each.
    public static class PocketMoney
    {
        private const int Spread = 5;

        public static int GetUsualCoins(TownPerson Resident)
        {
            return GetWage(Resident.Job) + Math.Abs(GetSeed(Resident.Id)) % Spread;
        }

        private static int GetWage(TownPerson.Jobs Job)
        {
            switch (Job)
            {
                case TownPerson.Jobs.Merchant:
                    return 30;

                case TownPerson.Jobs.Innkeeper:
                case TownPerson.Jobs.Smith:
                    return 20;

                case TownPerson.Jobs.Guard:
                case TownPerson.Jobs.Cook:
                    return 10;

                case TownPerson.Jobs.None:
                    return 3;

                default:
                    return 6;
            }
        }

        // The same for the same person each time the world opens.
        private static int GetSeed(string PersonId)
        {
            int Seed = 0;
            foreach (char Letter in PersonId)
            {
                Seed = Seed * 31 + Letter;
            }

            return Seed % 10007;
        }

        // Someone who has less than usual earns some of it back.
        public static void Earn(TownPerson Resident, PlayerCharacter Body)
        {
            int UsualCoins = GetUsualCoins(Resident);
            int Coins = Body.Inventory.GetCarriedCoins();
            if (Coins < UsualCoins)
            {
                Body.Inventory.SetCarriedCoins(Math.Min(UsualCoins, Coins + Math.Max(1, UsualCoins / 2)));
            }
        }
    }
}
