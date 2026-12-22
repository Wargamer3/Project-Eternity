using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    class GamePreparationChangePlayerTypePopup : ActionPanel
    {
        private SpriteFont fntText;

        private readonly RoomInformations Room;
        private readonly int BoxWidth;
        private readonly int BoxHeight;
        private int DrawY = 120;

        private double HoverProgression;

        private int SelectedMenuIndex;

        private readonly int SelectedPlayerIndex;
        private readonly List<Player> ListAvailablePlayer;

        public GamePreparationChangePlayerTypePopup(ActionPanelHolder ListActionMenuChoice, SpriteFont fntText, RoomInformations Room, int SelectedPlayerIndex)
            : base("Change Player Type Popup", ListActionMenuChoice, false)
        {
            this.fntText = fntText;
            this.Room = Room;
            this.SelectedPlayerIndex = SelectedPlayerIndex;
            ListAvailablePlayer = new List<Player>();

            BoxWidth = SorcererStreetGamePreparationScreen.BoxWidth;
            BoxHeight = SorcererStreetGamePreparationScreen.BoxHeight;
        }

        public override void OnSelect()
        {
            foreach (Player LocalPlayer in PlayerManager.ListLocalPlayer)
            {
                if (!Room.ListRoomPlayer.Contains(LocalPlayer))
                {
                    ListAvailablePlayer.Add(LocalPlayer);
                }
            }
        }

        private int GetPlayerTypeItemCount()
        {
            return ListAvailablePlayer.Count + 3;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            HoverProgression += gameTime.ElapsedGameTime.TotalSeconds;

            int X = 15 + SelectedPlayerIndex * BoxWidth;

            for (int I = 0; I < GetPlayerTypeItemCount(); ++I)
            {
                int Y = DrawY + 218 + I * 25;
                if (MouseHelper.MouseStateCurrent.X >= X && MouseHelper.MouseStateCurrent.X <= X + BoxWidth - 20 && MouseHelper.MouseStateCurrent.Y >= Y && MouseHelper.MouseStateCurrent.Y <= Y + 25)
                {
                    SelectedMenuIndex = I;

                    if (MouseHelper.InputLeftButtonPressed())
                    {
                        if (SelectedMenuIndex < ListAvailablePlayer.Count)//Player
                        {
                            Room.ListRoomPlayer[SelectedPlayerIndex] = ListAvailablePlayer[SelectedMenuIndex];
                        }
                        else if (SelectedMenuIndex == ListAvailablePlayer.Count)//Bot
                        {
                            Room.ListRoomPlayer[SelectedPlayerIndex] = Room.ListRoomBot[SelectedPlayerIndex];
                        }
                        else if (SelectedMenuIndex == ListAvailablePlayer.Count + 1)//Open
                        {
                            Room.ListRoomPlayer[SelectedPlayerIndex] = null;
                        }
                        else if (SelectedMenuIndex == ListAvailablePlayer.Count + 2)//Closed
                        {
                            Room.ListRoomPlayer[SelectedPlayerIndex] = new ClosedPlayer();
                        }
                        RemoveFromPanelList(this);
                        return;
                    }
                }
            }
            if (MouseHelper.InputLeftButtonPressed())
            {
                RemoveFromPanelList(this);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int X = 5 + SelectedPlayerIndex * BoxWidth;
            int Y = DrawY + 213;
            int PopupHeight = GetPlayerTypeItemCount() * 25 + 10;
            g.Draw(GameScreen.sprPixel, new Rectangle(X + 15, Y, BoxWidth - 30, PopupHeight), Lobby.BackgroundColor);
            GameScreen.DrawEmptyBox(g, new Vector2(X + 15, Y), BoxWidth - 30, PopupHeight, 10, HoverProgression);
            Y += 5;
            g.Draw(GameScreen.sprPixel, new Rectangle(X + 20, Y + SelectedMenuIndex * 25, BoxWidth - 40, 25), Color.FromNonPremultiplied(255, 255, 255, 127));

            Y += 13;
            for (int I = 0; I < ListAvailablePlayer.Count; ++I)
            {
                g.DrawStringCentered(fntText, ListAvailablePlayer[I].Name, new Vector2(X + BoxWidth / 2, Y), Color.White);
                Y += 25;
            }

            g.DrawStringCentered(fntText, "Bot", new Vector2(X + BoxWidth / 2, Y), Color.White);
            Y += 25;
            g.DrawStringCentered(fntText, "Open", new Vector2(X + BoxWidth / 2, Y), Color.White);
            Y += 25;
            g.DrawStringCentered(fntText, "Closed", new Vector2(X + BoxWidth / 2, Y), Color.White);
            Y += 25;
        }

        protected override ActionPanel Copy()
        {
            return new GamePreparationChangePlayerTypePopup(ListActionMenuChoice, fntText, Room, SelectedPlayerIndex);
        }

        protected override void OnCancelPanel()
        {
        }
    }
}
