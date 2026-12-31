using System;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimLoadScreen : GameScreen
    {
        const uint QuitMessage = 0x0012;
        const uint RemoveMessage = 0x0001;

        static LifeSimLoadScreen Live;

        SpriteFont Font;
        SpriteBatch Ink;
        string Status = "Loading";
        float Fill = 0.08f;
        float CountFrom;
        bool Counting;
        bool Drawn;
        bool Started;
        bool Painting;

        readonly LifeSimLaunchScreen Launcher;
        readonly string WorldFolder;
        readonly CharacterSave SavedCharacter;
        readonly string Template;
        readonly bool StartsArena;
        readonly int ArenaTeamSize;
        readonly string ArenaClassName;

        internal LifeSimLoadScreen(LifeSimLaunchScreen Launcher, string WorldFolder, CharacterSave SavedCharacter, string Template, bool StartsArena, int ArenaTeamSize, string ArenaClassName)
        {
            this.Launcher = Launcher;
            this.WorldFolder = WorldFolder;
            this.SavedCharacter = SavedCharacter;
            this.Template = Template;
            this.StartsArena = StartsArena;
            this.ArenaTeamSize = ArenaTeamSize;
            this.ArenaClassName = ArenaClassName;
            RequireDrawFocus = true;
            Live = this;
        }

        public static GameScreen OpenScenePlaytest(string[] ArrayArgs)
        {
            return ScenePlaySession.ReadLaunch(ArrayArgs);
        }

        public static void Report(string Line)
        {
            LifeSimLoadScreen Screen = Live;
            if (Screen == null)
            {
                return;
            }

            Screen.Paint(Line, -1, 0);
        }

        public static void Report(string Line, int Done, int Total)
        {
            LifeSimLoadScreen Screen = Live;
            if (Screen == null)
            {
                return;
            }

            Screen.Paint(Line, Done, Total);
        }

        public override void Load()
        {
            Font = Content.Load<SpriteFont>("Fonts/Arial15");
        }

        public override void Unload()
        {
            if (Live == this)
            {
                Live = null;
            }

            if (Ink != null)
            {
                Ink.Dispose();
                Ink = null;
            }

            base.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            if (!Drawn || Started)
            {
                return;
            }

            Started = true;
            NavMapGameManager Map = null;
            try
            {
                SavedOptions.Load();
                OpenDisplay();
                Content.Unload();
                Font = Content.Load<SpriteFont>("Fonts/Arial15");
                if (Ink != null)
                {
                    Ink.Dispose();
                }

                Ink = new SpriteBatch(GraphicsDevice);
                LifeSimCharacterParams.Init();
                Map = new NavMapGameManager(WorldSlot.ReadFolder(WorldFolder));
                Map.HasCrimes = true;
                Map.HasWideSight = true;
                if (StartsArena)
                {
                    Map.Arena = new ArenaSession(WorldStream.Slot.Logic.ListArea, ArenaTeamSize, ArenaClassName);
                }

                PushScreen(Map);
                PlayerOverseer Player = Map.ListLocalPlayer[0];
                if (ScenePlaySession.InPreview)
                {
                    if (!ScenePlaySession.Enter(Map, Player))
                    {
                        Environment.ExitCode = 1;
                        RemoveScreen(Map);
                    }
                    return;
                }
                ActionPanelClaimCharacter Choice;
                if (SavedCharacter != null)
                {
                    Choice = new ActionPanelClaimCharacter(Player, Map, Player.ActionHolder, SavedCharacter);
                }
                else
                {
                    Choice = new ActionPanelClaimCharacter(Player, Map, Player.ActionHolder, Template, false);
                }
                Player.ActionHolder.AddToPanelListAndSelect(Choice);
                RemoveScreen(Launcher);
            }
            catch (Exception Error) when (Error is System.IO.IOException || Error is System.IO.InvalidDataException || Error is UnauthorizedAccessException || Error is Microsoft.Xna.Framework.Content.ContentLoadException)
            {
                if (Map != null && ListGameScreen.Contains(Map))
                {
                    RemoveScreen(Map);
                }
                if (Launcher != null)
                {
                    Launcher.LoadFailed(Error.Message);
                }
                else
                {
                    Environment.ExitCode = 1;
                }
            }
            finally
            {
                if (Live == this)
                {
                    Live = null;
                }

                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Drawn = true;
            NextUpdateLoadsContent = !Started;
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Show(g);
        }

        void Paint(string Line, int Done, int Total)
        {
            if (Total > 0)
            {
                if (!Counting)
                {
                    Counting = true;
                    CountFrom = Fill;
                }

                Status = Line + "  " + Done + " / " + Total;
                float Portion = Done / (float)Total;
                Fill = CountFrom + (0.88f - CountFrom) * Portion;
            }
            else
            {
                Counting = false;
                Status = Line;
                Fill = Math.Min(0.92f, Fill + 0.05f);
            }
            if (Font == null || Ink == null || Painting || GraphicsDevice == null)
            {
                return;
            }

            Painting = true;
            try
            {
                GraphicsDevice.SetRenderTarget(null);
                GraphicsDevice.Clear(new Color(16, 18, 24));
                CustomSpriteBatch g = new CustomSpriteBatch(Ink);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                Show(g);
                g.End();
                GraphicsDevice.Present();
                if (ListGameScreen != null && ListGameScreen.Count > 0 && ListGameScreen[0] == this)
                {
                    Pump();
                }
            }
            finally
            {
                Painting = false;
            }
        }

        void Show(CustomSpriteBatch g)
        {
            int Width = GraphicsDevice.Viewport.Width;
            int Height = GraphicsDevice.Viewport.Height;
            g.Draw(sprPixel, new Rectangle(0, 0, Width, Height), new Color(16, 18, 24));
            if (Font == null)
            {
                return;
            }

            float TitleScale = 2.4f;
            string Title = "Life Sim";
            Vector2 TitleSize = Font.MeasureString(Title) * TitleScale;
            Vector2 TitleAt = new Vector2((Width - TitleSize.X) * 0.5f, Height * 0.40f);
            g.DrawString(Font, Title, TitleAt, new Color(236, 228, 210), 0f, Vector2.Zero, TitleScale, SpriteEffects.None, 0f);

            Vector2 StatusSize = Font.MeasureString(Status);
            Vector2 StatusAt = new Vector2((Width - StatusSize.X) * 0.5f, TitleAt.Y + TitleSize.Y + 28f);
            g.DrawString(Font, Status, StatusAt, new Color(186, 196, 188));

            int BarWidth = Math.Min(520, Width - 80);
            if (BarWidth < 40)
            {
                BarWidth = 40;
            }

            int BarX = (Width - BarWidth) / 2;
            int BarY = (int)StatusAt.Y + (int)StatusSize.Y + 22;
            int Filled = (int)(BarWidth * Fill);
            if (Filled < 1)
            {
                Filled = 1;
            }

            g.Draw(sprPixel, new Rectangle(BarX, BarY, BarWidth, 8), new Color(40, 46, 52));
            g.Draw(sprPixel, new Rectangle(BarX, BarY, Filled, 8), new Color(126, 168, 112));
        }

        void OpenDisplay()
        {
            Constants.Width = 1920;
            Constants.Height = 1080;
            Constants.ScreenSize = 0;
            Constants.graphics.PreferredBackBufferWidth = Constants.Width;
            Constants.graphics.PreferredBackBufferHeight = Constants.Height;
            Constants.graphics.PreferMultiSampling = PictureOptions.Msaa;
            Constants.graphics.PreparingDeviceSettings -= Smooth;
            Constants.graphics.PreparingDeviceSettings += Smooth;
            Constants.graphics.IsFullScreen = false;
            Constants.graphics.ApplyChanges();
            Constants.graphics.GraphicsDevice.Viewport = new Viewport(0, 0, Constants.Width, Constants.Height);
        }

        static void Smooth(object Sender, PreparingDeviceSettingsEventArgs Ready)
        {
            if (PictureOptions.Msaa)
            {
                Ready.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 4;
            }
            else
            {
                Ready.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 0;
            }
        }

        static void Pump()
        {
            WindowMessage Message;
            int Guard = 0;
            while (Guard < 32 && PeekMessage(out Message, IntPtr.Zero, 0, 0, RemoveMessage))
            {
                Guard++;
                if (Message.Message == QuitMessage)
                {
                    PostMessage(Message.Handle, QuitMessage, Message.WParam, Message.LParam);
                    break;
                }

                TranslateMessage(ref Message);
                DispatchMessage(ref Message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WindowMessage
        {
            public IntPtr Handle;
            public uint Message;
            public IntPtr WParam;
            public IntPtr LParam;
            public uint Time;
            public int X;
            public int Y;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern bool PeekMessage(out WindowMessage Message, IntPtr Window, uint FilterMin, uint FilterMax, uint Flags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern bool TranslateMessage(ref WindowMessage Message);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr DispatchMessage(ref WindowMessage Message);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern bool PostMessage(IntPtr Window, uint Message, IntPtr WParam, IntPtr LParam);
    }
}
