using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The first screen of the game: the list of its scenes. Confirm plays the selected one, cancel leaves the game.
    /// </summary>
    public sealed class SceneMenuScreen : GameScreen
    {
        private const string ContentFolder = "Content/";
        // From the content folder, as the workbench names its scenes.
        private const string SceneFolder = "Scenes/Initial Reality XIII/";
        private const string SceneExtension = ".pes";
        private const string TitleText = "INITIAL REALITY XIII";
        private const string NoSceneText = "No scene in " + ContentFolder + SceneFolder;
        private const string LinkTakenText = "Another open game already answers the scene editor.";
        private const string OtherSceneText = "This game only shows the scenes of " + ContentFolder + SceneFolder;
        private const string PlayingSceneText = "Another scene is playing. Go back to the list of scenes in the game.";
        private const float ReferenceHeight = 720f;
        private const int TextLeft = 120;
        private const int TitleTop = 80;
        private const int FirstRowTop = 180;
        private const int RowHeight = 44;
        private const int ShownRowCount = 11;
        private const int LinkTop = 670;

        private readonly List<string> ListSceneName;
        private readonly WorkbenchLink Link;
        // The scene the workbench edits; it is on screen while it is among those of the game.
        private EditedSceneScreen EditedScene;
        private SpriteFont TextFont;
        private int SelectedSceneIndex;
        private int FirstShownRowIndex;

        public SceneMenuScreen()
            : base()
        {
            ListSceneName = new List<string>();
            Link = new WorkbenchLink();
            SelectedSceneIndex = 0;
            FirstShownRowIndex = 0;
            // The workbench is answered whatever is on screen.
            RequireFocus = false;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            TextFont = Content.Load<SpriteFont>("Initial Reality XIII/Fonts/Subtitle");
            Link.Open();
            string ReadFolder = ContentPaths.GetReadPath(ContentFolder + SceneFolder);
            if (!Directory.Exists(ReadFolder))
            {
                return;
            }

            foreach (string ScenePath in Directory.GetFiles(ReadFolder, "*" + SceneExtension, SearchOption.AllDirectories))
            {
                ListSceneName.Add(Path.ChangeExtension(Path.GetRelativePath(ReadFolder, ScenePath), null));
            }

            ListSceneName.Sort(StringComparer.OrdinalIgnoreCase);
        }

        public override void Update(GameTime gameTime)
        {
            Link.ReceiveRequest();
            if (Link.IsWaiting)
            {
                ReceiveEditedScene();
            }

            if (!IsOnTop)
            {
                return;
            }

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
                return;
            }

            if (ListSceneName.Count == 0)
            {
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                SelectScene((SelectedSceneIndex + ListSceneName.Count - 1) % ListSceneName.Count);
            }
            else if (InputHelper.InputDownPressed())
            {
                SelectScene((SelectedSceneIndex + 1) % ListSceneName.Count);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                string ScenePath = Path.Combine(ContentPaths.GetReadPath(ContentFolder + SceneFolder), ListSceneName[SelectedSceneIndex] + SceneExtension);
                PushScreen(new ScenePlayerScreen(ScenePath));
            }
        }

        // The screen of the edited scene answers by itself once it is open.
        private void ReceiveEditedScene()
        {
            if (!Link.AskedView.ScenePath.StartsWith(SceneFolder, StringComparison.OrdinalIgnoreCase))
            {
                Link.Answer(SceneViewAnswer.States.Refused, OtherSceneText);
            }
            else if (!ListGameScreen.Contains(EditedScene))
            {
                if (IsOnTop)
                {
                    EditedScene = new EditedSceneScreen(Link);
                    PushScreen(EditedScene);
                    IsOnTop = false;
                }
                else
                {
                    Link.Answer(SceneViewAnswer.States.Refused, PlayingSceneText);
                }
            }
        }

        private void SelectScene(int SceneIndex)
        {
            SelectedSceneIndex = SceneIndex;
            FirstShownRowIndex = MathHelper.Clamp(FirstShownRowIndex, SelectedSceneIndex - ShownRowCount + 1, SelectedSceneIndex);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(Color.Black);
            DrawRow(g, TitleText, TitleTop, Color.White);
            if (!Link.IsOpen)
            {
                DrawRow(g, LinkTakenText, LinkTop, Color.Gray);
            }

            if (ListSceneName.Count == 0)
            {
                DrawRow(g, NoSceneText, FirstRowTop, Color.Gray);
                return;
            }

            int RowTop = FirstRowTop;
            int LastShownRowIndex = Math.Min(FirstShownRowIndex + ShownRowCount, ListSceneName.Count) - 1;
            for (int S = FirstShownRowIndex; S <= LastShownRowIndex; S++)
            {
                Color RowColor = Color.Gray;
                if (S == SelectedSceneIndex)
                {
                    RowColor = Color.White;
                }

                DrawRow(g, ListSceneName[S], RowTop, RowColor);
                RowTop += RowHeight;
            }
        }

        public override void Unload()
        {
            Link.Close();
        }

        private void DrawRow(CustomSpriteBatch g, string RowText, int RowTop, Color RowColor)
        {
            float Ratio = Constants.Height / ReferenceHeight;
            g.DrawString(TextFont, RowText, new Vector2(TextLeft * Ratio, RowTop * Ratio), RowColor, 0, Vector2.Zero, Ratio, SpriteEffects.None, 0);
        }
    }
}
