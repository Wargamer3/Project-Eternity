using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something a resident asks the household to bring them, because their town lacks it.
    public sealed class TownRequest
    {
        public readonly string PersonId;
        public readonly string Item;
        public readonly int Count;
        public readonly ReputationDeeds Favor;
        public double HoursLeft;

        public TownRequest(string PersonId, string Item, int Count, ReputationDeeds Favor, double HoursLeft)
        {
            this.PersonId = PersonId;
            this.Item = Item;
            this.Count = Count;
            this.Favor = Favor;
            this.HoursLeft = HoursLeft;
        }

        public TownRequest(BinaryReader BR)
        {
            PersonId = BR.ReadString();
            Item = BR.ReadString();
            Count = BR.ReadInt32();
            Favor = Enum.GetValues<ReputationDeeds>()[BR.ReadByte()];
            HoursLeft = BR.ReadDouble();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(PersonId);
            BW.Write(Item);
            BW.Write(Count);
            BW.Write(Convert.ToByte(Favor));
            BW.Write(HoursLeft);
        }
    }
}
