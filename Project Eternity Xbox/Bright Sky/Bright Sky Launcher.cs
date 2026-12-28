using System;
using System.IO;
using System.Collections.Generic;
using Windows.ApplicationModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BrightSkyScreen;
using ProjectEternity.Xbox;

namespace ProjectEternity.BrightSky.Xbox
{
    /// <summary>
    /// Runs Dark Cloud and Dark Cloud 2 on the Xbox: the same screens as on the PC, at the PC's own size enlarged to the television, with the pad standing
    /// for the keyboard.
    /// </summary>
    public sealed class BrightSkyLauncher : Game
    {
        private const string DarkCloudName = "Dark Cloud";
        private const string DarkCloud2Name = "Dark Cloud 2";
        private const int PictureWidth = 1920;
        private const int PictureHeight = 1080;

        private static readonly string[] ArrayPluginName =
        {
            "Project Eternity Base Item.dll",
            "Project Eternity Core Timelines.dll",
            "Project Eternity Bright Sky Effects.dll",
            "Project Eternity Bright Sky Timelines.dll",
        };

        public readonly XboxAudioSystem Audio;

        /// <summary>
        /// What stopped the game, or an empty text.
        /// </summary>
        private string FailureText;
        public bool IsStatusShown;

        private readonly GraphicsDeviceManager Graphics;
        private readonly ControllerHelper Controller;
        private readonly List<GameScreen> ListGameScreen;
        private readonly List<string> ListGameName;
        private CustomSpriteBatch ScreenBatch;
        private PadKeys ActiveKeys;
        private GameChoiceScreen ChoiceScreen;
        private int FrameCount;
        private double FrameSeconds;
        private double SlowestFrame;
        private string FrameText;
        private bool IsTimingReset;

        public BrightSkyLauncher()
        {
            Directory.SetCurrentDirectory(Package.Current.InstalledLocation.Path);
            Audio = new XboxAudioSystem();
            FailureText = string.Empty;
            IsStatusShown = false;
            Graphics = new GraphicsDeviceManager(this);
            Graphics.GraphicsProfile = GraphicsProfile.HiDef;
            Graphics.PreferredBackBufferWidth = PictureWidth;
            Graphics.PreferredBackBufferHeight = PictureHeight;
            Controller = new ControllerHelper(PlayerIndex.One);
            PlayerPad.IsFirstPadOnKeyboard = true;
            ListGameScreen = new List<GameScreen>();
            ListGameName = new List<string>();
            ActiveKeys = PadKeys.CreateDarkCloud();
            ChoiceScreen = null;
            FrameCount = 0;
            FrameSeconds = 0;
            SlowestFrame = 0;
            FrameText = string.Empty;
            IsTimingReset = false;
            Content.RootDirectory = "Content";
            IsMouseVisible = false;
        }

        protected override void Initialize()
        {
            base.Initialize();
            Constants.graphics = Graphics;
            Audio.Initialize();
            GameScreen.serviceProvider = Services;
            GameScreen.GraphicsDevice = GraphicsDevice;
            GameScreen.ContentFallback = Content;
            GameScreen.FMODSystem = Audio.SharedSystem;
            ScreenBatch = new CustomSpriteBatch(new SpriteBatch(GraphicsDevice));
            try
            {
                foreach (string PluginName in ArrayPluginName)
                {
                    ReflectionHelper.RegisterCorePluginAssembly(ReflectionHelper.LoadPluginAssembly(PluginName));
                }

                GameScreen.LoadHelpers(Content);
                TextHelper.LoadHelpers(Content);
                AddGames();
                OpenChoice();
            }
            catch (Exception LoadError)
            {
                Fail(LoadError);
            }

#if DEBUG
            StartupCodeCompilation GameCode = new StartupCodeCompilation(AppDomain.CurrentDomain.GetAssemblies());
            GameCode.Start();
#endif
        }

        /// <summary>
        /// The games whose files are in the package.
        /// </summary>
        private void AddGames()
        {
            if (Directory.Exists(BrightSkyContent.DataPath))
            {
                ListGameName.Add(DarkCloudName);
            }

            if (Directory.Exists(BrightSky2Content.DataPath))
            {
                ListGameName.Add(DarkCloud2Name);
            }
        }

        private void OpenChoice()
        {
            ActiveKeys = PadKeys.CreateDarkCloud();
            ChoiceScreen = new GameChoiceScreen(ListGameName);
            AddScreen(ChoiceScreen);
        }

        private void AddScreen(GameScreen NewScreen)
        {
            NewScreen.ListGameScreen = ListGameScreen;
            ListGameScreen.Insert(0, NewScreen);
            NewScreen.Load();
        }

        private void StartGame()
        {
            string ChosenName = ListGameName[ChoiceScreen.ChosenGame];
            ListGameScreen.Clear();
            ChoiceScreen = null;
            if (ChosenName == DarkCloud2Name)
            {
                ActiveKeys = PadKeys.CreateDarkCloud2();
                AddScreen(new BrightSky2Screen());
            }
            else
            {
                ActiveKeys = PadKeys.CreateDarkCloud();
                AddScreen(new BrightSkyScreen());
            }

            IsTimingReset = true;
        }

        public string GetStatus()
        {
            string ScreenName = "no screen";
            if (ListGameScreen.Count > 0)
            {
                ScreenName = ListGameScreen[0].GetType().Name;
            }

            return "Bright Sky Xbox | both sticks pressed: show or hide this" + Environment.NewLine + Audio.Status + Environment.NewLine + ScreenName + Environment.NewLine
                + FrameText + Environment.NewLine + FailureText;
        }

        private void Fail(Exception Error)
        {
            FailureText = Error.ToString();
            IsStatusShown = true;
            ErrorRecord.Write(Error);
        }

        protected override void Update(GameTime gameTime)
        {
            Controller.Update();
            Constants.TotalGameTime = gameTime.TotalGameTime.TotalSeconds;
            if (Controller.IsButtonDown(Buttons.LeftStick) && Controller.IsButtonDown(Buttons.RightStick)
                && (Controller.IsButtonPressed(Buttons.LeftStick) || Controller.IsButtonPressed(Buttons.RightStick)))
            {
                IsStatusShown = !IsStatusShown;
            }

            ReadKeys();
            if (FailureText.Length == 0)
            {
                try
                {
                    UpdateScreens(gameTime);
                }
                catch (Exception UpdateError)
                {
                    Fail(UpdateError);
                }
            }

            Audio.Update();
            base.Update(gameTime);
        }

        private void ReadKeys()
        {
            List<Keys> ListHeldKey = new List<Keys>(Keyboard.GetState().GetPressedKeys());
            ActiveKeys.AddHeldKeys(Controller, ListHeldKey);
            KeyboardHelper.PlayerStateLast = KeyboardHelper.PlayerState;
            KeyboardHelper.PlayerState = new KeyboardState(ListHeldKey.ToArray());
            KeyboardHelper.UpdateKeyboardStatus();
        }

        private void UpdateScreens(GameTime gameTime)
        {
            if (ChoiceScreen != null && ChoiceScreen.ChosenGame >= 0 && ChoiceScreen.IsLoadingShown)
            {
                StartGame();
                return;
            }

            for (int S = ListGameScreen.Count - 1; S >= 0; --S)
            {
                if (!ListGameScreen[S].Alive)
                {
                    ListGameScreen[S].Unload();
                    if (ListGameScreen[S].Content != Content)
                    {
                        ListGameScreen[S].Content.Unload();
                    }

                    ListGameScreen.RemoveAt(S);
                }
            }

            if (ListGameScreen.Count == 0)
            {
                OpenChoice();
            }

            for (int S = ListGameScreen.Count - 1; S >= 0; --S)
            {
                GameScreen ActiveScreen = ListGameScreen[S];
                ActiveScreen.IsOnTop = S == 0;
                if (ActiveScreen.Alive && (!ActiveScreen.RequireFocus || ActiveScreen.IsOnTop))
                {
                    ActiveScreen.Update(gameTime);
                }
            }
        }

        protected override void Draw(GameTime gameTime)
        {
            CountFrame(gameTime);
            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Color.Black);
            if (FailureText.Length == 0)
            {
                try
                {
                    DrawScreens();
                }
                catch (Exception DrawError)
                {
                    Fail(DrawError);
                    GraphicsDevice.SetRenderTarget(null);
                }
            }

            if (IsTimingReset)
            {
                IsTimingReset = false;
                ResetElapsedTime();
            }

            base.Draw(gameTime);
        }

        private void DrawScreens()
        {
            float WidthScale = GraphicsDevice.PresentationParameters.BackBufferWidth / (float)Constants.Width;
            float HeightScale = GraphicsDevice.PresentationParameters.BackBufferHeight / (float)Constants.Height;
            ScreenBatch.Scale = Matrix.CreateScale(WidthScale, HeightScale, 1f);
            // The game's pictures touch each other in their sheets: smoothed, each takes a line of those beside it.
            ScreenBatch.DefaultSampler = SamplerState.PointClamp;
            int LowestVisibleScreenIndex = GameScreen.GetLowestVisibleScreenIndex(ListGameScreen);
            for (int S = LowestVisibleScreenIndex; S >= 0; --S)
            {
                ListGameScreen[S].BeginDraw(ScreenBatch);
            }

            GraphicsDevice.SetRenderTarget(null);
            ScreenBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            GraphicsDevice.Clear(Color.Black);
            for (int S = LowestVisibleScreenIndex; S >= 0; --S)
            {
                GameScreen ActiveScreen = ListGameScreen[S];
                ActiveScreen.IsOnTop = S == 0;
                if (!ActiveScreen.RequireDrawFocus || ActiveScreen.IsOnTop)
                {
                    ActiveScreen.Draw(ScreenBatch);
                }
            }

            for (int S = LowestVisibleScreenIndex; S >= 0; --S)
            {
                ListGameScreen[S].EndDraw(ScreenBatch);
            }

            ScreenBatch.End();
        }

        /// <summary>
        /// The pictures drawn in the last second and the longest wait between two of them.
        /// </summary>
        private void CountFrame(GameTime gameTime)
        {
            double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
            ++FrameCount;
            FrameSeconds += Seconds;
            SlowestFrame = Math.Max(SlowestFrame, Seconds);
            if (FrameSeconds >= 1)
            {
                FrameText = FrameCount + " pictures in " + FrameSeconds.ToString("0.00") + " s, the slowest " + (SlowestFrame * 1000).ToString("0") + " ms";
                FrameCount = 0;
                FrameSeconds = 0;
                SlowestFrame = 0;
            }
        }

        protected override void UnloadContent()
        {
            foreach (GameScreen ActiveScreen in ListGameScreen)
            {
                ActiveScreen.Unload();
            }

            Audio.Dispose();
            base.UnloadContent();
        }
    }
}
