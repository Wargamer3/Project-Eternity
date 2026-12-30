using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Shows that the game is loading, then opens the world of a sorcerer and puts them in it.
    /// </summary>
    public sealed class SorcererSimLoadScreen : GameScreen
    {
        // The samples of each pixel with the MSAA option.
        private const int SampleCount = 4;

        private readonly SorcererSimTitleScreen TitleScreen;
        private readonly string SorcererName;
        // Null to continue a saved game.
        private readonly StartingSorcerer Start;
        // Started by the title screen.
        private readonly WorldPreparation Preparation;
        private SpriteFont fntNotice;
        private bool IsNoticeShown;
        // Null until it is open, behind this screen.
        private SorcererSimWorld World;

        public SorcererSimLoadScreen(SorcererSimTitleScreen TitleScreen, string SorcererName, StartingSorcerer Start, WorldPreparation Preparation)
        {
            RequireDrawFocus = true;
            this.TitleScreen = TitleScreen;
            this.SorcererName = SorcererName;
            this.Start = Start;
            this.Preparation = Preparation;
        }

        public override void Load()
        {
            fntNotice = Content.Load<SpriteFont>("Fonts/Arial15");
        }

        public override void Update(GameTime gameTime)
        {
            if (!IsNoticeShown)
            {
                return;
            }

            if (World == null)
            {
                OpenWorld();
            }
            else if (TownMass.PrepareWorld(GraphicsDevice, World))
            {
                RemoveScreen(TitleScreen);
                RemoveScreen(this);
            }
        }

        private void OpenWorld()
        {
            Sorcerer PlayedSorcerer;
            if (Start != null)
            {
                PlayedSorcerer = new Sorcerer(SorcererName, Start);
                PlayedSorcerer.CreateSaveFolder();
                PlayedSorcerer.Save();
            }
            else
            {
                PlayedSorcerer = new Sorcerer(SorcererName);
            }

            Preparation.Finish();
            World = new SorcererSimWorld(PlayedSorcerer.OpenWorld(), PlayedSorcerer);
            // The world chose its picture options.
            OpenDisplay();
            // The far towns are read in the background while the rest of the world opens.
            TownMass.PrepareWorld(GraphicsDevice, World);
            PushScreen(World);
            World.EnterSorcerer();
            World.PrepareNearestMatch();
            // The notice stays in front while the towns are read.
            ListGameScreen.Remove(this);
            ListGameScreen.Insert(0, this);
        }

        // The world draws for this size and reads its smoothing from its own options.
        private static void OpenDisplay()
        {
            Constants.Width = 1920;
            Constants.Height = 1080;
            Constants.ScreenSize = 0;
            Constants.graphics.PreferredBackBufferWidth = Constants.Width;
            Constants.graphics.PreferredBackBufferHeight = Constants.Height;
            Constants.graphics.PreferMultiSampling = PictureOptions.Msaa;
            Constants.graphics.PreparingDeviceSettings -= ChooseSampleCount;
            Constants.graphics.PreparingDeviceSettings += ChooseSampleCount;
            Constants.graphics.ApplyChanges();
            Constants.graphics.GraphicsDevice.Viewport = new Viewport(0, 0, Constants.Width, Constants.Height);
        }

        private static void ChooseSampleCount(object Sender, PreparingDeviceSettingsEventArgs DeviceSettings)
        {
            if (PictureOptions.Msaa)
            {
                DeviceSettings.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = SampleCount;
            }
            else
            {
                DeviceSettings.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 0;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height), new Color(24, 20, 34));
            g.DrawString(fntNotice, "Opening the world of " + SorcererName + "...", new Vector2(60, 60), Color.White);
            NextUpdateLoadsContent = !IsNoticeShown;
            IsNoticeShown = true;
        }
    }
}
