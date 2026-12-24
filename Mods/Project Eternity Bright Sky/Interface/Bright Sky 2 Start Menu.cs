using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The title (TitleModeKey and TitleModeDraw): who made the game, then its name over the sea, and New Game, Continue, Extras and Options for the one who
    /// presses a key. The extras, dark until a save opens them, have their own page with Spheda's nine holes and the free race of the fish. Left alone, the
    /// title shows its movie.
    /// </summary>
    public class BrightSky2StartMenu
    {
        public enum MenuResults { None, NewGame, Continue, Options, Spheda, FreeRace, Closed }

        private enum Phases { Presents, Logo, Wait, NameRise, PushStart, Menu, Extras, Leaving }

        private enum MovieSteps { None, FadeOut, Playing, Leaving }

        private const int CommandNewGame = 0;
        private const int CommandContinue = 1;
        private const int CommandExtras = 2;
        private const int CommandOptions = 3;

        /// <summary>
        /// Who presents the game: a dark time, then the text's rise, its stay and its fall.
        /// </summary>
        private const int PresentsDelay = 30;
        private const int PresentsRise = 50;
        private const int PresentsStay = 90;
        private const int PresentsFall = 30;
        private const int PresentsTop = 176;
        private static readonly Rectangle PresentsSource = new Rectangle(0, 324, 512, 60);

        /// <summary>
        /// The sea stays alone before the game's name comes over it, and how much each part of the title shows itself by tick, of 128.
        /// </summary>
        private const int NameWait = 240;
        private const float NameRiseStep = 0.53f;
        private const float NameStep = 8f;
        private const float MenuStep = 12f;
        private const float MenuFallStep = 8f;
        private const float ExtrasStep = 8f;
        private const float PushRiseStep = 2f;
        private const float PushFallStep = 4f;
        private const int LogoTop = 24;
        private const int LegalTop = 360;
        private static readonly Rectangle LegalSource = new Rectangle(0, 384, 512, 48);
        private const int PushLeft = 162;
        private const int PushTop = 308;
        private static readonly Rectangle PushSource = new Rectangle(0, 22, 196, 18);

        /// <summary>
        /// A page of one extra has it in the middle; each one more lifts the first.
        /// </summary>
        private const int ExtrasMiddle = 208;
        private const int ExtrasLift = 27;
        private const int ExtrasDrop = 60;
        private const int CommandLeft = 151;
        private const int CommandTop = 100;
        private const int CommandDrop = 58;
        private const int ShadowOffset = 4;
        private const int HandLeft = 32;
        private const int HandDrop = 11;
        private const float HandRate = 4f;
        private const float HandSnap = 0.5f;
        private const int FullAlpha = 128;
        private const int ClosedGrey = 0x48;
        private const int SoundCancel = 5;
        private const int StartSound = 0;
        private const int NewGameFade = 40;
        private const int CommandFade = 30;

        /// <summary>
        /// How long the title waits for a key before its movie (TitleRushWaitCount), the first time and the next ones, and its fades.
        /// </summary>
        private const int FirstMovieWait = 900;
        private const int NextMovieWait = 1500;
        private const int MovieFadeTicks = 30;
        private const int MovieLeaveTicks = 100;
        private const int TitleFadeTicks = 100;
        private static readonly Rectangle LogoSource = new Rectangle(0, 0, 512, 392);
        private static readonly Rectangle[] ArrayCommandSource = { new Rectangle(302, 40, 210, 54), new Rectangle(302, 94, 210, 54), new Rectangle(302, 256, 210, 54),
            new Rectangle(302, 204, 210, 54) };
        private static readonly Rectangle SphedaSource = new Rectangle(92, 256, 210, 54);
        private static readonly Rectangle FreeRaceSource = new Rectangle(92, 202, 210, 54);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly DarkCloud2MoviePlayer Movies;
        private readonly DarkCloud2TitleScene Scene;
        private readonly ActionSounds Sounds;
        private readonly ActionMusic Music;
        private readonly StoryEventFade Fade;
        private readonly Texture2D LogoSheet;
        private readonly Texture2D TextSheet;

        /// <summary>
        /// The extras a save opened, and their pictures.
        /// </summary>
        private readonly List<MenuResults> ListExtra;
        private readonly List<Rectangle> ListExtraSource;
        private Phases Phase;
        private int PhaseTime;
        private MenuResults ChosenResult;
        private int Cursor;
        private int ExtraCursor;
        private int CursorTime;
        private float HandTop;
        private float NameAlpha;
        private float PushAlpha;
        private bool IsPushRising;
        private float MenuAlpha;
        private float HandAlpha;
        private float ExtrasAlpha;
        private MovieSteps MovieStep;
        private int IdleTime;
        private int MovieWait;

        public BrightSky2StartMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, DarkCloud2MoviePlayer Movies, DarkCloud2TitleScene Scene,
            ActionSounds Sounds, ActionMusic Music, bool HasSave, bool IsSphedaOpen, bool IsFreeRaceOpen, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Movies = Movies;
            this.Scene = Scene;
            this.Sounds = Sounds;
            this.Music = Music;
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
            HandTop = GetHandGoal();
            ChosenResult = MenuResults.None;
            SetPhase(Phases.Presents);
        }

        /// <summary>
        /// The title comes out of the dark, with its name alone or, for the one who leaves a menu, with its commands (TITLE_MODE_TITLE_RETURN).
        /// </summary>
        public void Restart(bool IsMenuShown)
        {
            Scene.Restart();
            Fade.Clear();
            Fade.FadeIn(TitleFadeTicks, Vector3.Zero);
            Music.AmbienceBank = BrightSky2Content.TitleAmbienceBank;
            Music.PlayAmbience(ActionMusic.AmbienceDay);
            IdleTime = 0;
            NameAlpha = 0f;
            PushAlpha = 0f;
            IsPushRising = false;
            MenuAlpha = 0f;
            HandAlpha = 0f;
            ExtrasAlpha = 0f;
            SetPhase(Phases.Wait);
            if (IsMenuShown)
            {
                MenuAlpha = FullAlpha;
                HandAlpha = FullAlpha;
                SetPhase(Phases.Menu);
            }
        }

        private void SetPhase(Phases NewPhase)
        {
            Phase = NewPhase;
            PhaseTime = 0;
        }

        public MenuResults Update(VillageMenuPad Pad, bool IsStartPressed, List<int> ListSound)
        {
            ++CursorTime;
            ++PhaseTime;
            Fade.Step();
            IsStartPressed |= Pad.IsConfirmPressed;
            bool IsKeyPressed = IsStartPressed || Pad.IsCancelPressed || Pad.IsUpPressed || Pad.IsDownPressed;
            if (Phase == Phases.Presents || Phase == Phases.Logo)
            {
                UpdateOpening(IsKeyPressed);
                return MenuResults.None;
            }

            if (UpdateMovie(IsKeyPressed))
            {
                return MenuResults.None;
            }

            Scene.Step();
            StepPush();
            HandTop = SlideHand(HandTop, GetHandGoal());
            switch (Phase)
            {
                case Phases.Wait:
                    if (IsStartPressed || PhaseTime >= NameWait)
                    {
                        SetPhase(Phases.NameRise);
                    }

                    return UpdateName(IsStartPressed, Pad.IsCancelPressed);

                case Phases.NameRise:
                    NameAlpha = Math.Min(FullAlpha, NameAlpha + NameRiseStep);
                    return UpdateName(IsStartPressed, Pad.IsCancelPressed);

                case Phases.PushStart:
                    NameAlpha = Math.Min(FullAlpha, NameAlpha + NameStep);
                    MenuAlpha = Math.Max(0f, MenuAlpha - MenuStep);
                    HandAlpha = Math.Max(0f, HandAlpha - MenuStep);
                    if (IsStartPressed)
                    {
                        Sounds.Play(BrightSky2Content.TitleSoundBank, StartSound);
                        SetPhase(Phases.Menu);
                    }
                    else if (Pad.IsCancelPressed)
                    {
                        return MenuResults.Closed;
                    }

                    return MenuResults.None;

                case Phases.Menu:
                    NameAlpha = Math.Max(0f, NameAlpha - NameStep);
                    ExtrasAlpha = 0f;
                    MenuAlpha = Math.Min(FullAlpha, MenuAlpha + MenuStep);
                    HandAlpha = Math.Min(FullAlpha, HandAlpha + MenuStep);
                    UpdateCommands(Pad, ListSound);
                    return MenuResults.None;

                case Phases.Extras:
                    MenuAlpha = Math.Max(0f, MenuAlpha - MenuFallStep);
                    ExtrasAlpha = Math.Min(FullAlpha, ExtrasAlpha + ExtrasStep);
                    UpdateExtras(Pad, ListSound);
                    return MenuResults.None;

                default:
                    if (Fade.IsEnd)
                    {
                        Music.StopAmbience();
                        return ChosenResult;
                    }

                    return MenuResults.None;
            }
        }

        /// <summary>
        /// TitleCopyRightKey: who presents the game, then the movie of who made it. Any key goes on.
        /// </summary>
        private void UpdateOpening(bool IsKeyPressed)
        {
            if (Phase == Phases.Presents)
            {
                if (IsKeyPressed || PhaseTime >= PresentsDelay + PresentsRise + PresentsStay + PresentsFall)
                {
                    if (!Movies.HasMovie(DarkCloud2MoviePlayer.LogoMovie))
                    {
                        Restart(false);
                        return;
                    }

                    Movies.Play(DarkCloud2MoviePlayer.LogoMovie);
                    SetPhase(Phases.Logo);
                }

                return;
            }

            if (IsKeyPressed || Movies.CheckEnd())
            {
                Movies.Stop();
                Restart(false);
            }
        }

        /// <summary>
        /// A key brings the whole name at once.
        /// </summary>
        private MenuResults UpdateName(bool IsStartPressed, bool IsCancelPressed)
        {
            if (IsCancelPressed)
            {
                return MenuResults.Closed;
            }

            if (IsStartPressed)
            {
                Sounds.Play(BrightSky2Content.TitleSoundBank, StartSound);
                NameAlpha = FullAlpha;
            }

            if (NameAlpha >= FullAlpha)
            {
                IsPushRising = true;
                SetPhase(Phases.PushStart);
            }

            return MenuResults.None;
        }

        /// <summary>
        /// CalcPushAlpha: the text that asks for a key comes and goes, and goes for good once it was pressed.
        /// </summary>
        private void StepPush()
        {
            if (Phase != Phases.PushStart)
            {
                IsPushRising = false;
            }

            if (IsPushRising)
            {
                PushAlpha += PushRiseStep;
                if (PushAlpha >= FullAlpha)
                {
                    PushAlpha = FullAlpha;
                    IsPushRising = false;
                }

                return;
            }

            PushAlpha -= PushFallStep;
            if (PushAlpha < 0f)
            {
                PushAlpha = 0f;
                IsPushRising = true;
            }
        }

        private static float SlideHand(float Place, float Goal)
        {
            if (Math.Abs(Goal - Place) <= HandSnap)
            {
                return Goal;
            }

            return Place + (Goal - Place) / HandRate;
        }

        private float GetHandGoal()
        {
            if (Phase == Phases.Extras || (Phase == Phases.Leaving && ExtrasAlpha > 0f))
            {
                return GetExtraTop(ExtraCursor);
            }

            return CommandTop + Cursor * CommandDrop;
        }

        private void UpdateCommands(VillageMenuPad Pad, List<int> ListSound)
        {
            int OldCursor = Cursor;
            if (Pad.IsUpPressed)
            {
                Cursor = Math.Max(0, Cursor - 1);
            }
            else if (Pad.IsDownPressed)
            {
                Cursor = Math.Min(ArrayCommandSource.Length - 1, Cursor + 1);
            }

            if (Cursor != OldCursor)
            {
                ListSound.Add(BrightSky2SaveMenu.SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                SetPhase(Phases.PushStart);
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            if (Cursor == CommandExtras && ListExtra.Count == 0)
            {
                ListSound.Add(SoundCancel);
                return;
            }

            ListSound.Add(BrightSky2SaveMenu.SoundDecide);
            switch (Cursor)
            {
                case CommandNewGame:
                    Leave(MenuResults.NewGame, NewGameFade);
                    break;

                case CommandContinue:
                    Leave(MenuResults.Continue, CommandFade);
                    break;

                case CommandOptions:
                    Leave(MenuResults.Options, CommandFade);
                    break;

                default:
                    ExtraCursor = 0;
                    SetPhase(Phases.Extras);
                    break;
            }
        }

        private void Leave(MenuResults Result, int FadeTicks)
        {
            ChosenResult = Result;
            Fade.FadeOut(FadeTicks, Vector3.Zero);
            SetPhase(Phases.Leaving);
        }

        /// <summary>
        /// The movie of a title left alone (RushMovieKey), which any key ends; tells whether it takes the place of the title.
        /// </summary>
        private bool UpdateMovie(bool IsKeyPressed)
        {
            switch (MovieStep)
            {
                case MovieSteps.FadeOut:
                    if (Fade.IsEnd)
                    {
                        Fade.Clear();
                        Music.StopAmbience();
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
                        MovieWait = NextMovieWait;
                        MovieStep = MovieSteps.None;
                        Restart(false);
                    }

                    return true;

                default:
                    ++IdleTime;
                    if (IsKeyPressed || Phase == Phases.Extras || Phase == Phases.Leaving || !Movies.HasMovie(DarkCloud2MoviePlayer.TitleMovie))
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

        private void UpdateExtras(VillageMenuPad Pad, List<int> ListSound)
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
                Leave(ListExtra[ExtraCursor], CommandFade);
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                SetPhase(Phases.Menu);
            }
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (Phase == Phases.Presents)
            {
                DrawPresents(g);
                return;
            }

            if (Phase == Phases.Logo)
            {
                Movies.Draw(g);
                return;
            }

            if (MovieStep == MovieSteps.Playing || MovieStep == MovieSteps.Leaving)
            {
                Movies.Draw(g);
            }
            else
            {
                Scene.Draw(g.GraphicsDevice, gameTime, ModelEffect, GridFloor.DefaultHour);
                DrawTitle(g);
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Fade.Opacity);
            g.End();
        }

        private void DrawPresents(CustomSpriteBatch g)
        {
            float Rise = (PhaseTime - PresentsDelay) / (float)PresentsRise;
            float Fall = (PresentsDelay + PresentsRise + PresentsStay + PresentsFall - PhaseTime) / (float)PresentsFall;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            if (TextSheet != null)
            {
                g.Draw(TextSheet, new Rectangle(0, PresentsTop, PresentsSource.Width, PresentsSource.Height), PresentsSource,
                    Color.White * MathHelper.Clamp(Math.Min(Rise, Fall), 0f, 1f));
            }

            g.End();
        }

        private void DrawTitle(CustomSpriteBatch g)
        {
            if (LogoSheet == null || TextSheet == null)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            g.Draw(LogoSheet, new Rectangle(0, LogoTop, LogoSource.Width, LogoSource.Height), LogoSource, GetWhite(NameAlpha));
            g.Draw(TextSheet, new Rectangle(PushLeft, PushTop, PushSource.Width, PushSource.Height), PushSource, GetWhite(PushAlpha));
            g.Draw(TextSheet, new Rectangle(0, LegalTop, LegalSource.Width, LegalSource.Height), LegalSource, GetWhite(NameAlpha));
            for (int C = 0; C < ArrayCommandSource.Length; ++C)
            {
                Color CommandColor = GetWhite(MenuAlpha);
                if (C == CommandExtras && ListExtra.Count == 0)
                {
                    CommandColor = BrightSkyInterface.GetColor(ClosedGrey, ClosedGrey, ClosedGrey, (int)MenuAlpha);
                }

                DrawCommand(g, ArrayCommandSource[C], CommandTop + C * CommandDrop, CommandColor, MenuAlpha);
            }

            for (int E = 0; E < ListExtra.Count; ++E)
            {
                DrawCommand(g, ListExtraSource[E], GetExtraTop(E), GetWhite(ExtrasAlpha), ExtrasAlpha);
            }

            Window.DrawSelectCursor(g, CommandLeft - HandLeft, (int)HandTop + HandDrop, CursorTime, (int)HandAlpha);
            g.End();
        }

        private static Color GetWhite(float Alpha)
        {
            return BrightSkyInterface.GetColor(FullAlpha, FullAlpha, FullAlpha, (int)Alpha);
        }

        private int GetExtraTop(int Extra)
        {
            return ExtrasMiddle - ListExtra.Count * ExtrasLift + Extra * ExtrasDrop;
        }

        private void DrawCommand(CustomSpriteBatch g, Rectangle Source, int Top, Color CommandColor, float Alpha)
        {
            g.Draw(TextSheet, new Rectangle(CommandLeft + ShadowOffset, Top + ShadowOffset, Source.Width, Source.Height), Source,
                BrightSkyInterface.GetColor(0, 0, 0, (int)(Alpha / 3f)));
            g.Draw(TextSheet, new Rectangle(CommandLeft, Top, Source.Width, Source.Height), Source, CommandColor);
        }

        public void Dispose()
        {
            Scene.Dispose();
        }
    }
}
