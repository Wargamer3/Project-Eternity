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
        private readonly Player StoryPlayer;
        private string[] ArraySceneFile;
        private SpriteFont SceneListFont;
        private int SelectedSceneIndex;

        public SorcererStreetCinematics(Player StoryPlayer)
        {
            this.StoryPlayer = StoryPlayer;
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

            SceneListFont = Content.Load<SpriteFont>("Fonts/Arial30");
        }

        public override void Update(GameTime GameTime)
        {
            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
            else if (ArraySceneFile.Length != 0)
            {
                if (InputHelper.InputUpPressed())
                {
                    SelectedSceneIndex = (SelectedSceneIndex + ArraySceneFile.Length - 1) % ArraySceneFile.Length;
                }
                else if (InputHelper.InputDownPressed())
                {
                    SelectedSceneIndex = (SelectedSceneIndex + 1) % ArraySceneFile.Length;
                }
                else if (InputHelper.InputConfirmPressed())
                {
                    PushScreen(new SorcererStreetCinematicScreen(ArraySceneFile[SelectedSceneIndex], StoryPlayer, true));
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int LineHeight = SceneListFont.LineSpacing + 10;
            int VisibleScenes = Math.Max(1, (Constants.Height - 100) / LineHeight);
            int FirstScene = Math.Max(0, SelectedSceneIndex - VisibleScenes + 1);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), null, new Color(22, 30, 39), 0, Vector2.Zero, SpriteEffects.None, 1);
            g.DrawString(SceneListFont, "Cutscene Preview", new Vector2(42, 25), Color.White);
            if (ArraySceneFile.Length == 0)
            {
                g.DrawString(SceneListFont, "No Sorcerer Street scenes found.", new Vector2(42, 88), Color.White);
            }

            for (int S = FirstScene; S < Math.Min(ArraySceneFile.Length, FirstScene + VisibleScenes); S++)
            {
                Color TextColor = Color.White;
                if (S == SelectedSceneIndex)
                {
                    TextColor = Color.Gold;
                }

                g.DrawString(SceneListFont, Path.GetFileNameWithoutExtension(ArraySceneFile[S]), new Vector2(42, 88 + (S - FirstScene) * LineHeight), TextColor);
            }
        }
    }

    public sealed class SorcererStreetCinematicScreen : GameScreen
    {
        private const string LoadingText = "Loading";

        private readonly string ScenePath;
        private readonly string StoryPlayerName;
        private readonly string StoryPlayerModelPath;
        private readonly string StoryPlayerPortraitAnimationPath;
        private readonly bool PreviewSignals;
        private CinematicPlayback Playback;
        private SpriteFont SignalFont;
        private SpriteFont LoadingFont;
        // The screen shows Loading for a frame, then loads every scene it plays before the first frame of the cinematic.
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
        public event EventHandler SignalRequested;
        public event EventHandler SceneEnded;

        public SorcererStreetCinematicScreen(string ScenePath, string StoryPlayerName = "", bool PreviewSignals = false)
        {
            this.ScenePath = ScenePath;
            this.StoryPlayerName = StoryPlayerName;
            StoryPlayerModelPath = string.Empty;
            StoryPlayerPortraitAnimationPath = string.Empty;
            this.PreviewSignals = PreviewSignals;
            RequireDrawFocus = true;
        }

        public SorcererStreetCinematicScreen(string ScenePath, Player StoryPlayer, bool PreviewSignals = false)
            : this(ScenePath, "", PreviewSignals)
        {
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

        public override void Load()
        {
            LoadingFont = Content.Load<SpriteFont>("Fonts/Arial30");
            if (PreviewSignals)
            {
                SignalFont = Content.Load<SpriteFont>("Fonts/Arial30");
            }
        }

        private void LoadPlayback()
        {
            CinematicScene Scene = new CinematicScene(ScenePath);
            Playback = new CinematicPlayback(Scene, GraphicsDevice, Content, StoryPlayerName, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath);
            Playback.SignalRequested += RequestSignal;
            PreviousConfirmHeld = InputHelper.InputConfirmHold();
            Playback.PlayFrom(0);
        }

        public override void Update(GameTime GameTime)
        {
            if (Playback == null)
            {
                if (LoadingShown)
                {
                    LoadPlayback();
                }

                return;
            }

            if (InputHelper.InputCancelPressed())
            {
                // Cancel skips the video that is playing; without one it ends the scene.
                if (Playback.IsPlayingVideo)
                {
                    Playback.SkipVideo();
                }
                else
                {
                    FinishScene();
                }

                return;
            }

            bool ConfirmHeld = InputHelper.InputConfirmHold();
            bool ConfirmPressed = ConfirmHeld && !PreviousConfirmHeld;
            PreviousConfirmHeld = ConfirmHeld;
            if (PreviewSignals && ConfirmPressed && !Playback.WaitingForConfirm && !string.IsNullOrEmpty(PendingSignal))
            {
                CompleteSignal(PendingSignal);
                return;
            }

            Playback.Update(GameTime.ElapsedGameTime.TotalSeconds, ConfirmPressed, ConfirmHeld);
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
            if (PreviewSignals && !Playback.WaitingForConfirm && !string.IsNullOrEmpty(PendingSignal))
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
                Playback.Dispose();
            }
        }
    }
}
