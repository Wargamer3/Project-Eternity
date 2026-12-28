using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A pack of random parts for the raised creatures of a species.
    /// </summary>
    public class RaisingPartPack
    {
        public readonly string Name;
        public readonly uint Price;
        public readonly string SpeciesPath;
        public readonly Dictionary<Card.CardRarities, int> DicPartCountByRarity;

        /// <summary>
        /// PackLine is the line of the pack in the shop file: price, species, and number of normal, strange and rare parts.
        /// </summary>
        public RaisingPartPack(string Name, string PackLine)
        {
            this.Name = Name;

            string[] ArrayPackValue = PackLine.Split(',');
            Price = uint.Parse(ArrayPackValue[0]);
            SpeciesPath = ArrayPackValue[1];
            DicPartCountByRarity = new Dictionary<Card.CardRarities, int>();
            DicPartCountByRarity.Add(Card.CardRarities.Normal, int.Parse(ArrayPackValue[2]));
            DicPartCountByRarity.Add(Card.CardRarities.Strange, int.Parse(ArrayPackValue[3]));
            DicPartCountByRarity.Add(Card.CardRarities.Rare, int.Parse(ArrayPackValue[4]));
        }

        public List<RaisingPart> DrawParts(List<RaisingPart> ListSpeciesPart)
        {
            List<RaisingPart> ListDrawnPart = new List<RaisingPart>();
            foreach (KeyValuePair<Card.CardRarities, int> PartCount in DicPartCountByRarity)
            {
                List<RaisingPart> ListRarityPart = new List<RaisingPart>();
                foreach (RaisingPart SpeciesPart in ListSpeciesPart)
                {
                    if (SpeciesPart.Card.Rarity == PartCount.Key)
                    {
                        ListRarityPart.Add(SpeciesPart);
                    }
                }

                for (int P = 0; P < PartCount.Value; ++P)
                {
                    ListDrawnPart.Add(ListRarityPart[RandomHelper.Next(ListRarityPart.Count)]);
                }
            }

            return ListDrawnPart;
        }
    }
}
