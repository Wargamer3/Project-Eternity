using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The title's New Game, Continue and Extras (TitleDraw). The extras, dark until a save opens them, have their own page with Spheda's nine holes and the
    /// free race of the fish. Left alone, the title shows its movie.
    /// </summary>
    public class BrightSky2StartMenu
    {
        public enum MenuResults { None, NewGame, Continue, Spheda, FreeRace, Closed }

        private enum MovieSteps { None, FadeOut, Playing, Leaving }

        private const int CommandNewGame = 0;
        private const int CommandContinue = 1;
        private const int CommandExtras = 2;

        /// <summary>
        /// A page of one extra has it in the middle; each one more lifts the first.
        /// </summary>
        private const int ExtrasMiddle = 321;
        private const int ExtrasLift = 27;
        private const int ExtrasDrop = 60;
        private const int CommandLeft = 151;
        private const int CommandTop = 236;
        private const int CommandDrop = 58;
        private const int ShadowOffset = 4;
        private const int HandLeft = 32;
        private const int HandDrop = 11;
        private const int FullAlpha = 128;
        private const int ClosedGrey = 0x48;
        private const int SoundCancel = 5;

        /// <summary>
        /// How long the title waits for a key before its movie (TitleRushWaitCount), the first time and the next ones, and its fades.
        /// </summary>
        private const int FirstMovieWait = 900;
        private const int NextMovieWait = 1500;
        private const int MovieFadeTicks = 30;
        private const int MovieLeaveTicks = 100;
        private const int TitleFadeTicks = 100;
        private static readonly Rectangle LogoSource = new Rectangle(0, 0, 512, 416);
        private static readonly Rectangle[] ArrayCommandSource = { new Rectangle(302, 40, 210, 54), new Rectangle(302, 94, 210, 54), new Rectangle(302, 256, 210, 54) };
        private static readonly Rectangle SphedaSource = new Rectangle(92, 256, 210, 54);
        private static readonly Rectangle FreeRaceSource = new Rectangle(92, 202, 210, 54);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly BrightSky2SaveMenu SaveMenu;
        private readonly DarkCloud2MoviePlayer Movies;
        private readonly StoryEventFade Fade;
        private readonly Texture2D LogoSheet;
        private readonly Texture2D TextSheet;

        /// <summary>
        /// The extras a save opened, and their pictures.
        /// </summary>
        private readonly List<MenuResults> ListExtra;
        private readonly List<Rectangle> ListExtraSource;
        private bool IsOnExtras;
        private int Cursor;
        private int ExtraCursor;
        private int CursorTime;
        private MovieSteps MovieStep;
        private int IdleTime;
        private int MovieWait;

        public BrightSky2StartMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, BrightSky2SaveMenu SaveMenu, DarkCloud2MoviePlayer Movies,
            bool HasSave, bool IsSphedaOpen, bool IsFreeRaceOpen, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.SaveMenu = SaveMenu;
            this.Movies = Movies;
            Fade = new StoryEventFade();
            MovieStep = MovieSteps.None;
            IdleTime = 0;
            MovieWait = FirstMovieWait;
            ListExtra = new List<MenuResults>();
            ListExtraSource = new List<Rectangle>();
            if (IsSphedaOpen)
            {
                ListExtra.Add(MenuResults.Spheda);
                ListExtraSource.Add(SphedaSource);
            }

            if (IsFreeRaceOpen)
            {
                ListExtra.Add(MenuResults.FreeRace);
                ListExtraSource.Add(FreeRaceSource);
            }

            IsOnExtras = false;
            LogoSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.TitleTextureFolder,
                BrightSky2Content.TitleLogoPictureName), ListLoadError);
            TextSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.TitleTextureFolder,
                BrightSky2Content.TitleTextPictureName), ListLoadError);
            Cursor = CommandNewGame;
            if (HasSave)
            {
                Cursor = CommandContinue;
            }

            ExtraCursor = 0;
            CursorTime = 0;
        }

        public MenuResults Update(VillageMenuPad Pad, bool IsStartPressed, List<int> ListSound)
        {
            ++CursorTime;
            Fade.Step();
            bool IsKeyPressed = IsStartPressed || Pad.IsConfirmPressed || Pad.IsCancelPressed || Pad.IsUpPressed || Pad.IsDownPressed;
            if (UpdateMovie(IsKeyPressed))
            {
                return MenuResults.None;
            }

            if (IsOnExtras)
            {
                return UpdateExtras(Pad, ListSound);
            }

            if (Pad.IsUpPressed)
            {
                Cursor = (Cursor + ArrayCommandSource.Length - 1) % ArrayCommandSource.Length;
                ListSound.Add(BrightSky2SaveMenu.SoundCursor);
            }
            else if (Pad.IsDownPressed)
            {
                Cursor = (Cursor + 1) % ArrayCommandSource.Length;
                ListSound.Add(BrightSky2SaveMenu.SoundCursor);
            }

            if (Pad.IsConfirmPressed && Cursor == CommandExtras && ListExtra.Count == 0)
            {
                ListSound.Add(SoundCancel);
                return MenuResults.None;
            }

            if (Pad.IsConfirmPressed)
            {
                ListSound.Add(BrightSky2SaveMenu.SoundDecide);
                if (Cursor == CommandExtras)
                {
                    IsOnExtras = true;
                    ExtraCursor = 0;
                    return MenuResults.None;
                }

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

        /// <summary>
        /// The movie of a title left alone (RushMovieKey), which any key ends; tells whether it takes the place of the menu.
        /// </summary>
        private bool UpdateMovie(bool IsKeyPressed)
        {
            switch (MovieStep)
            {
                case MovieSteps.FadeOut:
                    if (Fade.IsEnd)
                    {
                        Fade.Clear();
                        Movies.Play(DarkCloud2MoviePlayer.TitleMovie);
                        MovieStep = MovieSteps.Playing;
                    }

                    return true;

                case MovieSteps.Playing:
                    if (Movies.CheckEnd() || IsKeyPressed)
                    {
                        Fade.FadeOut(MovieLeaveTicks, Vector3.Zero);
                        MovieStep = MovieSteps.Leaving;
                    }

                    return true;

                case MovieSteps.Leaving:
                    if (Fade.IsEnd || Movies.CheckEnd())
                    {
                        Movies.Stop();
                        Fade.Clear();
                        Fade.FadeIn(TitleFadeTicks, Vector3.Zero);
                        MovieWait = NextMovieWait;
                        IdleTime = 0;
                        MovieStep = MovieSteps.None;
                    }

                    return true;

                default:
                    ++IdleTime;
                    if (IsKeyPressed || !Movies.HasMovie(DarkCloud2MoviePlayer.TitleMovie))
                    {
                        IdleTime = 0;
                    }

                    if (IdleTime > MovieWait)
                    {
                        Fade.FadeOut(MovieFadeTicks, Vector3.Zero);
                        MovieStep = MovieSteps.FadeOut;
                    }

                    return false;
            }
        }

        private MenuResults UpdateExtras(VillageMenuPad Pad, List<int> ListSound)
        {
            int OldCursor = ExtraCursor;
            if (Pad.IsUpPressed)
            {
                ExtraCursor = Math.Max(0, ExtraCursor - 1);
            }
            else if (Pad.IsDownPressed)
            {
                ExtraCursor = Math.Min(ListExtra.Count - 1, ExtraCursor + 1);
            }

            if (ExtraCursor != OldCursor)
            {
                ListSound.Add(BrightSky2SaveMenu.SoundCursor);
            }

            if (Pad.IsConfirmPressed)
            {
                ListSound.Add(BrightSky2SaveMenu.SoundDecide);
                return ListExtra[ExtraCursor];
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                IsOnExtras = false;
            }

            return MenuResults.None;
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (MovieStep == MovieSteps.Playing || MovieStep == MovieSteps.Leaving)
            {
                Movies.Draw(g);
            }
            else
            {
                DrawMenu(g);
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Fade.Opacity);
            g.End();
        }

        private void DrawMenu(CustomSpriteBatch g)
        {
            SaveMenu.DrawBack(g);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            int HandTop = CommandTop + Cursor * CommandDrop;
            if (IsOnExtras)
            {
                HandTop = GetExtraTop(ExtraCursor);
            }

            if (LogoSheet != null && TextSheet != null)
            {
                g.Draw(LogoSheet, LogoSource, LogoSource, Color.White);
                if (IsOnExtras)
                {
                    for (int E = 0; E < ListExtra.Count; ++E)
                    {
                        DrawCommand(g, ListExtraSource[E], GetExtraTop(E), Color.White);
                    }
                }
                else
                {
                    DrawCommands(g);
                }
            }

            Window.DrawSelectCursor(g, CommandLeft - HandLeft, HandTop + HandDrop, CursorTime, FullAlpha);
            g.End();
        }

        private int GetExtraTop(int Extra)
        {
            return ExtrasMiddle - ListExtra.Count * ExtrasLift + Extra * ExtrasDrop;
        }

        private void DrawCommands(CustomSpriteBatch g)
        {
            for (int C = 0; C < ArrayCommandSource.Length; ++C)
            {
                Color CommandColor = Color.White;
                if (C == CommandExtras && ListExtra.Count == 0)
                {
                    CommandColor = BrightSkyInterface.GetColor(ClosedGrey, ClosedGrey, ClosedGrey, FullAlpha);
                }

                DrawCommand(g, ArrayCommandSource[C], CommandTop + C * CommandDrop, CommandColor);
            }
        }

        private void DrawCommand(CustomSpriteBatch g, Rectangle Source, int Top, Color CommandColor)
        {
            g.Draw(TextSheet, new Rectangle(CommandLeft + ShadowOffset, Top + ShadowOffset, Source.Width, Source.Height), Source,
                BrightSkyInterface.GetColor(0, 0, 0, FullAlpha / 3));
            g.Draw(TextSheet, new Rectangle(CommandLeft, Top, Source.Width, Source.Height), Source, CommandColor);
        }
    }
}
