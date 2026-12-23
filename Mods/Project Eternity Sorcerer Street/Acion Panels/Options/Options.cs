using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelOptions : ActionPanelSorcererStreet
    {
        private const int MenuX = 126;
        private const int MenuY = 52;
        private const int MenuWidth = 520;
        private const int FirstChoiceY = 96;
        private const int ChoiceHeight = 36;

        private readonly List<ScreenSize> ListAvailableScreenSize;
        private int CursorIndex;

        public ActionPanelOptions(SorcererStreetMap Map)
            : base("Options", Map, true)
        {
            ListAvailableScreenSize = new List<ScreenSize>();
        }

        public override void OnSelect()
        {
            if (ScreenOptions.CanChooseScreenSize())
            {
                ListAvailableScreenSize.AddRange(ScreenOptions.GetAvailableScreenSizes());
                CursorIndex = ListAvailableScreenSize.IndexOf(ScreenOptions.SelectedScreenSize);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ScreenOptions.CanChooseScreenSize())
            {
                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                if (CursorIndex < ListAvailableScreenSize.Count)
                {
                    ScreenOptions.ChooseScreenSize(ListAvailableScreenSize[CursorIndex]);
                }

                RemoveFromPanelList(this);
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = ListAvailableScreenSize.Count;
                }
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                ++CursorIndex;
                if (CursorIndex > ListAvailableScreenSize.Count)
                {
                    CursorIndex = 0;
                }
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOptions(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (!ScreenOptions.CanChooseScreenSize())
            {
                MenuHelper.DrawUnavailableMenu(g, Map.fntMenuText, "Options");
                return;
            }

            float Ratio = Constants.Height / 720f;
            int MenuHeight = FirstChoiceY + (ListAvailableScreenSize.Count + 1) * ChoiceHeight + 20;
            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(MenuX, MenuY) * Ratio, Convert.ToInt32(MenuWidth * Ratio), Convert.ToInt32(MenuHeight * Ratio));
            g.DrawString(Map.fntMenuText, "Screen Size", new Vector2(MenuX + 40, MenuY + 24) * Ratio, SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, ScreenOptions.GetMonitorDescription(), new Vector2(MenuX + 40, MenuY + 54) * Ratio, SorcererStreetMap.TextColor);

            for (int S = 0; S < ListAvailableScreenSize.Count; ++S)
            {
                DrawChoice(g, ScreenOptions.GetChoiceText(ListAvailableScreenSize[S]), S);
            }

            DrawChoice(g, "Return", ListAvailableScreenSize.Count);
            MenuHelper.DrawFingerIcon(g, new Vector2(MenuX - 26, MenuY + FirstChoiceY + CursorIndex * ChoiceHeight) * Ratio, Ratio);
        }

        private void DrawChoice(CustomSpriteBatch g, string ChoiceText, int ChoiceIndex)
        {
            float Ratio = Constants.Height / 720f;
            g.DrawString(Map.fntMenuText, ChoiceText, new Vector2(MenuX + 70, MenuY + FirstChoiceY + ChoiceIndex * ChoiceHeight) * Ratio, SorcererStreetMap.TextColor);
        }

        public override string ToString()
        {
            return "Change game settings.";
        }
    }
}
