using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    class LocalPlayerProfileSelectionScreen : GameScreen
    {
        private FMODSound sndButtonOver;
        private FMODSound sndButtonClick;


        private SpriteFont fntOxanimumBold;
        private SpriteFont fntOxanimumLightBigger;

        private Texture2D sprBackground;
        private Texture2D sprSelector;

        private Texture2D sprScrollbarBackground;
        private Texture2D sprScrollbar;

        private Scrollbar ProfilesScrollbar;
        private TextButton ConfirmButton;
        private TextButton CancelButton;

        private IUIElement[] ArrayUIElement;

        private const int VisibleProfileCount = 4;

        private int SelectedProfileIndex;
        private int FirstVisibleProfileIndex;
        private Rectangle ProfileListArea;
        private List<string> ListPlayerProfile;
        private readonly OnlinePlayerBase ActivePlayer;

        public LocalPlayerProfileSelectionScreen(OnlinePlayerBase ActivePlayer)
        {
            this.ActivePlayer = ActivePlayer;
        }

        public override void Load()
        {
            sndButtonOver = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Over.wav");
            sndButtonClick = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Click.wav");

            fntOxanimumBold = Content.Load<SpriteFont>("Fonts/Oxanium Bold");
            fntOxanimumLightBigger = Content.Load<SpriteFont>("Fonts/Oxanium Light Bigger");

            sprBackground = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Popup/Popup Large");
            sprSelector = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Popup/Popup Selector");

            sprScrollbarBackground = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Interactive/Scrollbar Frame");
            sprScrollbar = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Interactive/Scrollbar Bar");

            ListPlayerProfile = ActivePlayer.GetProfileNames();

            float Ratio = Constants.Height / 2160f;
            int MenuWidth = (int)(sprBackground.Width * Ratio);
            int MenuHeight = (int)(sprBackground.Height * Ratio);
            int MenuX = Constants.Width / 2 - MenuWidth / 2;
            int MenuY = Constants.Height / 2 - MenuHeight / 2;

            ProfileListArea = new Rectangle((int)(MenuX + 120 * Ratio), (int)(MenuY + 250 * Ratio), (int)(MenuWidth - 270 * Ratio), (int)(120 * Ratio) * VisibleProfileCount);
            ProfilesScrollbar = new Scrollbar(sprScrollbarBackground, sprScrollbar, new Vector2(MenuX + MenuWidth - 120 * Ratio, ProfileListArea.Y), Ratio, ProfileListArea.Height,
                ListPlayerProfile.Count - VisibleProfileCount, OnProfileScrollbarChange);

            ConfirmButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Bigger}{Centered}{Color:243, 243, 243, 255}Confirm}}", "Deathmatch/Lobby Menu/Popup/Button Small Blue", new Vector2((int)(MenuX + MenuWidth - 700 * Ratio), (int)(MenuY + MenuHeight - 150 * Ratio)), 4, 1, Ratio, OnButtonOver, OnConfirmButtonPressed);

            CancelButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Bigger}{Centered}{Color:243, 243, 243, 255}Close}}", "Deathmatch/Lobby Menu/Popup/Button Small Grey", new Vector2((int)(MenuX + MenuWidth - 300 * Ratio), (int)(MenuY + MenuHeight - 150 * Ratio)), 4, 1, Ratio, OnButtonOver, OnCancelButtonPressed);

            ArrayUIElement = new IUIElement[]
            {
                ProfilesScrollbar, ConfirmButton, CancelButton,
            };
        }

        public override void Update(GameTime gameTime)
        {
            foreach (IUIElement ActiveUIElement in ArrayUIElement)
            {
                ActiveUIElement.Update(gameTime);
            }

            ProfilesScrollbar.UpdateMouseWheel(ProfileListArea, 1);

            int HoveredProfileIndex = GetProfileIndexUnderMouse();
            if (HoveredProfileIndex >= 0 && InputHelper.InputConfirmPressed())
            {
                SelectedProfileIndex = HoveredProfileIndex;
            }
        }

        private int GetProfileIndexUnderMouse()
        {
            if (!ProfileListArea.Contains(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y))
            {
                return -1;
            }

            int ProfileIndex = FirstVisibleProfileIndex + (MouseHelper.MouseStateCurrent.Y - ProfileListArea.Y) * VisibleProfileCount / ProfileListArea.Height;
            if (ProfileIndex >= ListPlayerProfile.Count)
            {
                return -1;
            }

            return ProfileIndex;
        }

        private void OnButtonOver()
        {
            sndButtonOver.Play();
        }

        private void OnConfirmButtonPressed()
        {
            sndButtonClick.Play();

            ActivePlayer.Name = ListPlayerProfile[SelectedProfileIndex];
            ActivePlayer.LoadLocally(GameScreen.ContentFallback);

            RemoveScreen(this);
        }

        private void OnCancelButtonPressed()
        {
            sndButtonClick.Play();
            RemoveScreen(this);
        }

        private void OnProfileScrollbarChange(float ScrollbarValue)
        {
            FirstVisibleProfileIndex = (int)Math.Round(ScrollbarValue);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            int MenuWidth = (int)(sprBackground.Width * Ratio);
            int MenuHeight = (int)(sprBackground.Height * Ratio);
            float MenuX = Constants.Width / 2 - MenuWidth / 2;
            float MenuY = Constants.Height / 2 - MenuHeight / 2;

            Color WhiteText = Color.FromNonPremultiplied(233, 233, 233, 255);
            Color BlackText = Color.FromNonPremultiplied(65, 70, 65, 255);

            g.Draw(sprBackground, new Vector2(MenuX, MenuY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 1f);

            g.DrawStringRightAligned(fntOxanimumBold, "Select Profile", new Vector2(MenuX + MenuWidth - 40 * Ratio, MenuY + 70 * Ratio), WhiteText);

            g.Draw(sprPixel, new Rectangle((int)(MenuX + 100 * Ratio), (int)(MenuY + 210 * Ratio), (int)(1900 * Ratio), (int)(2 * Ratio)), BlackText);
            g.Draw(sprPixel, new Rectangle((int)(MenuX + 100 * Ratio), (int)(MenuY + 750 * Ratio), (int)(1900 * Ratio), (int)(2 * Ratio)), BlackText);

            float DrawY = ProfileListArea.Y;

            int HoveredProfileIndex = GetProfileIndexUnderMouse();
            int LastVisibleProfileIndex = Math.Min(ListPlayerProfile.Count, FirstVisibleProfileIndex + VisibleProfileCount);
            for (int P = FirstVisibleProfileIndex; P < LastVisibleProfileIndex; P++)
            {
                string ActiveProfileName = ListPlayerProfile[P];

                if (P == SelectedProfileIndex || P == HoveredProfileIndex)
                {
                    g.Draw(sprSelector, new Vector2((int)(MenuX + 120 * Ratio), (int)DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 1f);
                    g.DrawString(fntOxanimumBold, ActiveProfileName, new Vector2(MenuX + 150 * Ratio, DrawY + 24 * Ratio), WhiteText);
                }
                else
                {
                    g.DrawString(fntOxanimumBold, ActiveProfileName, new Vector2(MenuX + 150 * Ratio, DrawY + 24 * Ratio), BlackText);
                }

                DrawY += ProfileListArea.Height / VisibleProfileCount;
            }

            foreach (IUIElement ActiveUIElement in ArrayUIElement)
            {
                ActiveUIElement.Draw(g);
            }
        }
    }
}
