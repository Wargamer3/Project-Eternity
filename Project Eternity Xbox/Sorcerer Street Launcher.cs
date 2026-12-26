using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Xbox
{
    public sealed class SorcererStreetLauncher : Game
    {
        public const int ScreenWidth = 1920;
        public const int ScreenHeight = 1080;
        private const float StickDirectionThreshold = 0.6f;
        private const float WheelValuePerSecond = 1440f;//12 notches of a mouse wheel

        private readonly GraphicsDeviceManager Graphics;
        public readonly XboxAudioSystem Audio;
        public bool ShowDiagnostics;
        private readonly ControllerHelper Controller;
        private KeyboardState PreviousKeyboardState;
        private Vector2 PointerPosition;
        private float ControllerWheelValue;

        public readonly List<GameScreen> ListScreen;
        private SpriteBatch NativeSpriteBatch;
        private CustomSpriteBatch SharedSpriteBatch;
        private SpriteBatch ScreenSpriteBatch;
        private ContentManager SharedContent;
        private SpriteFont ErrorFont;
        private readonly Stopwatch FrameTimer;
        private double PreviousFrameSeconds;
        private double FrameSampleStartSeconds;
        private double LongestFrameMilliseconds;
        private int FramesInSample;
        private string FrameRateText;
        private string PreviousScreenName;
        private SorcererStreetBattleParams GameplayParams;
        public string Status;
        public bool Failed;
        private bool ResetFrameTiming;

        public string ControllerStatus
        {
            get
            {
                return "Left stick: pointer | Right stick or triggers: scroll | A: select/confirm | B: cancel | D-pad: game menus | View: diagnostics";
            }
        }

        public SorcererStreetLauncher()
        {
            ListScreen = new List<GameScreen>();
            FrameTimer = new Stopwatch();
            FrameRateText = "FPS: measuring...";
            PreviousScreenName = string.Empty;
            Status = "Starting Sorcerer Street";
            Graphics = new GraphicsDeviceManager(this);
            Graphics.GraphicsProfile = GraphicsProfile.HiDef;
            Graphics.PreferredBackBufferWidth = 1920;
            Graphics.PreferredBackBufferHeight = 1080;
            Audio = new XboxAudioSystem();
            Controller = new ControllerHelper(PlayerIndex.One);
            Content.RootDirectory = "Content";
            PreviousKeyboardState = new KeyboardState();
            PointerPosition = new Vector2(960, 540);
            IsMouseVisible = false;
        }

        protected override void Initialize()
        {
            base.Initialize();
            Constants.graphics = Graphics;
            Audio.Initialize();
            GameScreen.serviceProvider = Services;
            GameScreen.GraphicsDevice = GraphicsDevice;
            GameScreen.FMODSystem = Audio.SharedSystem;
            InitializeScreens(GraphicsDevice, Content);
#if DEBUG
            StartupCodeCompilation GameCode = new StartupCodeCompilation(AppDomain.CurrentDomain.GetAssemblies());
            GameCode.Start();
#endif
            ShowDiagnostics = Failed;
        }

        protected override void Update(GameTime GameTime)
        {
            Controller.Update();
            Constants.TotalGameTime = GameTime.TotalGameTime.TotalSeconds;
            KeyboardState KeyboardState = Keyboard.GetState();
            if (Controller.IsButtonPressed(Buttons.Back) || KeyboardState.IsKeyDown(Keys.F1) && PreviousKeyboardState.IsKeyUp(Keys.F1))
            {
                ShowDiagnostics = !ShowDiagnostics;
            }
            UpdateGameInput(KeyboardState, GameTime);
            if (!ShowDiagnostics)
            {
                UpdateScreens(GameTime);
            }
            PreviousKeyboardState = KeyboardState;
            Audio.Update();
            base.Update(GameTime);
        }

        private void UpdateGameInput(KeyboardState KeyboardState, GameTime GameTime)
        {
            List<Keys> ListKeys = new List<Keys>(KeyboardState.GetPressedKeys());
            AddControllerKey(ListKeys, Buttons.A, Keys.X);
            AddControllerKey(ListKeys, Buttons.B, Keys.Z);
            AddControllerKey(ListKeys, Buttons.X, Keys.A);
            AddControllerKey(ListKeys, Buttons.Y, Keys.S);
            AddControllerKey(ListKeys, Buttons.LeftShoulder, Keys.D);
            AddControllerKey(ListKeys, Buttons.RightShoulder, Keys.C);
            AddControllerKey(ListKeys, Buttons.DPadUp, Keys.Up);
            AddControllerKey(ListKeys, Buttons.DPadDown, Keys.Down);
            AddControllerKey(ListKeys, Buttons.DPadLeft, Keys.Left);
            AddControllerKey(ListKeys, Buttons.DPadRight, Keys.Right);
            if (IsMatchOnTop())
            {
                AddStickKeys(ListKeys);
            }
            if (KeyboardState.IsKeyDown(Keys.Enter))
            {
                ListKeys.Add(Keys.X);
            }
            KeyboardHelper.PlayerStateLast = KeyboardHelper.PlayerState;
            KeyboardHelper.PlayerState = new KeyboardState(ListKeys.ToArray());
            KeyboardHelper.UpdateKeyboardStatus();
            MouseHelper.MouseStateLast = MouseHelper.MouseStateCurrent;
            MouseState PhysicalMouse = Mouse.GetState();
            if (Controller.IsConnected)
            {
                if (!IsMatchOnTop())
                {
                    Vector2 Stick = Controller.LeftStickPosition();
                    PointerPosition += new Vector2(Stick.X, -Stick.Y) * Convert.ToSingle(GameTime.ElapsedGameTime.TotalSeconds) * 950f;
                    PointerPosition.X = MathHelper.Clamp(PointerPosition.X, 0, ScreenWidth - 1);
                    PointerPosition.Y = MathHelper.Clamp(PointerPosition.Y, 0, ScreenHeight - 1);
                    float ScrollDirection = Controller.RightStickPosition().Y + Controller.LeftTriggerPosition() - Controller.RightTriggerPosition();
                    ControllerWheelValue += ScrollDirection * Convert.ToSingle(GameTime.ElapsedGameTime.TotalSeconds) * WheelValuePerSecond;
                }
                int WheelValue = PhysicalMouse.ScrollWheelValue + Convert.ToInt32(ControllerWheelValue);
                ButtonState LeftButton = ButtonState.Released;
                ButtonState RightButton = ButtonState.Released;
                if (Controller.IsButtonDown(Buttons.A))
                {
                    LeftButton = ButtonState.Pressed;
                }
                if (Controller.IsButtonDown(Buttons.B))
                {
                    RightButton = ButtonState.Pressed;
                }
                MouseHelper.MouseStateCurrent = new MouseState(Convert.ToInt32(PointerPosition.X), Convert.ToInt32(PointerPosition.Y), WheelValue, LeftButton, ButtonState.Released, RightButton, ButtonState.Released, ButtonState.Released);
            }
            else
            {
                int PointerX = PhysicalMouse.X * ScreenWidth / GraphicsDevice.Viewport.Width;
                int PointerY = PhysicalMouse.Y * ScreenHeight / GraphicsDevice.Viewport.Height;
                int WheelValue = PhysicalMouse.ScrollWheelValue + Convert.ToInt32(ControllerWheelValue);
                PointerPosition = new Vector2(PointerX, PointerY);
                MouseHelper.MouseStateCurrent = new MouseState(PointerX, PointerY, WheelValue, PhysicalMouse.LeftButton, PhysicalMouse.MiddleButton, PhysicalMouse.RightButton, PhysicalMouse.XButton1, PhysicalMouse.XButton2);
            }
        }

        private bool IsMatchOnTop()
        {
            return GameplayParams.Map != null && ListScreen.Count > 0 && ListScreen[0] == GameplayParams.Map;
        }

        private void AddStickKeys(List<Keys> ListKeys)
        {
            Vector2 Stick = Controller.LeftStickPosition();
            if (Stick.X < -StickDirectionThreshold)
            {
                ListKeys.Add(Keys.Left);
            }
            else if (Stick.X > StickDirectionThreshold)
            {
                ListKeys.Add(Keys.Right);
            }
            if (Stick.Y > StickDirectionThreshold)
            {
                ListKeys.Add(Keys.Up);
            }
            else if (Stick.Y < -StickDirectionThreshold)
            {
                ListKeys.Add(Keys.Down);
            }
        }

        private void AddControllerKey(List<Keys> ListKeys, Buttons Button, Keys Key)
        {
            if (Controller.IsButtonDown(Button))
            {
                ListKeys.Add(Key);
            }
        }

        protected override void Draw(GameTime GameTime)
        {
            BeginDrawScreens(GraphicsDevice);
            GraphicsDevice.Clear(new Color(20, 32, 48));
            DrawScreens(GraphicsDevice, PointerPosition);
            if (ResetFrameTiming)
            {
                ResetFrameTiming = false;
                ResetElapsedTime();
            }
            base.Draw(GameTime);
        }

        protected override void UnloadContent()
        {
            UnloadScreens();
            Audio.Dispose();
            base.UnloadContent();
        }

        private void InitializeScreens(GraphicsDevice Device, ContentManager Content)
        {
            SharedContent = Content;
            Constants.Width = ScreenWidth;
            Constants.Height = ScreenHeight;
            Constants.ScreenSize = 0;
            GameScreen.ContentFallback = Content;
            NativeSpriteBatch = new SpriteBatch(Device);
            ScreenSpriteBatch = new SpriteBatch(Device);
            SharedSpriteBatch = new CustomSpriteBatch(ScreenSpriteBatch);
            try
            {
                ErrorFont = Content.Load<SpriteFont>("Fonts/Arial16");
                ErrorFont.DefaultCharacter = '?';
#if WINDOWS_UAP
                string[] ArrayPluginName = new string[]
                {
                    "Project Eternity Base Item.dll",
                    "Project Eternity Core AIs.dll",
                    "Project Eternity Core Timelines.dll",
                    "Project Eternity Core Scripts.dll",
                    "Project Eternity Battle Map Scripts.dll",
                    "Project Eternity Core Effects.dll",
                    "Project Eternity Sorcerer Street Effects.dll",
                    "Project Eternity Sorcerer Street Mutators.dll",
                    "Project Eternity Sorcerer Street Timelines.dll",
                    "Project Eternity Sorcerer Street Scripts.dll"
                };
                foreach (string PluginName in ArrayPluginName)
                {
                    ReflectionHelper.RegisterCorePluginAssembly(ReflectionHelper.LoadPluginAssembly(PluginName));
                }
#endif
                ReflectionHelper.RegisterCorePluginAssembly(ReflectionHelper.LoadPluginAssembly("Project Eternity Battle Map Props.dll"));
                GameScreen.LoadHelpers(Content);
                TextHelper.LoadHelpers(Content);
                BattleMap.DicGlobalVariables = new Dictionary<string, string>();
                BattleMap.DicRouteChoices = new Dictionary<string, int>();
                SorcererStreetMap MapTemplate = new SorcererStreetMap();
                BattleMap.DicBattmeMapType[SorcererStreetMap.MapType] = MapTemplate;
                GameplayParams = MapTemplate.SorcererStreetParams;
                SorcererStreetLobby Lobby = new SorcererStreetLobby(false);
                Lobby.ListGameScreen = ListScreen;
                ListScreen.Add(Lobby);
                Device.SetRenderTarget(null);
                Lobby.Load();
                Device.SetRenderTarget(null);
                UpdateStatus();
                ResetFrameTiming = true;
            }
            catch (Exception LoadError)
            {
                SetFailure(LoadError);
                Device.SetRenderTarget(null);
            }
            FrameTimer.Restart();
        }

        private void UpdateScreens(GameTime GameTime)
        {
            if (Failed)
            {
                return;
            }
            try
            {
                GameScreen.GraphicsDevice.SetRenderTarget(null);
                for (int S = ListScreen.Count - 1; S >= 0; --S)
                {
                    if (!ListScreen[S].Alive)
                    {
                        ListScreen[S].Unload();
                        if (ListScreen[S].Content != SharedContent)
                        {
                            ListScreen[S].Content.Unload();
                        }
                        ListScreen.RemoveAt(S);
                    }
                }
                for (int S = ListScreen.Count - 1; S >= 0; --S)
                {
                    GameScreen ActiveScreen = ListScreen[S];
                    ActiveScreen.IsOnTop = S == 0;
                    if (ActiveScreen.Alive && (!ActiveScreen.RequireFocus || ActiveScreen.IsOnTop))
                    {
                        ActiveScreen.Update(GameTime);
                    }
                }
                UpdateStatus();
            }
            catch (Exception UpdateError)
            {
                SetFailure(UpdateError);
            }
            finally
            {
                GameScreen.GraphicsDevice.SetRenderTarget(null);
            }
        }

        private void UpdateStatus()
        {
            if (ListScreen.Count == 0)
            {
                Status = "Sorcerer Street closed";
                return;
            }
            Status = ListScreen[0].GetType().Name;
            if (GameplayParams.Map != null && ListScreen.Contains(GameplayParams.Map) && GameplayParams.Map.ListActionMenuChoice.HasMainPanel)
            {
                Status += " | " + GameplayParams.Map.ListActionMenuChoice.Last().Name;
            }
            if (Status != PreviousScreenName)
            {
                PreviousScreenName = Status;
                ResetFrameTiming = true;
                System.Diagnostics.Debug.WriteLine("Xbox game screen: " + Status);
            }
        }

        private void SetFailure(Exception Error)
        {
            Failed = true;
            Status = Error.ToString();
            System.Diagnostics.Debug.WriteLine("Xbox game failed: " + Status);
        }

        private void BeginDrawScreens(GraphicsDevice Device)
        {
            if (Failed)
            {
                return;
            }
            try
            {
                SharedSpriteBatch.Scale = Matrix.CreateScale(Device.Viewport.Width / Convert.ToSingle(ScreenWidth), Device.Viewport.Height / Convert.ToSingle(ScreenHeight), 1f);
                int LowestVisibleScreenIndex = GameScreen.GetLowestVisibleScreenIndex(ListScreen);
                for (int S = 0; S <= LowestVisibleScreenIndex; ++S)
                {
                    Device.SetRenderTarget(null);
                    ListScreen[S].BeginDraw(SharedSpriteBatch);
                }
                Device.SetRenderTarget(null);
            }
            catch (Exception DrawError)
            {
                SetFailure(DrawError);
            }
            finally
            {
                Device.SetRenderTarget(null);
            }
        }

        private void DrawScreens(GraphicsDevice Device, Vector2 PointerPosition)
        {
            UpdateFrameRate();
            if (!Failed)
            {
                try
                {
                    SharedSpriteBatch.Scale = Matrix.CreateScale(Device.Viewport.Width / Convert.ToSingle(ScreenWidth), Device.Viewport.Height / Convert.ToSingle(ScreenHeight), 1f);
                    Device.Clear(Color.Black);
                    SharedSpriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
                    int LowestVisibleScreenIndex = GameScreen.GetLowestVisibleScreenIndex(ListScreen);
                    for (int S = LowestVisibleScreenIndex; S >= 0; --S)
                    {
                        GameScreen ActiveScreen = ListScreen[S];
                        ActiveScreen.IsOnTop = S == 0;
                        if (!ActiveScreen.RequireDrawFocus || ActiveScreen.IsOnTop)
                        {
                            ActiveScreen.Draw(SharedSpriteBatch);
                        }
                    }
                    for (int S = 0; S <= LowestVisibleScreenIndex; ++S)
                    {
                        ListScreen[S].EndDraw(SharedSpriteBatch);
                    }
                    SharedSpriteBatch.End();
                }
                catch (Exception DrawError)
                {
                    SetFailure(DrawError);
                }
            }
            Device.SetRenderTarget(null);
            NativeSpriteBatch.Begin();
            if (Failed && ErrorFont != null)
            {
                NativeSpriteBatch.DrawString(ErrorFont, "Sorcerer Street could not continue. Open diagnostics with View / F1.\n" + Status, new Vector2(24, 24), Color.White);
            }
            else if (!Failed && (!Controller.IsConnected || !IsMatchOnTop()))
            {
                Vector2 ScreenPointer = PointerPosition * new Vector2(Device.Viewport.Width / Convert.ToSingle(ScreenWidth), Device.Viewport.Height / Convert.ToSingle(ScreenHeight));
                NativeSpriteBatch.Draw(GameScreen.sprPixel, new Rectangle(Convert.ToInt32(ScreenPointer.X) - 7, Convert.ToInt32(ScreenPointer.Y) - 1, 15, 3), Color.Black);
                NativeSpriteBatch.Draw(GameScreen.sprPixel, new Rectangle(Convert.ToInt32(ScreenPointer.X) - 1, Convert.ToInt32(ScreenPointer.Y) - 7, 3, 15), Color.Black);
                NativeSpriteBatch.Draw(GameScreen.sprPixel, new Rectangle(Convert.ToInt32(ScreenPointer.X) - 6, Convert.ToInt32(ScreenPointer.Y), 13, 1), Color.Yellow);
                NativeSpriteBatch.Draw(GameScreen.sprPixel, new Rectangle(Convert.ToInt32(ScreenPointer.X), Convert.ToInt32(ScreenPointer.Y) - 6, 1, 13), Color.Yellow);
            }
            if (ErrorFont != null && GameScreen.sprPixel != null)
            {
                Vector2 TextSize = ErrorFont.MeasureString(FrameRateText);
                Vector2 TextPosition = new Vector2(Device.Viewport.Width - TextSize.X - 32, 24);
                Rectangle Background = new Rectangle(Convert.ToInt32(TextPosition.X) - 8, 16, Convert.ToInt32(TextSize.X) + 16, Convert.ToInt32(TextSize.Y) + 16);
                NativeSpriteBatch.Draw(GameScreen.sprPixel, Background, Color.Black * 0.85f);
                NativeSpriteBatch.DrawString(ErrorFont, FrameRateText, TextPosition, Color.Lime);
            }
            NativeSpriteBatch.End();
        }

        private void UpdateFrameRate()
        {
            double CurrentSeconds = FrameTimer.Elapsed.TotalSeconds;
            double FrameMilliseconds = (CurrentSeconds - PreviousFrameSeconds) * 1000;
            PreviousFrameSeconds = CurrentSeconds;
            LongestFrameMilliseconds = Math.Max(LongestFrameMilliseconds, FrameMilliseconds);
            ++FramesInSample;
            double SampleSeconds = CurrentSeconds - FrameSampleStartSeconds;
            if (SampleSeconds < 0.5)
            {
                return;
            }
            double FramesPerSecond = FramesInSample / SampleSeconds;
            double AverageFrameMilliseconds = SampleSeconds * 1000 / FramesInSample;
            FrameRateText = "FPS: " + FramesPerSecond.ToString("0.0", CultureInfo.InvariantCulture)
                + " | " + AverageFrameMilliseconds.ToString("0.0", CultureInfo.InvariantCulture) + " ms"
                + " | Max: " + LongestFrameMilliseconds.ToString("0.0", CultureInfo.InvariantCulture) + " ms";
            FramesInSample = 0;
            FrameSampleStartSeconds = CurrentSeconds;
            LongestFrameMilliseconds = 0;
        }

        private void UnloadScreens()
        {
            foreach (GameScreen ActiveScreen in ListScreen)
            {
                ActiveScreen.Unload();
                if (ActiveScreen.Content != SharedContent)
                {
                    ActiveScreen.Content.Dispose();
                }
            }
            ListScreen.Clear();
            ScreenSpriteBatch.Dispose();
            NativeSpriteBatch.Dispose();
        }
    }
}
