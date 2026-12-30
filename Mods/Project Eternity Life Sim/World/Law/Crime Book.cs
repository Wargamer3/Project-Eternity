using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The crimes the witnesses still have to tell, and what each town knows. It is kept with the towns.
    public sealed class CrimeBook
    {
        public readonly List<Crime> ListCrime;

        private readonly List<TownRecord> ListTown;
        private readonly List<TownPerson> ListPerson;

        public CrimeBook(List<TownRecord> ListTown, List<TownPerson> ListPerson)
        {
            this.ListTown = ListTown;
            this.ListPerson = ListPerson;
            ListCrime = new List<Crime>();
        }

        public bool HasReport(string PersonId)
        {
            foreach (Crime PendingCrime in ListCrime)
            {
                if (PendingCrime.IsSeenBy(PersonId))
                {
                    return true;
                }
            }

            return false;
        }

        // The crimes the witness saw, the worst first.
        public List<Crime> GetReports(string PersonId)
        {
            List<Crime> ListReport = new List<Crime>();
            foreach (Crime PendingCrime in ListCrime)
            {
                if (PendingCrime.IsSeenBy(PersonId))
                {
                    int Index = 0;
                    while (Index < ListReport.Count && ListReport[Index].Kind >= PendingCrime.Kind)
                    {
                        Index++;
                    }

                    ListReport.Insert(Index, PendingCrime);
                }
            }

            return ListReport;
        }

        // The witness keeps it to themselves, or can't tell anyone anymore.
        public void Silence(string PersonId)
        {
            for (int C = ListCrime.Count - 1; C >= 0; C--)
            {
                ListCrime[C].RemoveWitness(PersonId);
                if (ListCrime[C].ListWitness.Count == 0)
                {
                    ListCrime.RemoveAt(C);
                }
            }
        }

        public void Read(BinaryReader BR)
        {
            foreach (TownRecord ActiveTown in ListTown)
            {
                ActiveTown.Law.Read(BR);
            }

            ListCrime.Clear();
            int CrimeCount = BR.ReadInt32();
            for (int C = 0; C < CrimeCount; C++)
            {
                ListCrime.Add(new Crime(BR));
            }

            foreach (TownPerson ActivePerson in ListPerson)
            {
                ActivePerson.IsDead = BR.ReadBoolean();
            }
        }

        public void Write(BinaryWriter BW)
        {
            foreach (TownRecord ActiveTown in ListTown)
            {
                ActiveTown.Law.Write(BW);
            }

            BW.Write(ListCrime.Count);
            foreach (Crime PendingCrime in ListCrime)
            {
                PendingCrime.Write(BW);
            }

            foreach (TownPerson ActivePerson in ListPerson)
            {
                BW.Write(ActivePerson.IsDead);
            }
        }
    }
}
