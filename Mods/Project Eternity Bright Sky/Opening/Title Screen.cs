using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's title (TitleLoop and TitleDraw, title/titleloop.cpp): the sky and its clouds in their own fog, the light that leaves the logo
    /// behind it, PUSH START BUTTON, then START, CONTINUE and OPTION. After half a minute with no pad pressed it asks for the scenes the game
    /// shows by itself. The save board and the options open over its background.
    /// The game reads Start alone before the menu; Cross does the same here. Circle there leaves for Bright Sky's own list of dungeons.
    /// </summary>
    public class TitleScreen
    {
        public enum Steps { FadeIn, Wait, Logo, Menu, Blink, FadeOut, Board, ReturnFadeIn, AttractFadeOut, Done }

        public enum Results { None, NewGame, Load, Options, Attract, Leave }

        private const float TickSeconds = 1f / 60f;
        private const int MaximumTicksPerUpdate = 4;
        private const float FramesPerSecond = 30f;
        private const float FullAlpha = 128f;

        private const int FullFade = 128;
        private const int FadedOut = -4;
        private const int FadeStep = 2;
        private const int ReturnFadeStep = 8;
        private const int SkipTicks = 16;
        private const int WaitTicks = 120;
        private const int BlinkTicks = 60;
        private const int BlinkCycle = 3;
        private const int AttractTicks = 1800;
        private const float LogoStartX = 100f;
        private const int StartTextStep = 2;
        private const int StartTextMask = 0x7F;

        private const int RepeatDelay = 30;
        private const int RepeatInterval = 9;
        private const int RepeatedPads = NameEntry.PadUp | NameEntry.PadDown;

        private const int ScreenWidth = 640;
        private const float ScreenHeight = 448f;
        private const float ProjectionScale = 750f;
        private const float NearPlane = 4f;
        private const float FarPlane = 65535f;
        private const float TrailAlpha = 35f;
        private static readonly Vector3 CameraEye = new Vector3(0f, 2f, 180f);

        private const string PackPath = "titledat/title.pak";
        private const float SkyDepth = -28f;
        private const float SkyTurnStep = 0.001f;
        private const float CloudDepth = -5f;
        private const float CloudFirstFrame = 1f;
        private const float CloudStartFrame = 100f;
        private const float CloudEndFrame = 300f;
        private const float CloudFrameStep = 0.12f;
        private const int CloudAlpha = 100;
        private const float SparkAlpha = 120f;

        private const int CommonProgram = 38;
        private const int ConfirmKey = 20;
        private const int FairyKey = 21;
        private const int MenuProgram = 122;
        private const int MoveKey = 24;
        private const int StartKey = 25;
        private const float FullVolume = 1f;
        private const float AmbienceVolume = 127f;

        private const int RowX = 193;
        private const int FirstRowY = 280;
        private const int RowWidth = 256;
        private const int RowHeight = 32;
        private const int RowCount = 3;
        private const int DimAlpha = 32;
        private const int HandX = 225;
        private const float HandSwayX = 7f;
        private const float HandSwayY = 5f;
        private const float HandSwayRateX = 0.08055366f;
        private const float HandSwayRateY = 0.11635529f;

        private readonly GraphicsDevice Device;
        private readonly BrightSkyInterface Interface;
        private readonly OpeningSounds Sounds;
        private readonly OpeningFrame Frame;
        private readonly TitleFog Fog;
        private readonly AlphaTestEffect ModelEffect;
        private readonly DungeonLighting CloudLighting;
        private readonly DungeonLighting LogoLighting;
        private readonly CharacterModel SkyModel;
        private readonly CharacterModel CloudModel;
        private readonly CharacterModel LogoModel;
        private readonly CharacterModel[] ArraySparkModel;
        private readonly List<string>[] ArrayOtherLetter;
        private readonly Texture2D LogoSheet;
        private readonly Texture2D StartSheet;
        private readonly Texture2D MenuSheet;
        private readonly Texture2D HandSheet;
        private readonly Texture2D GlowSheet;
        private readonly Texture2D SparkSheet;

        private Texture2D PreviousBackground;
        private GameTime LastGameTime;
        private float TickTimeLeft;
        private int WaitingPad;
        private int HeldTicks;
        private int Fade;
        private int StepTicks;
        private int IdleTicks;
        private int HandTicks;
        private float SkyTurn;
        private float CloudFrame;
        private int CopyrightAlpha;
        private int StartTextAlpha;

        public readonly TitleCursor Cursor;
        public readonly TitleFairy Fairy;
        public readonly TitleLogo Logo;
        public Steps ActiveStep;

        /// <summary>
        /// What the title asks for: the screen takes it and sets it back to None.
        /// </summary>
        public Results Result;

        public TitleScreen(GraphicsDevice g, ContentManager Content, BrightSkyInterface Interface, FMOD.SoundSystem SoundSystem, Random Randomizer,
            List<string> ListLoadError)
        {
            Device = g;
            this.Interface = Interface;
            Sounds = new OpeningSounds(SoundSystem);
            Frame = new OpeningFrame(g);
            Fog = new TitleFog(g);
            ModelEffect = new AlphaTestEffect(g);
            CloudLighting = new DungeonLighting();
            LogoLighting = new DungeonLighting();
            Cursor = new TitleCursor();
            Fairy = new TitleFairy(Randomizer);
            Logo = new TitleLogo();
            LastGameTime = new GameTime();
            Result = Results.None;

            // sceVu0NormalLightMatrix takes where a light goes; a DungeonLighting has where it comes from.
            CloudLighting.SetLight(1, -new Vector3(2.4578f, 9.9294f, -2.8074f), new Vector3(191f, 105f, 76f));
            CloudLighting.SetLight(2, -new Vector3(4.6086f, -10.4028f, -0.8286f), new Vector3(63f, 51f, 127f));
            CloudLighting.SetLight(3, -new Vector3(0f, 0f, -10f), new Vector3(40f, 30f, 30f));
            LogoLighting.SetLight(1, -new Vector3(0f, 6f, -8f), new Vector3(128f, 128f, 112f));

            SkyModel = LoadModel(Content, "sky.mds", ListLoadError);
            CloudModel = LoadModel(Content, "cloud.mds", ListLoadError);
            LogoModel = LoadModel(Content, "logo.mds", ListLoadError);
            ArraySparkModel = new CharacterModel[TitleLogo.LetterCount];
            ArrayOtherLetter = new List<string>[TitleLogo.LetterCount];
            for (int L = 0; L < TitleLogo.LetterCount; ++L)
            {
                ArraySparkModel[L] = LoadModel(Content, "logo_p" + (L + 1) + ".mds", ListLoadError);
                ArrayOtherLetter[L] = TitleLogo.GetOtherLetters(L);
            }

            LogoSheet = GetSheet("main", ListLoadError);
            StartSheet = GetSheet("start", ListLoadError);
            MenuSheet = GetSheet("start3", ListLoadError);
            HandSheet = GetSheet("icon01", ListLoadError);
            GlowSheet = GetSheet("pat01", ListLoadError);
            SparkSheet = GetSheet("pat02", ListLoadError);
            Start();
        }

        /// <summary>
        /// TitleInit: the title from black, its wind blowing.
        /// </summary>
        public void Start()
        {
            PreviousBackground = null;
            Frame.Clear(Device);
            TickTimeLeft = 0f;
            WaitingPad = 0;
            HeldTicks = 0;
            Fade = 0;
            HandTicks = 0;
            SkyTurn = 0f;
            CloudFrame = CloudStartFrame;
            Result = Results.None;
            ResetLogo();
            ChangeStep(Steps.FadeIn);
            Sounds.UseList(OpeningContent.TitleSoundList);
            Sounds.PlayAmbience(OpeningContent.TitleSoundList, AmbienceVolume);
        }

        /// <summary>
        /// The save board or the options closed: the menu comes back over the background.
        /// </summary>
        public void ReturnToMenu()
        {
            Fade = 0;
            ChangeStep(Steps.ReturnFadeIn);
        }

        /// <summary>
        /// The ticks the time that passed holds, with the pads held now (NameEntry's bits). PressedPad is what was pressed since the last call,
        /// which waits for the next tick.
        /// </summary>
        public void Update(GameTime gameTime, int Pad, int PressedPad)
        {
            LastGameTime = gameTime;
            WaitingPad |= PressedPad;
            TickTimeLeft += (float)gameTime.ElapsedGameTime.TotalSeconds;
            int Ticks = 0;
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                if (Ticks < MaximumTicksPerUpdate)
                {
                    Step(Pad, WaitingPad);
                    WaitingPad = 0;
                }

                ++Ticks;
            }
        }

        public void Step(int Pad, int PressedPad)
        {
            if (ActiveStep == Steps.Done)
            {
                return;
            }

            int DownPad = PressedPad | GetRepeatedPad(Pad);
            bool IsStartPressed = (PressedPad & (NameEntry.PadStart | NameEntry.PadCross)) != 0;
            StepBackground();
            switch (ActiveStep)
            {
                case Steps.FadeIn:
                    ++StepTicks;
                    if (StepFadeIn(FadeStep))
                    {
                        ChangeStep(Steps.Wait);
                    }

                    if (IsStartPressed && StepTicks > SkipTicks)
                    {
                        Fade = FullFade;
                        ChangeStep(Steps.Logo);
                    }
                    break;

                case Steps.Wait:
                    ++StepTicks;
                    if (StepTicks > WaitTicks || IsStartPressed)
                    {
                        ChangeStep(Steps.Logo);
                    }
                    break;

                case Steps.Logo:
                    StepLogo(IsStartPressed);
                    if ((PressedPad & NameEntry.PadCircle) != 0)
                    {
                        Finish(Results.Leave);
                    }
                    break;

                case Steps.Menu:
                    Logo.StepPainting();
                    StepMenu(DownPad, IsStartPressed);
                    break;

                case Steps.Blink:
                    Logo.StepPainting();
                    ++StepTicks;
                    if (StepTicks > BlinkTicks)
                    {
                        ActiveStep = Steps.FadeOut;
                    }
                    break;

                case Steps.FadeOut:
                    ++StepTicks;
                    if (StepFadeOut())
                    {
                        OpenRow();
                    }
                    break;

                case Steps.Board:
                    StepFadeIn(FadeStep);
                    break;

                case Steps.ReturnFadeIn:
                    if (StepFadeIn(ReturnFadeStep))
                    {
                        ChangeStep(Steps.Menu);
                    }
                    break;

                case Steps.AttractFadeOut:
                    if (StepFadeOut())
                    {
                        Finish(Results.Attract);
                    }
                    break;
            }

            Sounds.Step();
        }

        /// <summary>
        /// The batch is not begun, and is not when it returns.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Matrix View = DungeonCamera.GetSceneView(CameraEye, Vector3.Zero, 0f);
            Matrix Projection = Matrix.CreatePerspective(NearPlane * ScreenWidth / ProjectionScale, NearPlane * ScreenHeight / ProjectionScale, NearPlane, FarPlane);
            Frame.Begin(Device, Color.Black);
            DrawBackground(View, Projection);
            if (ActiveStep != Steps.FadeIn && ActiveStep != Steps.Wait && ActiveStep != Steps.Board && ActiveStep != Steps.Done)
            {
                Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
                DrawLetters(View, Projection);
                Matrix FrameToScreen = Matrix.CreateScale(1f, BrightSkyInterface.ScreenHeight / ScreenHeight, 1f);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, FrameToScreen);
                DrawPictures(g);
                g.End();
            }

            Frame.DrawTrail(TrailAlpha);
            Frame.End(Device);
        }

        public void Release()
        {
            Sounds.Release();
            Frame.Release();
            DisposeModel(SkyModel);
            DisposeModel(CloudModel);
            DisposeModel(LogoModel);
            foreach (CharacterModel ActiveModel in ArraySparkModel)
            {
                DisposeModel(ActiveModel);
            }
        }

        private static void DisposeModel(CharacterModel FreedModel)
        {
            if (FreedModel != null)
            {
                FreedModel.Dispose();
            }
        }

        private CharacterModel LoadModel(ContentManager Content, string MemberName, List<string> ListLoadError)
        {
            string ModelPath = BrightSkyContent.GetPackedModelPath(PackPath, MemberName);
            if (!System.IO.File.Exists(ModelPath))
            {
                ListLoadError.Add("Missing model " + ModelPath);
                return null;
            }

            return new CharacterModel(Device, Content, ModelPath);
        }

        private Texture2D GetSheet(string PictureName, List<string> ListLoadError)
        {
            return Interface.GetCharacterSheet(Device, OpeningContent.PictureFolderName + OpeningContent.TitlePicturePrefix + PictureName, ListLoadError);
        }

        private void ChangeStep(Steps NewStep)
        {
            ActiveStep = NewStep;
            StepTicks = 0;
            IdleTicks = 0;
        }

        private void ResetLogo()
        {
            CopyrightAlpha = 0;
            StartTextAlpha = 0;
            Fairy.Reset();
            Logo.Reset();
            Cursor.Reset();
        }

        private void StepBackground()
        {
            SkyTurn += SkyTurnStep;
            if (SkyTurn > MathHelper.TwoPi)
            {
                SkyTurn -= MathHelper.TwoPi;
            }

            CloudFrame += CloudFrameStep;
            if (CloudFrame >= CloudEndFrame)
            {
                CloudFrame = CloudFirstFrame;
            }
        }

        private void StepLogo(bool IsStartPressed)
        {
            if (!Fairy.IsStarted)
            {
                Sounds.Play(OpeningSounds.Ports.Effect, CommonProgram, FairyKey, FullVolume);
            }

            Fairy.Step();
            if (IsStartPressed)
            {
                Logo.Frame = TitleLogo.EndFrame;
                CopyrightAlpha = FullFade;
                Fairy.Skip();
            }

            if (Fairy.X <= LogoStartX)
            {
                return;
            }

            if (Logo.Frame < TitleLogo.EndFrame)
            {
                Logo.StepLetters();
            }
            else
            {
                if (CopyrightAlpha < FullFade)
                {
                    ++CopyrightAlpha;
                }
                else
                {
                    StartTextAlpha = (StartTextAlpha + StartTextStep) & StartTextMask;
                }

                Logo.StepPainting();
            }

            if (CopyrightAlpha < FullFade)
            {
                return;
            }

            if (IsStartPressed)
            {
                Sounds.Play(OpeningSounds.Ports.Menu, MenuProgram, StartKey, FullVolume);
                ChangeStep(Steps.Menu);
                return;
            }

            CountIdleTick();
        }

        private void StepMenu(int DownPad, bool IsStartPressed)
        {
            if (!Cursor.Step())
            {
                return;
            }

            if ((DownPad & NameEntry.PadUp) != 0)
            {
                MoveCursor(-1);
            }

            if ((DownPad & NameEntry.PadDown) != 0)
            {
                MoveCursor(1);
            }

            if (IsStartPressed)
            {
                Sounds.Play(OpeningSounds.Ports.Effect, CommonProgram, ConfirmKey, FullVolume);
                ChangeStep(Steps.Blink);
                return;
            }

            if ((DownPad & NameEntry.PadCircle) != 0)
            {
                ResetLogo();
                ChangeStep(Steps.Logo);
                return;
            }

            CountIdleTick();
        }

        private void MoveCursor(int Direction)
        {
            Cursor.Select(Direction);
            IdleTicks = 0;
            Sounds.Play(OpeningSounds.Ports.Menu, MenuProgram, MoveKey, FullVolume);
        }

        /// <summary>
        /// Half a minute with nothing chosen: the title fades for the scenes the game shows by itself.
        /// </summary>
        private void CountIdleTick()
        {
            ++IdleTicks;
            if (IdleTicks > AttractTicks)
            {
                ChangeStep(Steps.AttractFadeOut);
            }
        }

        /// <summary>
        /// The row's screen once the menu has gone: the storybook takes the title's place, the save board and the options open over it.
        /// </summary>
        private void OpenRow()
        {
            if (Cursor.Row == TitleCursor.NewGameRow)
            {
                Finish(Results.NewGame);
                return;
            }

            if (Cursor.Row == TitleCursor.LoadRow)
            {
                Result = Results.Load;
            }
            else
            {
                Result = Results.Options;
            }

            ChangeStep(Steps.Board);
        }

        private void Finish(Results NewResult)
        {
            Sounds.StopAll();
            Result = NewResult;
            ChangeStep(Steps.Done);
        }

        /// <summary>
        /// GamePad.SetAutoRepeat(PAD_UP | PAD_DOWN, 30, 9).
        /// </summary>
        private int GetRepeatedPad(int Pad)
        {
            int HeldPad = Pad & RepeatedPads;
            if (HeldPad == 0)
            {
                HeldTicks = 0;
                return 0;
            }

            ++HeldTicks;
            if (HeldTicks > RepeatDelay && (HeldTicks - RepeatDelay) % RepeatInterval == 0)
            {
                return HeldPad;
            }

            return 0;
        }

        /// <summary>
        /// True once the fade was over before this tick (CScFader.In and In2).
        /// </summary>
        private bool StepFadeIn(int Amount)
        {
            if (Fade >= FullFade)
            {
                return true;
            }

            Fade = Math.Min(Fade + Amount, FullFade);
            return false;
        }

        private bool StepFadeOut()
        {
            if (Fade <= FadedOut)
            {
                return true;
            }

            Fade = Math.Max(Fade - FadeStep, FadedOut);
            return false;
        }

        /// <summary>
        /// An alpha held under the fade's (CScFader.Get).
        /// </summary>
        private int GetFaded(int Alpha)
        {
            return MathHelper.Clamp(Fade, 0, Alpha);
        }

        /// <summary>
        /// The sky and the clouds fade with the title itself, not with the menu that leaves for a screen over them.
        /// </summary>
        private int GetBackgroundAlpha(int Alpha)
        {
            if (ActiveStep == Steps.Done)
            {
                return 0;
            }

            if (ActiveStep == Steps.FadeIn || ActiveStep == Steps.AttractFadeOut || (ActiveStep == Steps.FadeOut && Cursor.Row == TitleCursor.NewGameRow))
            {
                return GetFaded(Alpha);
            }

            return Alpha;
        }

        private void DrawBackground(Matrix View, Matrix Projection)
        {
            PrepareDevice();
            Matrix SkyWorld = Matrix.CreateRotationY(SkyTurn) * Matrix.CreateTranslation(0f, 0f, SkyDepth);
            DrawModel(SkyModel, CloudLighting, Vector3.Zero, SkyWorld, View, Projection, GetBackgroundAlpha(FullFade));
            if (CloudModel != null)
            {
                CloudModel.Pose(0, CloudFrame / FramesPerSecond, false);
            }

            DrawModel(CloudModel, CloudLighting, Vector3.Zero, Matrix.CreateTranslation(0f, 0f, CloudDepth), View, Projection, GetBackgroundAlpha(CloudAlpha));
            if (PreviousBackground != null && !PreviousBackground.IsDisposed)
            {
                Fog.Draw(Device, PreviousBackground);
            }

            PreviousBackground = Frame.GetSceneCopy(Device);
        }

        private void DrawLetters(Matrix View, Matrix Projection)
        {
            PrepareDevice();
            float Seconds = Logo.Frame / FramesPerSecond;
            for (int L = 0; L < TitleLogo.LetterCount; ++L)
            {
                if (ArraySparkModel[L] != null && Logo.IsSparkShown(L))
                {
                    ArraySparkModel[L].Pose(0, Seconds, false);
                    DrawModel(ArraySparkModel[L], LogoLighting, Vector3.Zero, Matrix.CreateTranslation(TitleLogo.SparkPosition), View, Projection, SparkAlpha);
                }
            }

            if (LogoModel == null)
            {
                return;
            }

            LogoModel.Pose(0, Seconds, false);
            Matrix LogoWorld = Matrix.CreateTranslation(TitleLogo.Position);
            for (int L = 0; L < TitleLogo.LetterCount; ++L)
            {
                if (Logo.ArrayAlpha[L] > 0)
                {
                    LogoModel.SetHiddenNodes(ArrayOtherLetter[L]);
                    DrawModel(LogoModel, LogoLighting, TitleLogo.LetterAmbient, LogoWorld, View, Projection, Logo.ArrayAlpha[L]);
                }
            }

            LogoModel.ShowAllNodes();
        }

        private void PrepareDevice()
        {
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
        }

        private void DrawModel(CharacterModel DrawnModel, DungeonLighting Lighting, Vector3 Ambient, Matrix World, Matrix View, Matrix Projection, float Alpha)
        {
            if (DrawnModel == null || Alpha <= 0f)
            {
                return;
            }

            DrawnModel.SetLighting(Lighting, Ambient, World);
            DrawnModel.Draw(Device, LastGameTime, ModelEffect, View, Projection, World, Alpha / FullAlpha);
            DrawnModel.SetUnlit();
        }

        private void DrawPictures(CustomSpriteBatch g)
        {
            if (LogoSheet == null || StartSheet == null || MenuSheet == null || HandSheet == null)
            {
                return;
            }

            Color LogoColor = BrightSkyInterface.GetAlpha(GetFaded(Logo.PaintingAlpha));
            Interface.DrawSprite(g, LogoSheet, 0, 62, 0, 0, 288, 170, LogoColor);
            Interface.DrawSprite(g, LogoSheet, 288, 112, 288, 50, 72, 190, LogoColor);
            Interface.DrawSprite(g, LogoSheet, 360, 142, 360, 80, 280, 160, LogoColor);
            if (Fade >= FullFade)
            {
                Fairy.Draw(g, Interface, GlowSheet, SparkSheet);
            }

            Interface.DrawSprite(g, StartSheet, 64, 362, 0, 64, 512, 64, BrightSkyInterface.GetAlpha(GetFaded(CopyrightAlpha)));
            if (ActiveStep == Steps.Logo)
            {
                Interface.DrawSprite(g, StartSheet, 64, 296, 0, 0, 512, 64, BrightSkyInterface.GetAlpha(GetFaded(StartTextAlpha)));
                return;
            }

            if (ActiveStep == Steps.AttractFadeOut)
            {
                return;
            }

            for (int R = 0; R < RowCount; ++R)
            {
                int Alpha = DimAlpha;
                bool IsBlinking = (ActiveStep == Steps.Blink || ActiveStep == Steps.FadeOut) && StepTicks % BlinkCycle == 0;
                if (R == Cursor.Row && !IsBlinking)
                {
                    Alpha = FullFade;
                }

                Interface.DrawSprite(g, MenuSheet, RowX, FirstRowY + R * RowHeight, 0, R * RowHeight, RowWidth, RowHeight, BrightSkyInterface.GetAlpha(GetFaded(Alpha)));
            }

            ++HandTicks;
            int X = (int)(HandX + HandSwayX * Math.Cos(HandSwayRateX * HandTicks));
            int Y = (int)((int)Cursor.Y + HandSwayY * Math.Sin(HandSwayRateY * HandTicks));
            Interface.DrawSprite(g, HandSheet, X, Y, 0, 0, BrightSkyInterface.IconSize, BrightSkyInterface.IconSize, BrightSkyInterface.GetAlpha(GetFaded(FullFade)));
        }
    }
}
