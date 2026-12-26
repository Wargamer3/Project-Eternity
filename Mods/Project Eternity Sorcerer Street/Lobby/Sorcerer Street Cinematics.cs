using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCinematics : GameScreen
    {
        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private readonly Player StoryPlayer;
        private string[] ArraySceneFile;
        private LobbyMenuList SceneList;

        public SorcererStreetCinematics(Player StoryPlayer)
        {
            this.StoryPlayer = StoryPlayer;
            RequireFocus = true;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            string SceneFolder = ContentPaths.GetReadPath("Content/Scenes/Sorcerer Street");
            ArraySceneFile = Array.Empty<string>();
            if (Directory.Exists(SceneFolder))
            {
                List<string> ListSceneFile = new List<string>(Directory.GetFiles(SceneFolder, "*.pes", SearchOption.TopDirectoryOnly));
                ListSceneFile.Sort(StringComparer.OrdinalIgnoreCase);
                ArraySceneFile = ListSceneFile.ToArray();
            }

            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            SceneList = new LobbyMenuList(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), fntOxanimumRegular);
            foreach (string SceneFile in ArraySceneFile)
            {
                SceneList.ListRow.Add(Path.GetFileNameWithoutExtension(SceneFile));
            }

            SceneList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            SceneList.Update(gameTime);

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (SceneList.CursorIndex < ArraySceneFile.Length)
                {
                    PushScreen(new SorcererStreetCinematicScreen(ArraySceneFile[SceneList.CursorIndex], StoryPlayer, true));
                }
                else
                {
                    RemoveScreen(this);
                }
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "CUTSCENE PREVIEW", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);

            SceneList.Draw(g);

            string SceneHelp = "Choose the cutscene to watch";
            if (ArraySceneFile.Length == 0)
            {
                SceneHelp = "No Sorcerer Street scenes found.";
            }

            g.DrawString(fntOxanimumRegular, SceneHelp, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Confirm", "Return", ColorText);
        }
    }

    public sealed class SorcererStreetCinematicScreen : GameScreen
    {
        private const string LoadingText = "Loading";

        private readonly string ScenePath;
        private readonly Player StoryPlayer;
        private readonly string StoryPlayerName;
        private readonly string StoryPlayerModelPath;
        private readonly string StoryPlayerPortraitAnimationPath;
        private readonly bool IsPreview;
        // Null for a scene that plays on its own stage.
        private readonly ICinematicWorld World;
        // The names of the answers given since the screen opened.
        private readonly List<string> ListGivenAnswerName;
        private readonly SceneButtonReader ButtonReader;
        private CinematicPlayback Playback;
        private SpriteFont SignalFont;
        private SpriteFont LoadingFont;
        private bool LoadingShown;
        private bool PreviousConfirmHeld;

        public string PendingSignal
        {
            get
            {
                if (Playback == null)
                {
                    return string.Empty;
                }

                return Playback.PendingSignal;
            }
        }

        // The last answer the player chose; null before the first one.
        public SceneAnswer ChosenAnswer
        {
            get
            {
                if (Playback == null)
                {
                    return null;
                }

                return Playback.ChosenAnswer;
            }
        }

        public event EventHandler SignalRequested;
        public event EventHandler AnswerChosen;
        public event EventHandler SceneEnded;

        public SorcererStreetCinematicScreen(string ScenePath, string StoryPlayerName = "", bool IsPreview = false)
        {
            this.ScenePath = ScenePath;
            this.StoryPlayerName = StoryPlayerName;
            StoryPlayerModelPath = string.Empty;
            StoryPlayerPortraitAnimationPath = string.Empty;
            this.IsPreview = IsPreview;
            ListGivenAnswerName = new List<string>();
            ButtonReader = new SceneButtonReader();
            RequireDrawFocus = true;
        }

        public SorcererStreetCinematicScreen(string ScenePath, Player StoryPlayer, bool IsPreview = false)
            : this(ScenePath, "", IsPreview)
        {
            this.StoryPlayer = StoryPlayer;
            if (StoryPlayer != null)
            {
                StoryPlayerName = StoryPlayer.Name;
                if (StoryPlayer.Inventory.Character != null)
                {
                    PlayerCharacter SelectedCharacter = StoryPlayer.Inventory.Character.Character;
                    StoryPlayerModelPath = SelectedCharacter.GltfPath;
                    StoryPlayerPortraitAnimationPath = SelectedCharacter.PortraitAnimationPath;
                }
            }
        }

        public SorcererStreetCinematicScreen(string ScenePath, Player StoryPlayer, ICinematicWorld World)
            : this(ScenePath, StoryPlayer)
        {
            this.World = World;
        }

        public override void Load()
        {
            LoadingFont = Content.Load<SpriteFont>("Fonts/Arial30");
            if (IsPreview)
            {
                SignalFont = Content.Load<SpriteFont>("Fonts/Arial30");
            }
        }

        /// <summary>
        /// Whether the scene plays in the world of the game instead of on its own stage.
        /// </summary>
        public bool IsFilmingWorld()
        {
            return World != null;
        }

        private void LoadPlayback()
        {
            CinematicScene Scene = new CinematicScene(ScenePath);
            Playback = new CinematicPlayback(Scene, GraphicsDevice, Content, StoryPlayerName, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath, World);
            Playback.SignalRequested += RequestSignal;
            Playback.AnswerChosen += TellChosenAnswer;
            PreviousConfirmHeld = InputHelper.InputConfirmHold();
            if (StoryPlayer != null)
            {
                Playback.ListStoryAnswer.AddRange(StoryPlayer.Inventory.ListStoryAnswer);
            }

            Playback.PlayFrom(0);
        }

        public override void Update(GameTime gameTime)
        {
            if (Playback == null)
            {
                if (LoadingShown)
                {
                    LoadPlayback();
                }

                return;
            }

            ButtonReader.Read(Playback);
            if (InputHelper.InputCancelPressed() && !Playback.HoldsButtons)
            {
                if (Playback.IsPlayingVideo)
                {
                    Playback.SkipVideo();
                }
                else if (!Playback.SkipToChoice())
                {
                    FinishScene();
                }

                return;
            }

            if (InputHelper.InputUpPressed())
            {
                Playback.MoveAnswerSelection(-1);
            }
            else if (InputHelper.InputDownPressed())
            {
                Playback.MoveAnswerSelection(1);
            }

            bool ConfirmHeld = InputHelper.InputConfirmHold();
            bool ConfirmPressed = ConfirmHeld && !PreviousConfirmHeld;
            PreviousConfirmHeld = ConfirmHeld;
            if (IsPreview && ConfirmPressed && !Playback.WaitingForConfirm && !string.IsNullOrEmpty(PendingSignal))
            {
                CompleteSignal(PendingSignal);
                return;
            }

            if (Playback.ChoosingAnswer && MouseHelper.InputLeftButtonPressed())
            {
                // A click gives the answer under the mouse, not the selected one.
                ConfirmPressed = false;
                Vector2 MousePosition = new Vector2(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
                int ClickedAnswer = Playback.GetAnswerAt(new Rectangle(0, 0, Constants.Width, Constants.Height), MousePosition);
                if (ClickedAnswer >= 0)
                {
                    Playback.ChooseAnswer(ClickedAnswer);
                }
            }

            Playback.Update(gameTime.ElapsedGameTime.TotalSeconds, ConfirmPressed, ConfirmHeld);
            if (Playback.Finished)
            {
                FinishScene();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Playback == null)
            {
                DrawLoading(g);
                return;
            }

            Playback.Draw(g, new Rectangle(0, 0, Constants.Width, Constants.Height));
            if (IsPreview && !Playback.WaitingForConfirm && !string.IsNullOrEmpty(PendingSignal))
            {
                g.DrawString(SignalFont, "Confirm to complete " + PendingSignal, new Vector2(22, 22), Color.Gold);
            }
        }

        private void DrawLoading(CustomSpriteBatch g)
        {
            LoadingShown = true;
            NextUpdateLoadsContent = true;
            g.GraphicsDevice.Clear(Color.Black);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), null, Color.Black, 0, Vector2.Zero, SpriteEffects.None, 0.01f);
            // The board is already loaded, only the scene is read.
            if (World != null)
            {
                return;
            }

            Vector2 TextSize = LoadingFont.MeasureString(LoadingText);
            g.DrawString(LoadingFont, LoadingText, new Vector2(Constants.Width - TextSize.X - 42, Constants.Height - TextSize.Y - 30), Color.White);
        }

        public void CompleteSignal(string SignalName)
        {
            if (Playback != null)
            {
                Playback.CompleteSignal(SignalName);
            }
        }

        private void RequestSignal(object sender, EventArgs e)
        {
            if (SignalRequested != null)
            {
                SignalRequested(this, e);
            }
        }

        private void TellChosenAnswer(object sender, EventArgs e)
        {
            if (StoryPlayer != null && !IsPreview)
            {
                ListGivenAnswerName.Add(Playback.ChosenAnswer.Name);
                StoryPlayer.RememberStoryAnswers(Playback.PlayingScene.GetAllAnswers(), ListGivenAnswerName);
            }

            if (AnswerChosen != null)
            {
                AnswerChosen(this, e);
            }
        }

        private void FinishScene()
        {
            RemoveScreen(this);
            if (SceneEnded != null)
            {
                SceneEnded(this, EventArgs.Empty);
            }
        }

        public override void Unload()
        {
            if (Playback != null)
            {
                Playback.SignalRequested -= RequestSignal;
                Playback.AnswerChosen -= TellChosenAnswer;
                Playback.Dispose();
            }
        }
    }
}
