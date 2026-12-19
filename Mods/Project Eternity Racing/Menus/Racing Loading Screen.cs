using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The screen before a race, the original's 15_Loading: over the frame's lit metal background, the picture and name of the race's game type,
    /// a tip, and the turning loading ring with its Loading label. Its scene fades them in on activation.
    /// The race loads on its own thread from the screen's first update, while the ring turns, and replaces the screen once it is loaded and the
    /// scene has faded everything in. After the fade in, the Loading label pulses in a loop, InterpData_2. The menus' music stops as the screen
    /// opens, as the race's level replaces the menus' world.
    /// Each update waits on the thread, so the scene follows the real time, and the game is told that the next update loads content: it then
    /// runs one update per frame instead of catching up the time spent waiting, which the race would otherwise inherit.
    /// </summary>
    public sealed class RacingLoadingScreen : GameScreen
    {
        private const string LoadingText = "Loading";
        /// <summary>
        /// The length of the scene's fade in, InterpData_0.
        /// </summary>
        private const float FadeInLength = 2.2656f;
        /// <summary>
        /// The length of the Loading label's pulse, InterpData_2, which FISeqAct_UIInterp_2 loops once the fade in completes.
        /// </summary>
        private const float PulseLength = 2.00042f;
        /// <summary>
        /// How long each update waits on the loading thread. Drawing and presenting a frame hold the graphics context the thread needs to create the
        /// race's textures and buffers, so the screen leaves it to the thread most of the time and draws a frame every so often.
        /// </summary>
        private const int LoadingWaitMilliseconds = 50;
        private const float PictureLeft = 0.36328f * RacingMenuArt.ReferenceWidth;
        private const float PictureTop = 0.08333f * RacingMenuArt.ReferenceHeight;
        private const float PictureRight = 0.63672f * RacingMenuArt.ReferenceWidth;
        private const float PictureBottom = 0.48611f * RacingMenuArt.ReferenceHeight;
        /// <summary>
        /// GameType's top, docked below the picture, its text centred between the picture's sides at FILabelCenteredBig's scale.
        /// </summary>
        private const float GameTypeTop = 375f;
        private const float RingLeft = 0.425f * RacingMenuArt.ReferenceWidth;
        private const float RingTop = 0.81945f * RacingMenuArt.ReferenceHeight;
        private const float RingSize = 0.05f * RacingMenuArt.ReferenceWidth;
        /// <summary>
        /// LoadingMessage docked right of the ring, below its top by 0.22 of its height, at FILabelRightJustifed's scale.
        /// </summary>
        private const float LabelTop = RingTop + 0.22f * RingSize;
        private const float LabelTextScale = 0.4f;
        /// <summary>
        /// RandomLabel, wrapped and centred at FILabelVerySmall's scale.
        /// </summary>
        private const float TipTextScale = 0.33f;

        private static readonly Vector2 GameTypeTextScale = new Vector2(0.6f, 0.8f);
        private static readonly Rectangle TipBox = new Rectangle(216, 414, 861, 172);

        private readonly RacingMap Race;
        private readonly RacingMenuCurve BackgroundOpacityCurve;
        private readonly RacingMenuCurve PictureAlphaCurve;
        private readonly RacingMenuCurve GameTypeOpacityCurve;
        private readonly RacingMenuCurve TipOpacityCurve;
        private readonly RacingMenuCurve RingAlphaCurve;
        private readonly RacingMenuCurve RingOpacityCurve;
        private readonly RacingMenuCurve LabelPulseCurve;
        private readonly Thread RaceLoadingThread;
        private readonly System.Diagnostics.Stopwatch SceneClock;
        private readonly RacingMenuArt Art;
        private RacingGameType GameType;
        /// <summary>
        /// Empty when the race's arrays have no tip.
        /// </summary>
        private string Tip;
        private Dictionary<string, string> DicButtonNameByCommand;
        private float SceneTime;

        public RacingLoadingScreen(RacingMap Race)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Race = Race;
            Art = Race.MenuArt;
            BackgroundOpacityCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.47913f, 1f);
            PictureAlphaCurve = new RacingMenuCurve().AddUserKey(0.01545f, 0f, 0.60851f).AddKey(0.34015f, 1f);
            GameTypeOpacityCurve = new RacingMenuCurve().AddUserKey(0.02468f, 0f, 7.53995f).AddKey(0.33832f, 1f);
            TipOpacityCurve = new RacingMenuCurve().AddUserKey(1.92295f, 0f, 7.2477f).AddKey(2.24113f, 1f);
            RingAlphaCurve = new RacingMenuCurve().AddUserKey(0.7699f, 0f, 2.22887f).AddKey(1.04717f, 1f);
            RingOpacityCurve = new RacingMenuCurve().AddKey(0.7699f, 0f).AddKey(1.04717f, 1f);
            LabelPulseCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.99817f, 0.05f).AddKey(2.00092f, 1f);
            RaceLoadingThread = new Thread(Race.LoadInBackground);
            RaceLoadingThread.IsBackground = true;
            SceneClock = new System.Diagnostics.Stopwatch();
            SceneTime = 0f;
        }

        public override void Load()
        {
            GameType = RacingGameType.Load(Content, Race.RaceMode);

            RacingOptions Options = new RacingOptions();
            Options.LoadOptions();
            RacingLoadingTips LoadingTips = new RacingLoadingTips();
            Tip = LoadingTips.PickTip(Race, new Random());
            DicButtonNameByCommand = new RacingControlSet(Options.ControlSetIndex).DicButtonNameByCommand;
            Race.MenuSounds.StopMenuMusic();
            SceneClock.Start();
        }

        public override void Update(GameTime gameTime)
        {
            if (RaceLoadingThread.ThreadState.HasFlag(ThreadState.Unstarted))
            {
                RaceLoadingThread.Start();
            }
            else if (RaceLoadingThread.Join(LoadingWaitMilliseconds) && SceneTime >= FadeInLength)
            {
                RemoveScreen(this);
                Race.NextUpdateLoadsContent = true;
                PushScreen(Race);
                return;
            }

            SceneTime = (float)SceneClock.Elapsed.TotalSeconds;
        }

        /// <summary>
        /// The Loading label's opacity: fully on through the fade in, then pulsing.
        /// </summary>
        private float GetLabelPulse()
        {
            if (SceneTime < FadeInLength)
            {
                return 1f;
            }

            return LabelPulseCurve.GetValue((SceneTime - FadeInLength) % PulseLength);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            NextUpdateLoadsContent = true;
            g.End();
            g.GraphicsDevice.Clear(Color.Black);
            Art.Begin(g, SceneTime);

            Art.UseBackground();
            Rectangle MetalSource = new Rectangle(0, 0, Art.sprBackgroundMetal.Width, Art.sprBackgroundMetal.Height);
            RacingMenuArt.DrawFaces(g, Art.sprBackgroundMetal, MetalSource, 0f, 0f, RacingMenuArt.ReferenceWidth, RacingMenuArt.ReferenceHeight, 0f, BackgroundOpacityCurve.GetValue(SceneTime));

            float GameTypeOpacity = GameTypeOpacityCurve.GetValue(SceneTime);
            if (GameType.sprPicture != null)
            {
                Texture2D sprPicture = GameType.sprPicture;
                float PictureAlpha = PictureAlphaCurve.GetValue(SceneTime) * GameTypeOpacity;
                Art.UsePictureBox();
                RacingMenuArt.DrawFaces(g, sprPicture, new Rectangle(0, 0, sprPicture.Width, sprPicture.Height), PictureLeft, PictureTop, PictureRight, PictureBottom, 0f, PictureAlpha);
            }

            DrawGameType(g, GameType.Name, GameTypeOpacity);

            if (Tip.Length > 0)
            {
                RacingMenuButtonText.Draw(g, Art, Tip, DicButtonNameByCommand, TipBox, TipTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont), RacingMenuTextMaterial.Plain,
                    TipOpacityCurve.GetValue(SceneTime), RacingMenuButtonText.Alignments.Centred);
            }

            float RingOpacity = RingOpacityCurve.GetValue(SceneTime);
            Art.UseLoading();
            RacingMenuArt.DrawFaces(g, Art.sprLoadingRing, new Rectangle(0, 0, Art.sprLoadingRing.Width, Art.sprLoadingRing.Height), RingLeft, RingTop, RingLeft + RingSize,
                RingTop + RingSize, 0f, RingAlphaCurve.GetValue(SceneTime) * RingOpacity);

            Art.UseText(RacingMenuTextMaterial.Plain);
            float LabelHeight = LabelTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, LoadingText, new Vector2(RingLeft + RingSize, LabelTop), LabelHeight, Color.White * RingOpacity * GetLabelPulse());
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        /// <summary>
        /// The game type's name centred between the picture's sides, at FILabelCenteredBig's scale, wider than high.
        /// </summary>
        private void DrawGameType(CustomSpriteBatch g, string GameTypeName, float Opacity)
        {
            SpriteFont Font = Art.RegularFont;
            float TextWidth = Font.MeasureString(GameTypeName).X * GameTypeTextScale.X;
            Vector2 TextPosition = RaceHudLayout.GetScreenPosition(new Vector2((PictureLeft + PictureRight - TextWidth) / 2f, GameTypeTop));
            Art.UseText(RacingMenuTextMaterial.Plain);
            g.DrawString(Font, GameTypeName, TextPosition, Color.White * Opacity, 0f, Vector2.Zero, GameTypeTextScale * RaceHudLayout.GetScreenScale(), SpriteEffects.None, 0f);
        }
    }
}
