using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something the household did to the people of a town that some of them saw. It is forgotten once it is told, or once nobody is left to tell it.
    public sealed class Crime
    {
        public CrimeKinds Kind;
        public readonly int Town;
        // The id of the victim in the town book, and the name it is told with.
        public readonly string VictimId;
        public readonly string VictimName;
        // Nobody knew the household behind its disguise: they tell of a stranger.
        public bool IsByStranger;
        public readonly List<CrimeWitness> ListWitness;

        public Crime(CrimeKinds Kind, int Town, string VictimId, string VictimName)
        {
            this.Kind = Kind;
            this.Town = Town;
            this.VictimId = VictimId;
            this.VictimName = VictimName;
            ListWitness = new List<CrimeWitness>();
        }

        public Crime(BinaryReader BR)
        {
            Kind = Enum.GetValues<CrimeKinds>()[BR.ReadByte()];
            Town = BR.ReadInt32();
            VictimId = BR.ReadString();
            VictimName = BR.ReadString();
            IsByStranger = BR.ReadBoolean();
            ListWitness = new List<CrimeWitness>();
            int WitnessCount = BR.ReadInt32();
            for (int W = 0; W < WitnessCount; W++)
            {
                ListWitness.Add(new CrimeWitness(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(Kind));
            BW.Write(Town);
            BW.Write(VictimId);
            BW.Write(VictimName);
            BW.Write(IsByStranger);
            BW.Write(ListWitness.Count);
            foreach (CrimeWitness ActiveWitness in ListWitness)
            {
                ActiveWitness.Write(BW);
            }
        }

        public bool IsSeenBy(string PersonId)
        {
            foreach (CrimeWitness ActiveWitness in ListWitness)
            {
                if (ActiveWitness.PersonId == PersonId)
                {
                    return true;
                }
            }

            return false;
        }

        public void RemoveWitness(string PersonId)
        {
            for (int W = ListWitness.Count - 1; W >= 0; W--)
            {
                if (ListWitness[W].PersonId == PersonId)
                {
                    ListWitness.RemoveAt(W);
                }
            }
        }

        public string GetText()
        {
            return CrimeRules.GetText(Kind, VictimName);
        }
    }
}
