using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelInfo : ActionPanelSorcererStreet
    {
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private int CursorIndex;
        private static readonly string[] ArrayMenuLabel = new string[] { "Hand Info", "Player Info", "Symbol Info", "Land Info", "Return" };

        public ActionPanelInfo(SorcererStreetMap Map)
            : base("Info", Map, false)
        {
        }

        public ActionPanelInfo(SorcererStreetMap Map, int ActivePlayerIndex)
            : base("Info", Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                if (CursorIndex == 4)
                {
                    RemoveFromPanelList(this);
                }
            }
            else if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = 4;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                ++CursorIndex;
                if (CursorIndex > 4)
                {
                    CursorIndex = 0;
                }
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelInfo(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            float MenuX = 126 * Ratio;
            float MenuY = 52 * Ratio;
            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(MenuX, MenuY), Convert.ToInt32(300 * Ratio), Convert.ToInt32(257 * Ratio));
            g.DrawString(Map.fntMenuText, "Information Menu", new Vector2(MenuX + 40 * Ratio, MenuY + 24 * Ratio), SorcererStreetMap.TextColor);
            for (int M = 0; M < ArrayMenuLabel.Length; M++)
            {
                g.DrawString(Map.fntMenuText, ArrayMenuLabel[M], new Vector2(MenuX + 70 * Ratio, MenuY + (60 + 36 * M) * Ratio), SorcererStreetMap.TextColor);
            }

            MenuHelper.DrawNamedBox(g, "Information", new Vector2(434, 52) * Ratio, Convert.ToInt32(740 * Ratio), Convert.ToInt32(517 * Ratio));
            switch (CursorIndex)
            {
                case 0:
                    DrawHandInfo(g);
                    break;

                case 1:
                    DrawPlayerInfo(g);
                    break;
            }

            DrawMatchInfo(g);
            MenuHelper.DrawFingerIcon(g, new Vector2(MenuX - 26 * Ratio, MenuY + (60 + 36 * CursorIndex) * Ratio), Ratio);
        }

        private void DrawMatchInfo(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float WindowX = 434 * Ratio;
            float WindowY = 582 * Ratio;
            float TextY = WindowY + 24 * Ratio;
            MenuHelper.DrawNamedBox(g, "Information", new Vector2(WindowX, WindowY), Convert.ToInt32(740 * Ratio), Convert.ToInt32(77 * Ratio));

            g.DrawString(Map.fntMenuText, "Round: " + Map.GameTurn, new Vector2(WindowX + 40 * Ratio, TextY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, "Objective", new Vector2(WindowX + 205 * Ratio, TextY), SorcererStreetMap.TextColor);
            MenuHelper.DrawIcon(g, Map.Symbols.sprMenuTG, new Vector2(WindowX + 340 * Ratio, TextY - Ratio));
            g.DrawStringRightAligned(Map.fntMenuText, Map.MagicGoal.ToString(), new Vector2(WindowX + 450 * Ratio, TextY), SorcererStreetMap.TextColor);

            string RoundsLabel = "Unlimited Rounds";
            if (Map.RoundLimit > 0)
            {
                RoundsLabel = Math.Max(0, Map.RoundLimit - Map.GameTurn + 1) + " Rounds Remaining";
            }
            g.DrawString(Map.fntMenuText, RoundsLabel, new Vector2(WindowX + 470 * Ratio, TextY), SorcererStreetMap.TextColor);
        }

        private void DrawHandInfo(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float X = 474 * Ratio;
            g.DrawString(Map.fntMenuText, "Hand " + ActivePlayer.ListCardInHand.Count + " Cards", new Vector2(X, 76 * Ratio), SorcererStreetMap.TextColor);
            DrawSeparator(g, X, 112 * Ratio);

            float RowY = 121 * Ratio;
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                float NameX = X;
                foreach (Texture2D ActiveIcon in HandCard.GetIcons(Map.Symbols))
                {
                    MenuHelper.DrawIcon(g, ActiveIcon, new Vector2(NameX, RowY - Ratio));
                    NameX += 36 * Ratio;
                }

                g.DrawString(Map.fntMenuText, HandCard.Name, new Vector2(NameX, RowY), SorcererStreetMap.TextColor);
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(X + 360 * Ratio, RowY - Ratio));
                g.DrawStringRightAligned(Map.fntMenuText, ActivePlayer.GetFinalCardCost(HandCard, Map).ToString(), new Vector2(X + 440 * Ratio, RowY), SorcererStreetMap.TextColor);
                RowY += 36 * Ratio;
            }
        }

        private void DrawPlayerInfo(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int RankSize = Convert.ToInt32(32 * Ratio);
            float X = 474 * Ratio;
            float Y = 76 * Ratio;

            foreach (Player SeatedPlayer in Map.ListPlayer)
            {
                if (SeatedPlayer.TeamIndex < 0)
                {
                    continue;
                }

                if (Y > 76 * Ratio)
                {
                    DrawSeparator(g, X, Y - 9 * Ratio);
                }

                Rectangle RankRectangle = new Rectangle(Convert.ToInt32(X), Convert.ToInt32(Y), RankSize, RankSize);
                g.Draw(Map.sprPlayerBackground, RankRectangle, SeatedPlayer.Color);
                g.DrawStringCentered(Map.fntMenuText, Map.DicTeam[SeatedPlayer.TeamIndex].Rank.ToString(), new Vector2(X + 15 * Ratio, Y + 18 * Ratio), SorcererStreetMap.TextColor);
                g.DrawString(Map.fntMenuText, SeatedPlayer.Name, new Vector2(X + 38 * Ratio, Y), SorcererStreetMap.TextColor);

                float MagicY = Y + 36 * Ratio;
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(X, MagicY - Ratio));
                g.DrawString(Map.fntMenuText, SeatedPlayer.Gold.ToString(), new Vector2(X + 21 * Ratio, MagicY), SorcererStreetMap.TextColor);
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuTG, new Vector2(X + 140 * Ratio, MagicY - Ratio));
                g.DrawString(Map.fntMenuText, Map.DicTeam[SeatedPlayer.TeamIndex].TotalMagic.ToString(), new Vector2(X + 161 * Ratio, MagicY), SorcererStreetMap.TextColor);

                for (int C = 0; C < Map.ListCheckpoint.Count; C++)
                {
                    SorcererStreetMap.Checkpoints ActiveCheckpoint = Map.ListCheckpoint[C];
                    Texture2D sprCheckpoint = GetCheckpointIcon(ActiveCheckpoint, SeatedPlayer.ListPassedCheckpoint.Contains(ActiveCheckpoint));
                    MenuHelper.DrawIcon(g, sprCheckpoint, new Vector2(X + (280 + 35 * C) * Ratio, MagicY - Ratio));
                }

                Y += 123 * Ratio;
            }
        }

        private Texture2D GetCheckpointIcon(SorcererStreetMap.Checkpoints ActiveCheckpoint, bool IsPassed)
        {
            switch (ActiveCheckpoint)
            {
                case SorcererStreetMap.Checkpoints.North:
                    if (IsPassed)
                    {
                        return Map.sprDirectionNorthFilled;
                    }
                    return Map.sprDirectionNorth;

                case SorcererStreetMap.Checkpoints.South:
                    if (IsPassed)
                    {
                        return Map.sprDirectionSouthFilled;
                    }
                    return Map.sprDirectionSouth;

                case SorcererStreetMap.Checkpoints.East:
                    if (IsPassed)
                    {
                        return Map.sprDirectionEastFilled;
                    }
                    return Map.sprDirectionEast;

                default:
                    if (IsPassed)
                    {
                        return Map.sprDirectionWestFilled;
                    }
                    return Map.sprDirectionWest;
            }
        }

        private void DrawSeparator(CustomSpriteBatch g, float X, float Y)
        {
            float Ratio = Constants.Height / 720f;
            Rectangle SeparatorRectangle = new Rectangle(Convert.ToInt32(X), Convert.ToInt32(Y), Convert.ToInt32(630 * Ratio), Convert.ToInt32(3 * Ratio));
            g.Draw(GameScreen.sprPixel, SeparatorRectangle, Color.FromNonPremultiplied(170, 170, 170, 255));
        }

        public override string ToString()
        {
            return "Allows you to view a variety of data, such as your objective value, your current status, the areas, and the players.";
        }
    }
}
