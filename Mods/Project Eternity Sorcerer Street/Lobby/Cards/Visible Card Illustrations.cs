using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class VisibleCardIllustrations
    {
        private readonly ContentManager Content;
        private readonly CardFolderGrid CardGrid;
        private readonly List<Card> ListLoadedCard;

        public VisibleCardIllustrations(ContentManager Content, CardFolderGrid CardGrid)
        {
            this.Content = Content;
            this.CardGrid = CardGrid;
            ListLoadedCard = new List<Card>();
        }

        public void Update()
        {
            UnloadHiddenIllustrations();
            LoadNextVisibleIllustration();
        }

        private void LoadNextVisibleIllustration()
        {
            List<CardInfo> ListCard = CardGrid.GetOpenFolder().ListCard;
            for (int C = CardGrid.GetFirstVisibleCard(); C < CardGrid.GetLastVisibleCard(); ++C)
            {
                if (ListCard[C].Card.sprCard == null)
                {
                    LoadIllustration(ListCard[C].Card);
                    return;
                }
            }
        }

        public void LoadIllustration(Card ShownCard)
        {
            if (ShownCard.sprCard == null)
            {
                ShownCard.LoadCardAssets(Content);
                ListLoadedCard.Add(ShownCard);
            }
        }

        private void UnloadHiddenIllustrations()
        {
            for (int C = ListLoadedCard.Count - 1; C >= 0; --C)
            {
                Card LoadedCard = ListLoadedCard[C];
                if (IsVisible(LoadedCard))
                {
                    continue;
                }

                Content.UnloadAsset(LoadedCard.sprCard.Name);
                LoadedCard.sprCard = null;
                ListLoadedCard.RemoveAt(C);
            }
        }

        private bool IsVisible(Card LoadedCard)
        {
            List<CardInfo> ListCard = CardGrid.GetOpenFolder().ListCard;
            for (int C = CardGrid.GetFirstVisibleCard(); C < CardGrid.GetLastVisibleCard(); ++C)
            {
                if (ListCard[C].Card == LoadedCard)
                {
                    return true;
                }
            }

            return false;
        }

        public void Release()
        {
            foreach (Card LoadedCard in ListLoadedCard)
            {
                LoadedCard.sprCard = null;
            }

            ListLoadedCard.Clear();
        }

        public static Texture2D GetIllustration(Card ShownCard)
        {
            if (ShownCard.sprCard == null)
            {
                return MenuHelper.sprCardBack;
            }

            return ShownCard.sprCard;
        }
    }
}
