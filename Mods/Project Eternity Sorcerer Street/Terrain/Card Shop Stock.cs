using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The cards sold on one square.
    /// </summary>
    public class CardShopStock
    {
        public const int MaximumCardCount = 6;

        public readonly int X;
        public readonly int Y;
        public readonly List<string> ListCardPath;
        public int CardPrice;//Price of every card, or 0 to sell each card for its own cost.

        public CardShopStock(int X, int Y)
        {
            this.X = X;
            this.Y = Y;
            ListCardPath = new List<string>();
        }

        public CardShopStock(int X, int Y, BinaryReader BR)
            : this(X, Y)
        {
            CardPrice = BR.ReadInt32();
            int CardCount = BR.ReadByte();
            for (int C = 0; C < CardCount; C++)
            {
                ListCardPath.Add(BR.ReadString());
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(CardPrice);
            BW.Write(Convert.ToByte(ListCardPath.Count));
            foreach (string CardPath in ListCardPath)
            {
                BW.Write(CardPath);
            }
        }
    }
}
