using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Shows the cards of a hand. A hidden card shows its back to every player except the one who holds it.
    /// </summary>
    public static class HandCardDisplay
    {
        private const string HiddenCardName = "a Hidden Card";
        private const string HiddenCardText = "This is a Hidden Card.";

        /// <summary>
        /// The deciding player is the one whose cards or choices are on the screen. When nobody plays on this screen, every card is shown.
        /// </summary>
        public static bool IsFaceDown(SorcererStreetMap Map, Card HandCard, Player HandOwner, Player DecidingPlayer)
        {
            if (!HandCard.IsHidden)
            {
                return false;
            }

            if (PlaysOnThisScreen(Map, DecidingPlayer))
            {
                return HandOwner != DecidingPlayer;
            }

            return !PlaysOnThisScreen(Map, HandOwner) && HasPlayerOnThisScreen(Map);
        }

        private static bool PlaysOnThisScreen(SorcererStreetMap Map, Player BoardPlayer)
        {
            return BoardPlayer.IsPlayerControlled && Map.ListLocalPlayer.Contains(BoardPlayer);
        }

        private static bool HasPlayerOnThisScreen(SorcererStreetMap Map)
        {
            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                if (PlaysOnThisScreen(Map, BoardPlayer))
                {
                    return true;
                }
            }

            return false;
        }

        public static Texture2D GetImage(SorcererStreetMap Map, Card HandCard, Player HandOwner, Player DecidingPlayer)
        {
            if (IsFaceDown(Map, HandCard, HandOwner, DecidingPlayer))
            {
                return MenuHelper.sprCardBack;
            }

            return HandCard.sprCard;
        }

        public static string GetName(SorcererStreetMap Map, Card HandCard, Player HandOwner, Player DecidingPlayer)
        {
            if (IsFaceDown(Map, HandCard, HandOwner, DecidingPlayer))
            {
                return HiddenCardName;
            }

            return HandCard.Name;
        }

        public static void DrawInfo(CustomSpriteBatch g, SorcererStreetMap Map, Card HandCard, Player HandOwner, Player DecidingPlayer)
        {
            if (!IsFaceDown(Map, HandCard, HandOwner, DecidingPlayer))
            {
                HandCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, DecidingPlayer, 0, 0, Map);
                return;
            }

            float Ratio = Constants.Height / 720f;
            Vector2 WindowPosition = new Vector2(Card.InfoWindowX, Card.InfoWindowY) * Ratio;
            MenuHelper.DrawNamedBox(g, HandCard.CardType, WindowPosition, Convert.ToInt32(Card.InfoWindowWidth * Ratio), Convert.ToInt32(Card.InfoWindowHeight * Ratio));
            g.DrawString(Map.fntMenuText, HiddenCardText, WindowPosition + new Vector2(40, 24) * Ratio, SorcererStreetMap.TextColor);
        }
    }
}
