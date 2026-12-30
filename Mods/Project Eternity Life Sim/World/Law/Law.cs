using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What becomes of a crime: those who saw it go and tell, and only then does the town think less of the household.
    public static class Law
    {
        // How long it takes a witness nobody watches to tell what they saw.
        private const double ReportHours = 2d;
        // How long the town leaves alone a household that paid for what it did, whatever it thinks of it.
        public const double PardonHours = 72d;
        // How long the guards who hear a call for help know where to go.
        private const double AlertHours = .5d;

        // The household did it on purpose. VictimKnows: whether the victim can tell it too.
        public static void Commit(CrimeKinds Kind, PlayerCharacter Culprit, PlayerCharacter Victim, bool VictimKnows)
        {
            Commit(Kind, Culprit, Victim, VictimKnows, WitnessSight.GetWitnesses(Culprit, Victim));
        }

        public static void Commit(CrimeKinds Kind, PlayerCharacter Culprit, PlayerCharacter Victim, bool VictimKnows, List<PlayerCharacter> ListObserver)
        {
            TownPerson VictimPerson = WorkSchedule.GetPerson(Victim);
            if (!TownLife.Game.HasCrimes || VictimPerson == null || VictimPerson.Town < 0)
            {
                return;
            }

            Companions.NoteCrime(Kind, Culprit);
            Crime CommittedCrime = new Crime(Kind, VictimPerson.Town, VictimPerson.Id, Victim.Name);
            List<PlayerCharacter> ListTeller = new List<PlayerCharacter>(ListObserver);
            if (VictimKnows)
            {
                ListTeller.Insert(0, Victim);
            }

            CommittedCrime.IsByStranger = !IsKnownToAny(Culprit, ListTeller);
            foreach (PlayerCharacter Teller in ListTeller)
            {
                // Once someone knows who did it, nobody listens to those who only saw a stranger.
                if (CommittedCrime.IsByStranger || !Culprit.Disguise.Hides(Teller))
                {
                    CommittedCrime.ListWitness.Add(new CrimeWitness(Teller.TownPersonId, ReportHours));
                }
            }

            string Names = string.Empty;
            foreach (PlayerCharacter Observer in ListObserver)
            {
                if (Names.Length > 0)
                {
                    Names += ", ";
                }

                Names += Observer.Name;
            }

            if (CommittedCrime.ListWitness.Count > 0)
            {
                TownLife.Book.Crimes.ListCrime.Add(CommittedCrime);
            }

            if (Names.Length > 0)
            {
                string News = "Seen by " + Names + ".";
                if (CommittedCrime.IsByStranger)
                {
                    News += " Nobody knew you.";
                }

                TownLife.TellPlayers(News);
            }

            if (Kind >= CrimeKinds.Assault)
            {
                TownLife.Book.Towns[CommittedCrime.Town].Law.AlertHours = AlertHours;
            }

            // A guard who sees it needs nobody to tell them.
            foreach (PlayerCharacter Observer in ListObserver)
            {
                if (GuardRules.IsGuardOnDuty(Observer) && CommittedCrime.IsSeenBy(Observer.TownPersonId))
                {
                    Tell(WorkSchedule.GetPerson(Observer));
                    return;
                }
            }
        }

        // Whether one of them sees who it is, behind a disguise if there is one.
        private static bool IsKnownToAny(PlayerCharacter Culprit, List<PlayerCharacter> ListTeller)
        {
            foreach (PlayerCharacter Teller in ListTeller)
            {
                if (!Culprit.Disguise.Hides(Teller))
                {
                    return true;
                }
            }

            return ListTeller.Count == 0;
        }

        // The household shows another face from now on: nobody will ever meet the stranger the towns look for.
        public static void ForgetStranger()
        {
            foreach (TownRecord ActiveTown in TownLife.Book.Towns)
            {
                ActiveTown.Law.StrangerFine = 0;
                ActiveTown.Law.StrangerWantedHours = 0d;
            }

            for (int C = TownLife.Book.Crimes.ListCrime.Count - 1; C >= 0; C--)
            {
                if (TownLife.Book.Crimes.ListCrime[C].IsByStranger)
                {
                    TownLife.Book.Crimes.ListCrime.RemoveAt(C);
                }
            }
        }

        // The victim died: what was an assault is now a murder, for those who saw it and for those who find out who did it.
        public static void NoteDeath(TownPerson Victim)
        {
            foreach (Crime PendingCrime in TownLife.Book.Crimes.ListCrime)
            {
                if (PendingCrime.VictimId == Victim.Id && PendingCrime.Kind == CrimeKinds.Assault)
                {
                    PendingCrime.Kind = CrimeKinds.Murder;
                }
            }

            TownLife.Book.Crimes.Silence(Victim.Id);
        }

        // The witness tells all they saw.
        public static void Tell(TownPerson Witness)
        {
            foreach (Crime ToldCrime in TownLife.Book.Crimes.GetReports(Witness.Id))
            {
                Tell(Witness, ToldCrime);
            }
        }

        private static void Tell(TownPerson Witness, Crime ToldCrime)
        {
            TownLife.Book.Crimes.ListCrime.Remove(ToldCrime);
            TownRecord OffendedTown = TownLife.Book.Towns[ToldCrime.Town];
            if (ToldCrime.IsByStranger)
            {
                TownLife.TellPlayers(Witness.Name + " told of " + ToldCrime.GetText() + " by a stranger.");
                OffendedTown.Law.StrangerFine += CrimeRules.GetFine(ToldCrime.Kind);
                OffendedTown.Law.StrangerWantedHours = Math.Max(OffendedTown.Law.StrangerWantedHours, CrimeRules.GetWantedHours(ToldCrime.Kind));
                return;
            }

            TownLife.TellPlayers(Witness.Name + " told of " + ToldCrime.GetText() + ".");
            OffendedTown.Law.Fine += CrimeRules.GetFine(ToldCrime.Kind);
            OffendedTown.Law.WantedHours = Math.Max(OffendedTown.Law.WantedHours, CrimeRules.GetWantedHours(ToldCrime.Kind));
            TownLife.ReceiveDeed(OffendedTown.Name, CrimeRules.GetDeed(ToldCrime.Kind));
        }

        // The hours that go by for the towns, and for the witnesses nobody watches.
        public static void Advance(double Hours)
        {
            foreach (TownRecord ActiveTown in TownLife.Book.Towns)
            {
                ActiveTown.Law.Advance(Hours);
            }

            List<TownPerson> ListTeller = new List<TownPerson>();
            foreach (Crime PendingCrime in TownLife.Book.Crimes.ListCrime)
            {
                foreach (CrimeWitness ActiveWitness in PendingCrime.ListWitness)
                {
                    TownPerson Witness = TownLife.Book.Find(ActiveWitness.PersonId);
                    if (Witness != null && !TownLife.IsAwake(Witness))
                    {
                        ActiveWitness.HoursLeft -= Hours;
                        if (ActiveWitness.HoursLeft <= 0d)
                        {
                            ListTeller.Add(Witness);
                        }
                    }
                }
            }

            foreach (TownPerson Teller in ListTeller)
            {
                Tell(Teller);
            }
        }
    }
}
