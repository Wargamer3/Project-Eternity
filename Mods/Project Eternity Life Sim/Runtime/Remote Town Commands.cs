using System.Collections.Specialized;
using System.Globalization;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control server's /town and /time: what the towns think of the household, what they hold against it and ask from it, and who follows it for a pay,
    // and the hours that go by at once, as those spent in a cell.
    public static class RemoteTownCommands
    {
        private const float LongestHours = 720f;

        public static string GetTownReport(NavMapGameManager Manager)
        {
            if (TownLife.Book == null)
            {
                return "No town book: no world is open.";
            }

            StringBuilder Report = new StringBuilder();
            Report.AppendLine("Hour " + Manager.Clock.Hour.ToString("F2", CultureInfo.InvariantCulture) + ", funds " + Manager.Home.Funds + ", crimes count " + Manager.HasCrimes);
            foreach (TownRecord ActiveTown in TownLife.Book.Towns)
            {
                WriteTown(Report, ActiveTown);
            }

            foreach (Crime PendingCrime in TownLife.Book.Crimes.ListCrime)
            {
                Report.Append("Not told yet: " + PendingCrime.GetText() + ", by a stranger " + PendingCrime.IsByStranger + ", seen by");
                foreach (CrimeWitness ActiveWitness in PendingCrime.ListWitness)
                {
                    Report.Append(" " + GetPersonName(ActiveWitness.PersonId));
                }

                Report.AppendLine();
            }

            foreach (TownRequest ActiveRequest in TownLife.Book.ListRequest)
            {
                Report.AppendLine("Request: " + GetPersonName(ActiveRequest.PersonId) + " needs " + ActiveRequest.Count + " " + ActiveRequest.Item + " within "
                    + ActiveRequest.HoursLeft.ToString("F1", CultureInfo.InvariantCulture) + " h");
            }

            foreach (CompanionHire ActiveHire in TownLife.Book.ListHire)
            {
                Report.AppendLine("Follows for a pay: " + GetPersonName(ActiveHire.PersonId) + ", " + ActiveHire.CoinsPerDay + " coins a day, unpaid days " + ActiveHire.UnpaidDays + ", opinion "
                    + ActiveHire.Opinion);
            }

            foreach (PlayerCharacter LedCharacter in GuardRules.GetPlayerCharacters())
            {
                Report.AppendLine(LedCharacter.Name + ": " + LedCharacter.Inventory.GetCarriedCoins() + " coins, in disguise " + LedCharacter.Disguise.IsWorn);
            }

            return Report.ToString();
        }

        // hours=<n>
        public static string PassHours(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            float Hours;
            if (!RemoteQuery.ParseFloat(Query["hours"], 0f, out Hours) || Hours <= 0f || Hours > LongestHours)
            {
                return "hours must be a number above 0, and at most " + LongestHours + ".";
            }

            StatusCode = 200;
            Manager.PassHours(Hours);
            return "Hour " + Manager.Clock.Hour.ToString("F2", CultureInfo.InvariantCulture);
        }

        private static void WriteTown(StringBuilder Report, TownRecord Town)
        {
            Report.AppendLine(Town.Name + ": " + Town.Reputation.GetLabel() + ", fine " + Town.Law.Fine + " for " + GetHoursText(Town.Law.WantedHours) + ", guards alerted for " + GetHoursText(Town.Law.AlertHours)
                + ", pardoned for " + GetHoursText(Town.Law.PardonHours));
            Report.AppendLine("  a stranger owes " + Town.Law.StrangerFine + " for " + GetHoursText(Town.Law.StrangerWantedHours) + ", rumor bonus " + Town.Law.RumorBonus + " for " + GetHoursText(Town.Law.RumorHours));
        }

        private static string GetHoursText(double Hours)
        {
            return Hours.ToString("F1", CultureInfo.InvariantCulture) + " h";
        }

        private static string GetPersonName(string PersonId)
        {
            TownPerson Resident = TownLife.Book.Find(PersonId);
            if (Resident == null)
            {
                return "someone who left";
            }

            return Resident.Name;
        }
    }
}
