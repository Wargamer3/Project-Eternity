using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the groups of the world think of the household. Every town is a group of its own, and the world editor makes the others. A town and a group never
    // share a name, so the world logic names either one.
    public sealed class ReputationBook
    {
        public readonly List<ReputationGroup> ListGroup;
        // Raised by every change to the groups and the points, so the lists of the world editor know to rebuild.
        public int Revision;

        private readonly List<TownRecord> ListTown;

        public ReputationBook(List<TownRecord> ListTown)
        {
            this.ListTown = ListTown;
            ListGroup = new List<ReputationGroup>();
        }

        // The towns first, then the groups made in the world editor.
        public List<string> GetNames()
        {
            List<string> ListName = new List<string>();
            foreach (TownRecord ActiveTown in ListTown)
            {
                ListName.Add(ActiveTown.Name);
            }

            foreach (ReputationGroup ActiveGroup in ListGroup)
            {
                ListName.Add(ActiveGroup.Name);
            }

            return ListName;
        }

        public bool HasScore(string Name)
        {
            return GetNames().Contains(Name);
        }

        public ReputationScore GetScore(string Name)
        {
            foreach (TownRecord ActiveTown in ListTown)
            {
                if (ActiveTown.Name == Name)
                {
                    return ActiveTown.Reputation;
                }
            }

            foreach (ReputationGroup ActiveGroup in ListGroup)
            {
                if (ActiveGroup.Name == Name)
                {
                    return ActiveGroup.Score;
                }
            }

            return null;
        }

        // Whether the name is that of a group made in the world editor, not of a town.
        public bool HasGroup(string Name)
        {
            foreach (ReputationGroup ActiveGroup in ListGroup)
            {
                if (ActiveGroup.Name == Name)
                {
                    return true;
                }
            }

            return false;
        }

        public ReputationGroup GetGroup(string Name)
        {
            foreach (ReputationGroup ActiveGroup in ListGroup)
            {
                if (ActiveGroup.Name == Name)
                {
                    return ActiveGroup;
                }
            }

            return null;
        }

        public void Read(BinaryReader BR)
        {
            int TownCount = BR.ReadInt32();
            for (int T = 0; T < TownCount; T++)
            {
                ListTown[T].Reputation.SetPoints(BR.ReadInt32());
            }

            ListGroup.Clear();
            int GroupCount = BR.ReadInt32();
            for (int G = 0; G < GroupCount; G++)
            {
                ReputationGroup NewGroup = new ReputationGroup(BR.ReadString());
                NewGroup.Score.SetPoints(BR.ReadInt32());

                int MemberCount = BR.ReadInt32();
                for (int M = 0; M < MemberCount; M++)
                {
                    NewGroup.ListMemberId.Add(BR.ReadString());
                }

                ListGroup.Add(NewGroup);
            }

            Revision++;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListTown.Count);
            foreach (TownRecord ActiveTown in ListTown)
            {
                BW.Write(ActiveTown.Reputation.Points);
            }

            BW.Write(ListGroup.Count);
            foreach (ReputationGroup ActiveGroup in ListGroup)
            {
                BW.Write(ActiveGroup.Name);
                BW.Write(ActiveGroup.Score.Points);
                BW.Write(ActiveGroup.ListMemberId.Count);
                foreach (string MemberId in ActiveGroup.ListMemberId)
                {
                    BW.Write(MemberId);
                }
            }
        }
    }
}
