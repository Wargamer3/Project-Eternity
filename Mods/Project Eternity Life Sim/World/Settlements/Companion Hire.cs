using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Someone who follows the household for a pay.
    public sealed class CompanionHire
    {
        // In the town book.
        public readonly string PersonId;
        // 0 for a close friend or one of the family.
        public readonly int CoinsPerDay;
        // The creature they fight like. Empty for themselves.
        public readonly string StatBlockPath;
        public double HoursUntilPay;
        public int UnpaidDays;
        // From the deeds they saw: they leave when it falls too low.
        public int Opinion;

        public CompanionHire(string PersonId, int CoinsPerDay, string StatBlockPath, double HoursUntilPay)
        {
            this.PersonId = PersonId;
            this.CoinsPerDay = CoinsPerDay;
            this.StatBlockPath = StatBlockPath;
            this.HoursUntilPay = HoursUntilPay;
        }

        public CompanionHire(BinaryReader BR)
        {
            PersonId = BR.ReadString();
            CoinsPerDay = BR.ReadInt32();
            StatBlockPath = BR.ReadString();
            HoursUntilPay = BR.ReadDouble();
            UnpaidDays = BR.ReadInt32();
            Opinion = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(PersonId);
            BW.Write(CoinsPerDay);
            BW.Write(StatBlockPath);
            BW.Write(HoursUntilPay);
            BW.Write(UnpaidDays);
            BW.Write(Opinion);
        }
    }
}
