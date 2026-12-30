using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character stole and still carries, which the guards look for when they arrest it.
    public sealed class StolenGoods
    {
        private const string StealthName = "Stealth";
        private const string ThieveryName = "Thievery";

        public readonly List<Item> ListItem;
        public int Coins;

        public StolenGoods()
        {
            ListItem = new List<Item>();
        }

        // One check to Conceal an Object against the Perception DC of the guard for all of it. Returns what to tell the player, with a space before it.
        public static string Seize(PlayerCharacter Suspect, PlayerCharacter Guard)
        {
            StolenGoods Goods = Suspect.StolenGoods;
            if (Goods.ListItem.Count == 0 && Goods.Coins == 0)
            {
                return string.Empty;
            }

            string SkillName = StealthName;
            if (Suspect.TheftTraining.HidesWithThievery && Suspect.Combat.GetSkillCheckModifier(ThieveryName) > Suspect.Combat.GetSkillCheckModifier(StealthName))
            {
                SkillName = ThieveryName;
            }

            int Natural = Math.Max(RandomHelper.Next(20) + 1, Suspect.TheftTraining.GetLowestSmugglingRoll(Suspect));
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Suspect, Guard, SkillName, Natural, Suspect.Combat.GetSkillCheckModifier(SkillName),
                Math.Max(0, Suspect.Combat.CircumstancePenalty(SkillName)), Guard.Combat.GetPerceptionDC(), "Conceal an Object");
            if (Degree >= StrikeDegree.Success)
            {
                return " Nobody found what you stole.";
            }

            foreach (Item StolenItem in Goods.ListItem)
            {
                Suspect.Inventory.ConsumeOne(StolenItem);
            }

            Suspect.Inventory.SetCarriedCoins(Math.Max(0, Suspect.Inventory.GetCarriedCoins() - Goods.Coins));
            Goods.ListItem.Clear();
            Goods.Coins = 0;
            return " The guards took back what you stole.";
        }
    }
}
