using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    class GameOptionsMutatorsScreen : GameScreen
    {
        #region Ressources

        private Scrollbar AvailableMutatorsScrollbar;
        private Scrollbar ActiveMutatorsScrollbar;
        private TextButton AddButton;
        private TextButton AddAllButton;
        private TextButton RemoveButton;
        private TextButton RemoveAllButton;

        private IUIElement[] ArrayMenuButton;

        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntOxanimumBold;

        private Texture2D sprHighlight;

        private Texture2D sprFrameTop;
        private Texture2D sprFrameDescription;
        private Texture2D sprScrollbarBackground;
        private Texture2D sprScrollbar;

        #endregion

        #region UI

        private const int MutatorsPerWheelNotch = 3;

        private int PanelY;
        private int PanelWidth;
        private int MutatorHeight;
        private int VisibleMutatorCount;
        private Rectangle AvailableMutatorsArea;
        private Rectangle ActiveMutatorsArea;

        private int LeftPanelX;
        private int RightPanelX;

        #endregion

        private int AvailableMutatorsValue;
        private int SelectedAvailableMutatorsIndex;
        private int ActiveMutatorsValue;
        private int SelectedActiveMutatorsIndex;

        private List<Mutator> ListAvailableMutators;
        private Mutator ActiveMutator;

        private readonly RoomInformations Room;
        private readonly GameOptionsScreen Owner;

        public GameOptionsMutatorsScreen(RoomInformations Room, GameOptionsScreen Owner)
        {
            this.Room = Room;
            this.Owner = Owner;

            float Ratio = Constants.Height / 2160f;

            ListAvailableMutators = new List<Mutator>();
            AvailableMutatorsValue = 0;
            SelectedAvailableMutatorsIndex = -1;
            SelectedActiveMutatorsIndex = -1;

            LeftPanelX = (int)(394 * Ratio);
            PanelY = (int)(542 * Ratio);
            RightPanelX = (int)(2278 * Ratio);
        }

        public override void Load()
        {
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBold = Content.Load<SpriteFont>("Fonts/Oxanium Bold");

            sprHighlight = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Select Highlight");

            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            sprFrameDescription = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Description");
            sprScrollbarBackground = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Scrollbar Background");
            sprScrollbar = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Scrollbar Bar");
            float Ratio = Constants.Height / 2160f;

            PanelWidth = (int)(sprFrameTop.Width * Ratio);
            MutatorHeight = (int)(76 * Ratio);
            VisibleMutatorCount = ((int)(1050 * Ratio) - 32) / MutatorHeight;
            int ScrollbarOffsetX = PanelWidth - (int)(70 * Ratio);
            AvailableMutatorsArea = new Rectangle(LeftPanelX + 5, PanelY + 32, ScrollbarOffsetX - 10, VisibleMutatorCount * MutatorHeight);
            ActiveMutatorsArea = new Rectangle(RightPanelX + 5, PanelY + 32, ScrollbarOffsetX - 10, VisibleMutatorCount * MutatorHeight);
            AvailableMutatorsScrollbar = new Scrollbar(sprScrollbarBackground, sprScrollbar, new Vector2(LeftPanelX + ScrollbarOffsetX, AvailableMutatorsArea.Y), Ratio,
                AvailableMutatorsArea.Height, 0, OnAvailableMutatorsScrollbarChange);
            ActiveMutatorsScrollbar = new Scrollbar(sprScrollbarBackground, sprScrollbar, new Vector2(RightPanelX + ScrollbarOffsetX, ActiveMutatorsArea.Y), Ratio,
                ActiveMutatorsArea.Height, 0, OnActiveMutatorsScrollbarChange);

            int ButtonsX = (int)(1912 * Ratio);
            int ButtonsY = (int)(770 * Ratio);
            AddButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Add}}", "Deathmatch/Lobby Menu/Room/Button Small", new Vector2(ButtonsX, ButtonsY), 4, 1, Ratio, OnButtonOver, OnAddPressed);
            ButtonsY += (int)(132 * Ratio);
            AddAllButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Add All}}", "Deathmatch/Lobby Menu/Room/Button Small", new Vector2(ButtonsX, ButtonsY), 4, 1, Ratio, OnButtonOver, OnAddAllPressed);
            ButtonsY += (int)(306 * Ratio);
            RemoveButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Remove}}", "Deathmatch/Lobby Menu/Room/Button Small", new Vector2(ButtonsX, ButtonsY), 4, 1, Ratio, OnButtonOver, OnRemovePressed);
            ButtonsY += (int)(132 * Ratio);
            RemoveAllButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Remove All}}", "Deathmatch/Lobby Menu/Room/Button Small", new Vector2(ButtonsX, ButtonsY), 4, 1, Ratio, OnButtonOver, OnRemoveAllPressed);

            ArrayMenuButton = new IUIElement[]
            {
                AvailableMutatorsScrollbar, ActiveMutatorsScrollbar,
                AddButton, AddAllButton, RemoveButton, RemoveAllButton,
            };
        }

        private void OnAvailableMutatorsScrollbarChange(float ScrollbarValue)
        {
            AvailableMutatorsValue = (int)Math.Round(ScrollbarValue);
        }

        private void OnActiveMutatorsScrollbarChange(float ScrollbarValue)
        {
            ActiveMutatorsValue = (int)Math.Round(ScrollbarValue);
        }

        private void UpdateListSizes()
        {
            SelectedAvailableMutatorsIndex = Math.Min(SelectedAvailableMutatorsIndex, ListAvailableMutators.Count - 1);
            SelectedActiveMutatorsIndex = Math.Min(SelectedActiveMutatorsIndex, Room.ListMutator.Count - 1);
            AvailableMutatorsScrollbar.ChangeMaxValue(ListAvailableMutators.Count - VisibleMutatorCount);
            ActiveMutatorsScrollbar.ChangeMaxValue(Room.ListMutator.Count - VisibleMutatorCount);
        }

        private void OnButtonOver()
        {
            Owner.sndButtonOver.Play();
        }

        private void OnAddPressed()
        {
            if (SelectedAvailableMutatorsIndex >= 0)
            {
                Owner.sndButtonClick.Play();
                Room.ListMutator.Add(ListAvailableMutators[SelectedAvailableMutatorsIndex]);
                ListAvailableMutators.RemoveAt(SelectedAvailableMutatorsIndex);
                UpdateListSizes();
            }
        }

        private void OnAddAllPressed()
        {
            if (ListAvailableMutators.Count > 0)
            {
                Owner.sndButtonClick.Play();
                Room.ListMutator.AddRange(ListAvailableMutators);
                ListAvailableMutators.Clear();
                UpdateListSizes();
            }
        }

        private void OnRemovePressed()
        {
            if (SelectedActiveMutatorsIndex >= 0)
            {
                Owner.sndButtonClick.Play();
                ListAvailableMutators.Add(Room.ListMutator[SelectedActiveMutatorsIndex]);
                Room.ListMutator.RemoveAt(SelectedActiveMutatorsIndex);
                UpdateListSizes();
            }
        }

        private void OnRemoveAllPressed()
        {
            if (Room.ListMutator.Count > 0)
            {
                Owner.sndButtonClick.Play();
                ListAvailableMutators.AddRange(Room.ListMutator);
                Room.ListMutator.Clear();
                UpdateListSizes();
            }
        }

        public override void Update(GameTime gameTime)
        {
            foreach (IUIElement ActiveButton in ArrayMenuButton)
            {
                ActiveButton.Update(gameTime);
            }

            AvailableMutatorsScrollbar.UpdateMouseWheel(AvailableMutatorsArea, MutatorsPerWheelNotch);
            ActiveMutatorsScrollbar.UpdateMouseWheel(ActiveMutatorsArea, MutatorsPerWheelNotch);

            if (MouseHelper.InputLeftButtonPressed())
            {
                int HoveredAvailableMutatorIndex = GetMutatorIndexUnderMouse(AvailableMutatorsArea, AvailableMutatorsValue, ListAvailableMutators);
                if (HoveredAvailableMutatorIndex >= 0)
                {
                    SelectedAvailableMutatorsIndex = HoveredAvailableMutatorIndex;
                    ActiveMutator = ListAvailableMutators[HoveredAvailableMutatorIndex];
                }

                int HoveredActiveMutatorIndex = GetMutatorIndexUnderMouse(ActiveMutatorsArea, ActiveMutatorsValue, Room.ListMutator);
                if (HoveredActiveMutatorIndex >= 0)
                {
                    SelectedActiveMutatorsIndex = HoveredActiveMutatorIndex;
                    ActiveMutator = Room.ListMutator[HoveredActiveMutatorIndex];
                }
            }
        }

        private int GetMutatorIndexUnderMouse(Rectangle MutatorsArea, int FirstVisibleMutatorIndex, List<Mutator> ListMutator)
        {
            if (!MutatorsArea.Contains(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y))
            {
                return -1;
            }

            int MutatorIndex = FirstVisibleMutatorIndex + (MouseHelper.MouseStateCurrent.Y - MutatorsArea.Y) / MutatorHeight;
            if (MutatorIndex >= ListMutator.Count)
            {
                return -1;
            }

            return MutatorIndex;
        }

        public void UpdateMutators()
        {
            Room.ListMutator.Clear();

            foreach (string ActiveMutatorName in Room.ListMandatoryMutator)
            {
                Mutator FoundMutator;

                if (BattleMap.DicBattmeMapType[Room.MapModName].Params.DicMutator.TryGetValue(ActiveMutatorName, out FoundMutator))
                {
                    Room.ListMutator.Add(FoundMutator);
                }
            }

            UpdateAvailableMutators();
        }

        public void UpdateAvailableMutators()
        {
            ListAvailableMutators.Clear();
            foreach (Mutator AvailableMutator in BattleMap.DicBattmeMapType[Room.MapModName].Params.DicMutator.Values)
            {
                if (!Room.ListMutator.Contains(AvailableMutator))
                {
                    ListAvailableMutators.Add(AvailableMutator);
                }
            }

            UpdateListSizes();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            int DrawX = LeftPanelX;
            int DrawY = PanelY;
            int BoxHeight = (int)(994 * Ratio);
            g.DrawStringCentered(fntOxanimumBold, "Available Mutators", new Vector2(DrawX + (sprFrameTop.Width / 2) * Ratio, DrawY), ColorText);

            DrawY += (int)(42 * Ratio);
            g.Draw(sprFrameTop, new Vector2(DrawX, DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.Draw(sprPixel, new Rectangle((int)(DrawX), (int)(DrawY + sprFrameTop.Height * Ratio), (int)(sprFrameTop.Width * Ratio), BoxHeight), ColorBox);
            g.Draw(sprFrameTop, new Vector2(DrawX, DrawY + sprFrameTop.Height * Ratio + BoxHeight), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.FlipVertically, 0.9f);

            DrawMutators(g, AvailableMutatorsArea, AvailableMutatorsValue, SelectedAvailableMutatorsIndex, ListAvailableMutators);

            DrawX = RightPanelX;
            DrawY = PanelY;
            g.DrawStringCentered(fntOxanimumBold, "Active Mutators", new Vector2(DrawX + (sprFrameTop.Width / 2) * Ratio, DrawY), ColorText);

            DrawY += (int)(42 * Ratio);
            g.Draw(sprFrameTop, new Vector2(DrawX, DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.Draw(sprPixel, new Rectangle((int)(DrawX), (int)(DrawY + sprFrameTop.Height * Ratio), (int)(sprFrameTop.Width * Ratio), BoxHeight), ColorBox);
            g.Draw(sprFrameTop, new Vector2(DrawX, DrawY + sprFrameTop.Height * Ratio + BoxHeight), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.FlipVertically, 0.9f);

            DrawMutators(g, ActiveMutatorsArea, ActiveMutatorsValue, SelectedActiveMutatorsIndex, Room.ListMutator);

            int DescriptionBoxY = (int)(1650 * Ratio);
            int DescriptionWidth = (int)(sprFrameDescription.Width * Ratio * 0.95f);
            int DescriptionHeight = (int)(sprFrameDescription.Height * Ratio * 0.95f);
            DrawX = LeftPanelX;

            g.Draw(sprFrameDescription, new Vector2(DrawX, DescriptionBoxY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.DrawStringRightAligned(fntOxanimumBold, "Mutator Details", new Vector2(3300 * Ratio, 1690 * Ratio), ColorText);

            if (ActiveMutator != null)
            {
                DrawY = DescriptionBoxY + (int)(150 * Ratio);
                foreach (string DescriptionLine in TextHelper.FitToWidth(fntOxanimumRegular, ActiveMutator.Description, DescriptionWidth - 30))
                {
                    g.DrawString(fntOxanimumRegular, DescriptionLine, new Vector2(LeftPanelX + 15, DrawY), ColorText);
                    DrawY += fntOxanimumRegular.LineSpacing;
                }
            }

            foreach (IUIElement ActiveButton in ArrayMenuButton)
            {
                ActiveButton.Draw(g);
            }
        }

        private void DrawMutators(CustomSpriteBatch g, Rectangle MutatorsArea, int FirstVisibleMutatorIndex, int SelectedMutatorIndex, List<Mutator> ListMutator)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            int HoveredMutatorIndex = GetMutatorIndexUnderMouse(MutatorsArea, FirstVisibleMutatorIndex, ListMutator);
            int LastVisibleMutatorIndex = Math.Min(ListMutator.Count, FirstVisibleMutatorIndex + VisibleMutatorCount);
            for (int M = FirstVisibleMutatorIndex; M < LastVisibleMutatorIndex; M++)
            {
                Rectangle MutatorBox = new Rectangle(MutatorsArea.X, MutatorsArea.Y + (M - FirstVisibleMutatorIndex) * MutatorHeight, MutatorsArea.Width, MutatorHeight);
                if (M == HoveredMutatorIndex)
                {
                    g.Draw(sprPixel, MutatorBox, Color.FromNonPremultiplied(255, 255, 255, 127));
                }

                if (M == SelectedMutatorIndex)
                {
                    g.Draw(sprHighlight, new Vector2(MutatorBox.X, MutatorBox.Y), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
                }

                g.DrawString(fntOxanimumRegular, ListMutator[M].Name, new Vector2(MutatorBox.X, MutatorBox.Y), ColorText);
            }
        }

        public override string ToString()
        {
            return "Mutators";
        }
    }
}
