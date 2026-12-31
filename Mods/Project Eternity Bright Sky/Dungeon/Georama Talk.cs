using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A talk with a villager (EdTalkModeInit and EdTalkMode, ED_MODE_TALK): program 256 left its messages (_SET_TALK_MES) and its menu
    /// (_SET_TALK_SELECT_MES). With a menu, its question (a talk message) shows with the hand on a row, as many rows as messages; OK on a row
    /// shows that row's message, Cancel ends the talk. Without one (the first meeting) the first message shows at once. OK on a message shown
    /// in full turns its page or ends the talk, Cancel too; before that it shows the page at once. The player and the villager turn 0.1 a tick
    /// toward each other; the villager talks (motion 3) while a message shows and stands (motion 0) at the menu. In a town the camera stands at
    /// one of three places beside the two, at 15 over their middle, turned with the player's look at the villager; a standing villager's always
    /// the first, a walker's drawn at random.
    /// The "What do you need for your home?" row (menu 0, row 3) marks the villager's chips on the Atla board (SV_GRD_NPC.flags 2). A shop menu's
    /// first row (kind 1 to 3) ends the talk on the shop of the first message (EdSetShopNo).
    /// Each message shows in a balloon (EditMes1, MessageBubble) that grows anew for it; its text types on only once the balloon is whole,
    /// and OK on the menu waits for it. A message's balloon is placed by the villager with its tail at him, the menu's by the player.
    /// </summary>
    public class GeoramaTalk
    {
        public enum TalkModes { Closed, Select, Message }

        public const int NoShop = -1;

        /// <summary>
        /// _SET_TALK_SELECT_MES's kinds: none (a lone message), the villager's menu, then the shop menus.
        /// </summary>
        public const int NoMenu = -1;
        public const int VillagerMenu = 0;
        public const int FirstShopMenu = 1;
        public const int LastShopMenu = 3;

        /// <summary>
        /// Kind 3 runs its first message as an event (EdTalkMode's return 4); kind 4 opens the shop of the row chosen past the first.
        /// </summary>
        public const int EventMenu = 3;
        public const int ShopListMenu = 4;
        public const int NoEvent = -1;

        /// <summary>
        /// The villager menu's row that asks what the home needs.
        /// </summary>
        public const int AskHomeRow = 3;
        /// <summary>
        /// The number that stands for the row asking for work among the talk's messages, whose text is not the game's.
        /// </summary>
        public const int WorkMessage = int.MaxValue;
        public const float TurnStep = 0.1f;
        public const float CameraLift = 15f;
        public const int CameraViewCount = 3;

        /// <summary>
        /// TalkCamera's places beside the two (talk_camera 0 to 2), turned with the player's look at the villager.
        /// </summary>
        private static readonly Vector3[] ArrayCameraOffset = { new Vector3(-18.8f, 7.1f, -21.3f), new Vector3(21.0f, 6.5f, -5.7f),
            new Vector3(22.6f, 6.9f, 16.5f) };

        public readonly DungeonEventWindow Window;
        public readonly MessageBubble Bubble;
        public readonly List<int> ListMessage;
        public TalkModes Mode;
        public int Slot;
        public int Villager;
        public int CameraView;
        public int MenuKind;
        public int MenuMessage;
        public int Selection;

        /// <summary>
        /// Set as the talk ends on a shop row: the shop of the first message.
        /// </summary>
        public int ShopNumber;

        /// <summary>
        /// Set as the talk ends on an event row: the event program to run.
        /// </summary>
        public int EventNumber;

        /// <summary>
        /// Set as the "What do you need for your home?" row is chosen, for the screen to mark the villager.
        /// </summary>
        public bool IsHomeAsked;

        /// <summary>
        /// Set as the row asking for work is chosen, for the screen to answer (ShowText).
        /// </summary>
        public bool IsWorkAsked;

        private DungeonEventMessage AllyHello;

        public GeoramaTalk(Random Randomizer)
        {
            AllyHello = null;
            Window = new DungeonEventWindow();
            Bubble = new MessageBubble(Randomizer);
            ListMessage = new List<int>();
            Mode = TalkModes.Closed;
            Slot = GeoramaVillagers.NoSlot;
            Villager = GeoramaVillager.NoVillager;
            CameraView = 0;
            MenuKind = NoMenu;
            MenuMessage = 0;
            Selection = 0;
            ShopNumber = NoShop;
            EventNumber = NoEvent;
            IsHomeAsked = false;
            IsWorkAsked = false;
        }

        public bool IsOpen
        {
            get
            {
                return Mode != TalkModes.Closed;
            }
        }

        /// <summary>
        /// EdTalkModeInit and the talk's first tick: the menu on its first row, or the first message. HasWork adds the row of VillagerQuests to the menu.
        /// AllyHello is the answer to an ally's hello, or null for the game's.
        /// </summary>
        public void Open(int Slot, int Villager, int CameraView, List<int> ListTalkMessage, int MenuKind, int MenuMessage, DungeonEventScript Script,
            bool HasWork, DungeonEventMessage AllyHello)
        {
            this.Slot = Slot;
            this.Villager = Villager;
            this.CameraView = CameraView;
            this.MenuKind = MenuKind;
            this.MenuMessage = MenuMessage;
            this.AllyHello = AllyHello;
            ListMessage.Clear();
            foreach (int ActiveMessage in ListTalkMessage)
            {
                ListMessage.Add(ActiveMessage);
            }

            Selection = 0;
            ShopNumber = NoShop;
            EventNumber = NoEvent;
            IsHomeAsked = false;
            IsWorkAsked = false;
            if (MenuKind >= 0)
            {
                Mode = TalkModes.Select;
                DungeonEventMessage Menu = Script.MakeTalkMessage(MenuMessage);
                if (HasWork && MenuKind != ShopListMenu && Menu.ListPage.Count > 0)
                {
                    ListMessage.Insert(GetRowCount(), WorkMessage);
                    Menu.ListPage[0].Add(new DungeonEventLine(VillagerQuests.MenuRow, VillagerQuests.MenuRow));
                }

                Window.Open(Menu);
                Window.SetDrawSpeed(0f);
                Window.SetCursor(0);
                OpenBubble();
                return;
            }

            ShowMessage(0, Script);
        }

        public void Close()
        {
            Mode = TalkModes.Closed;
            Window.Close();
        }

        /// <summary>
        /// The menu's rows: the messages set, up to the first left out (-1).
        /// </summary>
        public int GetRowCount()
        {
            int Rows = 0;
            while (Rows < ListMessage.Count && ListMessage[Rows] >= 0)
            {
                ++Rows;
            }

            return Rows;
        }

        private void ShowMessage(int Row, DungeonEventScript Script)
        {
            if (Row < 0 || Row >= ListMessage.Count || ListMessage[Row] < 0)
            {
                Close();
                return;
            }

            Mode = TalkModes.Message;
            Window.Open(Script.MakeTalkMessage(ListMessage[Row]));
            OpenBubble();
        }

        /// <summary>
        /// The villager says something that is not in the game's messages.
        /// </summary>
        public void ShowText(string Text)
        {
            ShowText(VillagerQuests.CreateMessage(Text));
        }

        private void ShowText(DungeonEventMessage Text)
        {
            Mode = TalkModes.Message;
            Window.Open(Text);
            OpenBubble();
        }

        /// <summary>
        /// The menu's "Hello.", which comes after the shop in a shopkeeper's.
        /// </summary>
        private int GetHelloRow()
        {
            if (MenuKind == VillagerMenu)
            {
                return 0;
            }

            return 1;
        }

        /// <summary>
        /// MakeMesWin: the balloon sized to the window's new message, growing again.
        /// </summary>
        private void OpenBubble()
        {
            int Columns;
            int Rows;
            Window.GetTextSize(out Columns, out Rows);
            Bubble.Open(Columns, Rows);
        }

        /// <summary>
        /// AutoSetSub and AutoSet with the two characters' points on the screen: a message is the villager's, the menu the player's.
        /// </summary>
        public void PlaceBubble(Point PlayerPoint, Point VillagerPoint)
        {
            if (Mode == TalkModes.Message)
            {
                Bubble.AutoSet(VillagerPoint.X, VillagerPoint.Y, PlayerPoint.X, PlayerPoint.Y);
            }
            else
            {
                Bubble.AutoSet(PlayerPoint.X, PlayerPoint.Y, VillagerPoint.X, VillagerPoint.Y);
            }
        }

        /// <summary>
        /// The balloon, then its text once it is whole.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface)
        {
            if (!IsOpen)
            {
                return;
            }

            Bubble.Draw(g);
            if (Bubble.IsGrown)
            {
                Window.DrawText(g, Interface, Bubble.TextX, Bubble.TextY, Bubble.TextColumns, Bubble.TextRows, GaijiFont.BalloonStyle);
            }
        }

        /// <summary>
        /// A talk tick. False once the talk ends.
        /// </summary>
        public bool Update(bool IsConfirm, bool IsCancel, bool IsUp, bool IsDown, DungeonEventScript Script)
        {
            if (Mode == TalkModes.Closed)
            {
                return false;
            }

            Bubble.Step();
            if (Bubble.IsGrown)
            {
                Window.Update();
            }

            if (Mode == TalkModes.Select)
            {
                int Rows = Math.Max(1, GetRowCount());
                if (IsUp)
                {
                    Selection = (Selection + Rows - 1) % Rows;
                    Window.SetCursor(Selection);
                }

                if (IsDown)
                {
                    Selection = (Selection + 1) % Rows;
                    Window.SetCursor(Selection);
                }

                if (IsCancel)
                {
                    Close();
                    return false;
                }

                if (IsConfirm && Bubble.IsGrown)
                {
                    if (Selection < ListMessage.Count && ListMessage[Selection] == WorkMessage)
                    {
                        IsWorkAsked = true;
                        return true;
                    }

                    if (AllyHello != null && Selection == GetHelloRow())
                    {
                        ShowText(AllyHello);
                        return true;
                    }

                    if (MenuKind == VillagerMenu && Selection == AskHomeRow)
                    {
                        IsHomeAsked = true;
                    }

                    if (MenuKind >= FirstShopMenu && MenuKind <= LastShopMenu && Selection == 0)
                    {
                        if (MenuKind == EventMenu)
                        {
                            EventNumber = ListMessage[0];
                        }
                        else
                        {
                            ShopNumber = ListMessage[0];
                        }

                        Close();
                        return false;
                    }

                    if (MenuKind == ShopListMenu && Selection > 0)
                    {
                        ShopNumber = ListMessage[Selection];
                        Close();
                        return false;
                    }

                    ShowMessage(Selection, Script);
                }

                return IsOpen;
            }

            if (IsConfirm || IsCancel)
            {
                if (Window.IsComplete)
                {
                    Close();
                    return false;
                }

                if (Window.IsWaiting)
                {
                    Window.NextPage();
                }
                else
                {
                    Window.SetDrawSpeed(0f);
                }
            }

            return true;
        }

        /// <summary>
        /// The talker's motion: talking while a message shows, standing at the menu.
        /// </summary>
        public int GetVillagerMotion()
        {
            if (Mode == TalkModes.Message)
            {
                return GeoramaVillager.TalkMotion;
            }

            return GeoramaVillager.StandMotion;
        }

        /// <summary>
        /// TalkMode's camera: at 15 over the two's middle, eye at the view's place turned with the player's look at the villager.
        /// </summary>
        public void GetCamera(Vector3 PlayerPosition, Vector3 VillagerPosition, out Vector3 Eye, out Vector3 LookAt)
        {
            Vector3 Look = VillagerPosition - PlayerPosition;
            float Yaw = (float)Math.Atan2(Look.X, Look.Z);
            LookAt = (PlayerPosition + VillagerPosition) * 0.5f + new Vector3(0f, CameraLift, 0f);
            Eye = LookAt + Vector3.Transform(ArrayCameraOffset[MathHelper.Clamp(CameraView, 0, CameraViewCount - 1)], Matrix.CreateRotationY(Yaw));
        }
    }
}
