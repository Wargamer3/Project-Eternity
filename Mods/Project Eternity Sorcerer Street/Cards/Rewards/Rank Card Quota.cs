using System.IO;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class RankCardQuota
    {
        public byte NormalCount;
        public byte StrangeCount;
        public byte RareCount;

        public RankCardQuota(byte NormalCount, byte StrangeCount, byte RareCount)
        {
            this.NormalCount = NormalCount;
            this.StrangeCount = StrangeCount;
            this.RareCount = RareCount;
        }

        public RankCardQuota(BinaryReader BR)
        {
            NormalCount = BR.ReadByte();
            StrangeCount = BR.ReadByte();
            RareCount = BR.ReadByte();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(NormalCount);
            BW.Write(StrangeCount);
            BW.Write(RareCount);
        }

        public int GetTotalCount()
        {
            return NormalCount + StrangeCount + RareCount;
        }

        public int GetCount(Card.CardRarities Rarity)
        {
            switch (Rarity)
            {
                case Card.CardRarities.Normal:
                    return NormalCount;

                case Card.CardRarities.Strange:
                    return StrangeCount;

                case Card.CardRarities.Rare:
                    return RareCount;

                default:
                    return 0;
            }
        }
    }
}
