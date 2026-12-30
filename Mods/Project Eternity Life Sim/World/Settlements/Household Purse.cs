using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the household pays with: the coins of the character who pays, then its funds.
    public static class HouseholdPurse
    {
        public static bool CanPay(PlayerCharacter Payer, int Coins)
        {
            return Payer.Inventory.GetCarriedCoins() + TownLife.Game.Home.Funds >= Coins;
        }

        public static void Pay(PlayerCharacter Payer, int Coins)
        {
            int CarriedCoins = Math.Min(Coins, Payer.Inventory.GetCarriedCoins());
            Payer.Inventory.SetCarriedCoins(Payer.Inventory.GetCarriedCoins() - CarriedCoins);
            TownLife.Game.Home.Funds -= Coins - CarriedCoins;
        }
    }
}
