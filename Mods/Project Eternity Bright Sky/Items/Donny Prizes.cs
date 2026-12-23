using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Donny has for the photographer (dony_shoplist, GetDonyShopLineUp): one more prize at each level, each of them only once.
    /// </summary>
    public class DonnyPrizes
    {
        public const int ShopNumber = 33;

        /// <summary>
        /// Why he has nothing: the party had everything, or its level is too low.
        /// </summary>
        public const int StatusNone = 0;
        public const int StatusLowLevel = 1;

        private static readonly int[] ArrayPrize = { 0xBD, 0x73, 0xCD, 0x7A, 0x105, 0x1AC, 0x1AB };

        private readonly PhotoRecord Photos;

        public DonnyPrizes(PhotoRecord Photos)
        {
            this.Photos = Photos;
        }

        /// <summary>
        /// The prizes of the levels the photographer went past.
        /// </summary>
        public List<int> GetGoods()
        {
            List<int> ListGoods = new List<int>();
            for (int P = 0; P < ArrayPrize.Length; ++P)
            {
                if (P + 1 < Photos.GetLevel() && !Photos.ListTakenPrize.Contains(ArrayPrize[P]))
                {
                    ListGoods.Add(ArrayPrize[P]);
                }
            }

            return ListGoods;
        }

        public int GetStatus()
        {
            if (Photos.ListTakenPrize.Count < ArrayPrize.Length && GetGoods().Count == 0)
            {
                return StatusLowLevel;
            }

            return StatusNone;
        }

        /// <summary>
        /// The party took a reward: Donny has it no more.
        /// </summary>
        public void Take(int ItemNumber)
        {
            Photos.ListTakenPrize.Add(ItemNumber);
        }
    }
}
