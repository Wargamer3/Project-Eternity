using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those who follow the household for a pay: what they are owed, what they think of it, and when they leave.
    public static class Companions
    {
        public const int MostCompanions = 3;
        private const string FollowingBehaviorName = "Accompany";
        // Until one of them ends it.
        private const double EndlessHours = 1000000d;
        private const double DayHours = 24d;
        private const int MostUnpaidDays = 2;
        private const int LeavingOpinion = -5;
        private const int HighestOpinion = 10;
        private const float SightMeters = 30f;

        public static bool IsHired(PlayerCharacter Person)
        {
            return GetHire(Person) != null;
        }

        // Null for someone who doesn't follow the household.
        public static CompanionHire GetHire(PlayerCharacter Person)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Person);
            if (Resident == null)
            {
                return null;
            }

            foreach (CompanionHire ActiveHire in TownLife.Book.ListHire)
            {
                if (ActiveHire.PersonId == Resident.Id)
                {
                    return ActiveHire;
                }
            }

            return null;
        }

        public static bool HasRoom()
        {
            return TownLife.Book.ListHire.Count < MostCompanions;
        }

        // The first day is paid at once.
        public static void Hire(PlayerCharacter Person, PlayerCharacter Leader, int CoinsPerDay, string StatBlockPath)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Person);
            CompanionHire NewHire = new CompanionHire(Resident.Id, CoinsPerDay, StatBlockPath, DayHours);
            TownLife.Book.ListHire.Add(NewHire);
            HouseholdPurse.Pay(Leader, CoinsPerDay);
            Person.Inventory.SetCarriedCoins(Person.Inventory.GetCarriedCoins() + CoinsPerDay);
            Prepare(Person, NewHire, Leader);
            string News = Person.Name + " follows you";
            if (CoinsPerDay > 0)
            {
                News += " for " + CoinsPerDay + " coins a day";
            }

            TownLife.TellPlayers(News + ". " + CompanionTemperament.GetTemperament(Resident) + " by nature.");
        }

        // Whoever follows the household does it again once they are back in the world.
        public static void Prepare(PlayerCharacter Person, CompanionHire Hire, PlayerCharacter Leader)
        {
            if (Hire.StatBlockPath.Length > 0 && Person.Combat.Creature == null)
            {
                Person.TakeStatBlock(new BestiaryEntry(Hire.StatBlockPath));
            }

            if (!Person.Agreement.IsBoundTo(FollowingBehaviorName))
            {
                Person.Agreement.Agree(Leader, FollowingBehaviorName, EndlessHours);
            }
        }

        public static void Dismiss(PlayerCharacter Person)
        {
            End(GetHire(Person), Person.Name + " goes back home.");
        }

        public static void Advance(double Hours)
        {
            foreach (CompanionHire ActiveHire in new List<CompanionHire>(TownLife.Book.ListHire))
            {
                TownPerson Resident = TownLife.Book.Find(ActiveHire.PersonId);
                if (Resident == null || Resident.IsDead)
                {
                    TownLife.Book.ListHire.Remove(ActiveHire);
                    continue;
                }

                ActiveHire.HoursUntilPay -= Hours;
                while (ActiveHire.HoursUntilPay <= 0d && TownLife.Book.ListHire.Contains(ActiveHire))
                {
                    ActiveHire.HoursUntilPay += DayHours;
                    PayDay(ActiveHire, Resident);
                }
            }
        }

        // What is owed is paid all at once, or not at all.
        private static void PayDay(CompanionHire Hire, TownPerson Resident)
        {
            int OwedCoins = Hire.CoinsPerDay * (Hire.UnpaidDays + 1);
            List<PlayerCharacter> ListLeader = GuardRules.GetPlayerCharacters();
            if (OwedCoins == 0 || ListLeader.Count == 0)
            {
                return;
            }

            if (HouseholdPurse.CanPay(ListLeader[0], OwedCoins))
            {
                HouseholdPurse.Pay(ListLeader[0], OwedCoins);
                Hire.UnpaidDays = 0;
                TownLife.TellPlayers(Resident.Name + " is paid " + OwedCoins + " coins.");
                return;
            }

            Hire.UnpaidDays++;
            if (Hire.UnpaidDays >= MostUnpaidDays)
            {
                End(Hire, Resident.Name + " leaves: nobody pays them.");
                return;
            }

            TownLife.TellPlayers(Resident.Name + " wants " + OwedCoins + " coins, and you don't have them.");
        }

        public static void NoteCrime(CrimeKinds Kind, PlayerCharacter Culprit)
        {
            foreach (CompanionHire ActiveHire in new List<CompanionHire>(TownLife.Book.ListHire))
            {
                PlayerCharacter Companion = TownLife.FindBody(ActiveHire.PersonId);
                if (Companion != null && Companion.CurrentHP > 0 && GuardRules.GetDistance(Companion, Culprit) <= SightMeters * PracticeMath.UnitsPerMeter)
                {
                    TownPerson Resident = TownLife.Book.Find(ActiveHire.PersonId);
                    MoveOpinion(ActiveHire, Resident, CompanionTemperament.GetOpinionOfCrime(CompanionTemperament.GetTemperament(Resident), Kind));
                }
            }
        }

        public static void NoteFavor(ReputationDeeds Favor)
        {
            foreach (CompanionHire ActiveHire in new List<CompanionHire>(TownLife.Book.ListHire))
            {
                TownPerson Resident = TownLife.Book.Find(ActiveHire.PersonId);
                MoveOpinion(ActiveHire, Resident, CompanionTemperament.GetOpinionOfFavor(CompanionTemperament.GetTemperament(Resident), Favor));
            }
        }

        private static void MoveOpinion(CompanionHire Hire, TownPerson Resident, int Steps)
        {
            Hire.Opinion = Math.Min(HighestOpinion, Hire.Opinion + Steps);
            if (Hire.Opinion <= LeavingOpinion)
            {
                End(Hire, Resident.Name + " has seen enough, and leaves you.");
            }
            else if (Steps > 0)
            {
                TownLife.TellPlayers(Resident.Name + " likes that.");
            }
            else if (Steps < 0)
            {
                TownLife.TellPlayers(Resident.Name + " doesn't like that.");
            }
        }

        private static void End(CompanionHire Hire, string News)
        {
            TownLife.Book.ListHire.Remove(Hire);
            PlayerCharacter Companion = TownLife.FindBody(Hire.PersonId);
            if (Companion != null)
            {
                Companion.Agreement.End();
            }

            TownLife.TellPlayers(News);
        }
    }
}
