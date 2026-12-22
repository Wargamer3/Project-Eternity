using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The title's New Game and Continue (TitleDraw), shown once there is a save to go on with.
    /// </summary>
    public class BrightSky2StartMenu
    {
        public enum MenuResults { None, NewGame, Continue, Closed }

        private const int CommandNewGame = 0;
        private const int CommandContinue = 1;
        private const int CommandCount = 2;
        private const int CommandLeft = 151;
        private const int CommandTop = 256;
        private const int CommandDrop = 58;
        private const int ShadowOffset = 4;
        private const int HandLeft = 32;
        private const int HandDrop = 11;
        private const int FullAlpha = 128;
        private static readonly Rectangle LogoSource = new Rectangle(0, 0, 512, 416);
        private static readonly Rectangle[] ArrayCommandSource = { new Rectangle(302, 40, 210, 54), new Rectangle(302, 94, 210, 54) };

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly BrightSky2SaveMenu SaveMenu;
        private readonly Texture2D LogoSheet;
        private readonly Texture2D TextSheet;
        private int Cursor;
        private int CursorTime;

        public BrightSky2StartMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, BrightSky2SaveMenu SaveMenu, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.SaveMenu = SaveMenu;
            LogoSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.TitleTextureFolder,
                BrightSky2Content.TitleLogoPictureName), ListLoadError);
            TextSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.TitleTextureFolder,
                BrightSky2Content.TitleTextPictureName), ListLoadError);
            Cursor = CommandContinue;
            CursorTime = 0;
        }

        public MenuResults Update(VillageMenuPad Pad, List<int> ListSound)
        {
            ++CursorTime;
            if (Pad.IsUpPressed || Pad.IsDownPressed)
            {
                Cursor = (Cursor + 1) % CommandCount;
                ListSound.Add(BrightSky2SaveMenu.SoundCursor);
            }

            if (Pad.IsConfirmPressed)
            {
                ListSound.Add(BrightSky2SaveMenu.SoundDecide);
                if (Cursor == CommandNewGame)
                {
                    return MenuResults.NewGame;
                }

                return MenuResults.Continue;
            }

            if (Pad.IsCancelPressed)
            {
                return MenuResults.Closed;
            }

            return MenuResults.None;
        }

        public void Draw(CustomSpriteBatch g)
        {
            SaveMenu.DrawBack(g);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (LogoSheet != null && TextSheet != null)
            {
                g.Draw(LogoSheet, LogoSource, LogoSource, Color.White);
                for (int C = 0; C < CommandCount; ++C)
                {
                    int Top = CommandTop + C * CommandDrop;
                    Rectangle Source = ArrayCommandSource[C];
                    g.Draw(TextSheet, new Rectangle(CommandLeft + ShadowOffset, Top + ShadowOffset, Source.Width, Source.Height), Source,
                        BrightSkyInterface.GetColor(0, 0, 0, FullAlpha / 3));
                    g.Draw(TextSheet, new Rectangle(CommandLeft, Top, Source.Width, Source.Height), Source, Color.White);
                }
            }

            Window.DrawSelectCursor(g, CommandLeft - HandLeft, CommandTop + Cursor * CommandDrop + HandDrop, CursorTime, FullAlpha);
            g.End();
        }
    }
}
