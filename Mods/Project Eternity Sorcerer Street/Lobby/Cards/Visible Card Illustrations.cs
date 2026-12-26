using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The illustrations of the cards a screen shows. They belong to the screen and not to the cards, because the copies of a card would outlive them.
    /// </summary>
    public class VisibleCardIllustrations
    {
        private readonly ContentManager Content;
        private readonly Dictionary<string, Texture2D> DicIllustrationByCard;

        public VisibleCardIllustrations(ContentManager Content)
        {
            this.Content = Content;
            DicIllustrationByCard = new Dictionary<string, Texture2D>();
        }

        /// <summary>
        /// Unloads the illustrations of the cards that left the screen and loads the one of the next card that has none.
        /// </summary>
        public void Update(List<CardInfo> ListCard, int FirstVisibleCard, int LastVisibleCard)
        {
            UnloadHiddenIllustrations(ListCard, FirstVisibleCard, LastVisibleCard);
            for (int C = FirstVisibleCard; C < LastVisibleCard; ++C)
            {
                Card VisibleCard = ListCard[C].Card;
                if (VisibleCard.sprCard == null && !DicIllustrationByCard.ContainsKey(GetCardKey(VisibleCard)))
                {
                    LoadIllustration(VisibleCard);
                    return;
                }
            }
        }

        /// <summary>
        /// The illustration of a card that must show at once.
        /// </summary>
        public Texture2D LoadIllustration(Card ShownCard)
        {
            if (ShownCard.sprCard != null)
            {
                return ShownCard.sprCard;
            }

            string CardKey = GetCardKey(ShownCard);
            if (!DicIllustrationByCard.ContainsKey(CardKey))
            {
                DicIllustrationByCard.Add(CardKey, ShownCard.LoadIllustration(Content));
            }

            return DicIllustrationByCard[CardKey];
        }

        /// <summary>
        /// The back of the cards until the illustration is loaded.
        /// </summary>
        public Texture2D GetIllustration(Card ShownCard)
        {
            if (ShownCard.sprCard != null)
            {
                return ShownCard.sprCard;
            }

            Texture2D sprIllustration;
            if (DicIllustrationByCard.TryGetValue(GetCardKey(ShownCard), out sprIllustration))
            {
                return sprIllustration;
            }

            return MenuHelper.sprCardBack;
        }

        private void UnloadHiddenIllustrations(List<CardInfo> ListCard, int FirstVisibleCard, int LastVisibleCard)
        {
            HashSet<string> SetVisibleCardKey = new HashSet<string>();
            for (int C = FirstVisibleCard; C < LastVisibleCard; ++C)
            {
                SetVisibleCardKey.Add(GetCardKey(ListCard[C].Card));
            }

            foreach (string CardKey in new List<string>(DicIllustrationByCard.Keys))
            {
                if (!SetVisibleCardKey.Contains(CardKey))
                {
                    Content.UnloadAsset(DicIllustrationByCard[CardKey].Name);
                    DicIllustrationByCard.Remove(CardKey);
                }
            }
        }

        private static string GetCardKey(Card KeyedCard)
        {
            return KeyedCard.CardType + "/" + KeyedCard.Path;
        }
    }
}
