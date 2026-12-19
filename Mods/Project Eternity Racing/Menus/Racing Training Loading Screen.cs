using System.Collections.Generic;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The screen before a training race, the tutorial's FI_UI_LoadingScreens scene: over the frame's lit metal background (BG_base), the
    /// scene's pictures in their rounded boxes and its labels, and the turning loading ring with its Loading label, as in 15_Loading.
    /// The race loads on its own thread while the ring turns. Once it is loaded, the ring and its label make way for the Continue label, which
    /// waits for the player to confirm before the race replaces the screen. The scene's activation loops the Loading label's pulse, InterpData_2,
    /// and the Continue label's, InterpData_0; the original's code that shows Continue once the level is loaded was not found, so it is shown
    /// only then. The menus' music stops as the screen opens.
    /// While the race loads, each update waits on the thread, so the scene follows the real time, and the game is told that the next update
    /// loads content, to run one update per frame instead of catching up the time spent waiting.
    /// </summary>
    public sealed class RacingTrainingLoadingScreen : GameScreen
    {
        private const string LoadingText = "Loading";
        private const string ContinueText = "Press <FIButtons:A> to continue";
        private const float ContinuePulseLength = 1.48235f;
        private const float LoadingPulseLength = 2.00042f;
        private const int LoadingWaitMilliseconds = 50;
        private const float RingLeft = 0.425f * RacingMenuArt.ReferenceWidth;
        private const float RingTop = 0.81945f * RacingMenuArt.ReferenceHeight;
        private const float RingSize = 0.05f * RacingMenuArt.ReferenceWidth;
        private const float LoadingLabelTop = RingTop + 0.22f * RingSize;
        private const float HeadingTextScale = 0.75f;
        private const float BodyTextScale = 0.33f;
        private const float ButtonTextScale = 0.4f;
        /// <summary>
        /// The width a label on one line is drawn in, wider than any of the scenes' button labels.
        /// </summary>
        private const int SingleLineWidth = 1280;

        /// <summary>
        /// Continue, centred across the screen between 0.86805 and 0.90694 of its height.
        /// </summary>
        private static readonly Rectangle ContinueBox = new Rectangle(0, 625, 1280, 28);

        private readonly RacingMap Race;
        private readonly RacingTrainingLoadingScene Scene;
        private readonly RacingMenuCurve ContinuePulseCurve;
        private readonly RacingMenuCurve LoadingPulseCurve;
        private readonly Thread RaceLoadingThread;
        private readonly System.Diagnostics.Stopwatch SceneClock;
        private readonly List<Texture2D> ListPictureTexture;
        private readonly RacingMenuArt Art;
        private Dictionary<string, string> DicButtonNameByCommand;
        private bool IsRaceLoaded;
        private float SceneTime;

        public RacingTrainingLoadingScreen(RacingMap Race, RacingTrainingLoadingScene Scene)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Race = Race;
            Art = Race.MenuArt;
            this.Scene = Scene;
            ContinuePulseCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.72484f, 1f).AddKey(1.48954f, 0f);
            LoadingPulseCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.99817f, 0.05f).AddKey(2.00092f, 1f);
            RaceLoadingThread = new Thread(Race.LoadInBackground);
            RaceLoadingThread.IsBackground = true;
            ListPictureTexture = new List<Texture2D>();
            IsRaceLoaded = false;
            SceneClock = new System.Diagnostics.Stopwatch();
            SceneTime = 0f;
        }

        public override void Load()
        {
            foreach (RacingTrainingLoadingPicture ScenePicture in Scene.ListPicture)
            {
                ListPictureTexture.Add(Content.Load<Texture2D>(RacingMenuArt.MenuFolder + ScenePicture.PicturePath));
            }

            RacingOptions Options = new RacingOptions();
            Options.LoadOptions();
            DicButtonNameByCommand = new RacingControlSet(Options.ControlSetIndex).DicButtonNameByCommand;
            Race.MenuSounds.StopMenuMusic();
            SceneClock.Start();
        }

        public override void Update(GameTime gameTime)
        {
            SceneTime = (float)SceneClock.Elapsed.TotalSeconds;
            if (RaceLoadingThread.ThreadState.HasFlag(ThreadState.Unstarted))
            {
                RaceLoadingThread.Start();
            }
            else if (!IsRaceLoaded)
            {
                IsRaceLoaded = RaceLoadingThread.Join(LoadingWaitMilliseconds);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                RemoveScreen(this);
                Race.NextUpdateLoadsContent = true;
                PushScreen(Race);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            NextUpdateLoadsContent = !IsRaceLoaded;
            g.End();
            g.GraphicsDevice.Clear(Color.Black);
            Art.Begin(g, SceneTime);

            Art.UseBackground();
            RacingMenuArt.DrawFaces(g, Art.sprBackgroundMetal, 0f, 0f, RacingMenuArt.ReferenceWidth, RacingMenuArt.ReferenceHeight, 0f);

            Art.UsePictureBox();
            for (int P = 0; P < Scene.ListPicture.Count; ++P)
            {
                RacingTrainingLoadingPicture ScenePicture = Scene.ListPicture[P];
                RacingMenuArt.DrawFaces(g, ListPictureTexture[P], ScenePicture.Left, ScenePicture.Top, ScenePicture.Right, ScenePicture.Bottom, 0f);
            }

            foreach (RacingTrainingLoadingLabel SceneLabel in Scene.ListLabel)
            {
                DrawLabel(g, SceneLabel);
            }

            float RegularTextHeight = ButtonTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            if (IsRaceLoaded)
            {
                RacingMenuButtonText.Draw(g, Art, ContinueText, DicButtonNameByCommand, ContinueBox, RegularTextHeight, RacingMenuTextMaterial.Plain,
                    ContinuePulseCurve.GetValue(SceneTime % ContinuePulseLength), RacingMenuButtonText.Alignments.Centred);
            }
            else
            {
                Art.UseLoading();
                RacingMenuArt.DrawFaces(g, Art.sprLoadingRing, RingLeft, RingTop, RingLeft + RingSize, RingTop + RingSize, 0f);

                Art.UseText(RacingMenuTextMaterial.Plain);
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, LoadingText, new Vector2(RingLeft + RingSize, LoadingLabelTop), RegularTextHeight,
                    Color.White * LoadingPulseCurve.GetValue(SceneTime % LoadingPulseLength));
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawLabel(CustomSpriteBatch g, RacingTrainingLoadingLabel SceneLabel)
        {
            switch (SceneLabel.Style)
            {
                case RacingTrainingLoadingLabel.Styles.Heading:
                    Art.UseText(RacingMenuTextMaterial.Plain);
                    float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
                    RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, SceneLabel.Text, new Vector2(SceneLabel.Left, SceneLabel.Top), HeadingHeight, Color.White);
                    break;

                case RacingTrainingLoadingLabel.Styles.Body:
                    DrawButtonText(g, SceneLabel, (int)SceneLabel.Width, BodyTextScale);
                    break;

                case RacingTrainingLoadingLabel.Styles.Button:
                    DrawButtonText(g, SceneLabel, SingleLineWidth, ButtonTextScale);
                    break;

                case RacingTrainingLoadingLabel.Styles.Explanation:
                    DrawButtonText(g, SceneLabel, (int)SceneLabel.Width, ButtonTextScale);
                    break;
            }
        }

        private void DrawButtonText(CustomSpriteBatch g, RacingTrainingLoadingLabel SceneLabel, int BoxWidth, float TextScale)
        {
            Rectangle LabelBox = new Rectangle((int)SceneLabel.Left, (int)SceneLabel.Top, BoxWidth, 0);
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RacingMenuButtonText.Draw(g, Art, SceneLabel.Text, DicButtonNameByCommand, LabelBox, TextHeight, RacingMenuTextMaterial.Plain, 1f, RacingMenuButtonText.Alignments.TopLeft);
        }
    }
}
