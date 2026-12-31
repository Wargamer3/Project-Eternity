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
    /// The first screen of the game: the list of its scenes. Confirm plays the selected one, right opens the outfits, left opens what the scenes ask the game for, cancel leaves the game.
    /// </summary>
    public sealed class SceneMenuScreen : GameScreen
    {
        private const string ContentFolder = "Content/";
        // From the content folder, as the workbench names its scenes.
        private const string SceneFolder = "Scenes/Initial Reality XIII/";
        private const string SceneExtension = ".pes";
        private const string TitleText = "INITIAL REALITY XIII";
        private const string NoSceneText = "No scene in " + ContentFolder + SceneFolder;
        private const string OutfitText = "Right: outfits";
        private const string StoryText = "Left: story";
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
        private const int OutfitTop = 80;
        private const int OutfitLeft = 900;
        private const int StoryLeft = 680;

        private readonly List<string> ListSceneName;
        private readonly WorkbenchLink Link;
        // The scene the workbench edits; it is on screen while it is among those of the game.
        private EditedSceneScreen EditedScene;
        private SpriteFont TextFont;
        private int SelectedSceneIndex;
        private int FirstShownRowIndex;
        // Whether the characters have other outfits than those of the scenes.
        private bool HasOutfits;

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
            HasOutfits = new StageWardrobe(Content.RootDirectory).GetCharacterNames().Count > 0;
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
                PushScreen(new ScenePlayerScreen(GetScenePath(ListSceneName[SelectedSceneIndex])));
            }
            else if (InputHelper.InputLeftPressed())
            {
                InputHelper.ResetState();
                List<string> ListScenePath = new List<string>();
                foreach (string SceneName in ListSceneName)
                {
                    ListScenePath.Add(GetScenePath(SceneName));
                }

                PushScreen(new StoryMenuScreen(ListScenePath));
            }
            else if (HasOutfits && InputHelper.InputRightPressed())
            {
                InputHelper.ResetState();
                PushScreen(new OutfitMenuScreen());
            }
        }

        private static string GetScenePath(string SceneName)
        {
            return Path.Combine(ContentPaths.GetReadPath(ContentFolder + SceneFolder), SceneName + SceneExtension);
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
            if (HasOutfits)
            {
                DrawText(g, OutfitText, OutfitLeft, OutfitTop, Color.Gray);
            }

            DrawText(g, StoryText, StoryLeft, OutfitTop, Color.Gray);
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
            DrawText(g, RowText, TextLeft, RowTop, RowColor);
        }

        private void DrawText(CustomSpriteBatch g, string Text, int Left, int Top, Color TextColor)
        {
            float Ratio = Constants.Height / ReferenceHeight;
            g.DrawString(TextFont, Text, new Vector2(Left * Ratio, Top * Ratio), TextColor, 0, Vector2.Zero, Ratio, SpriteEffects.None, 0);
        }
    }
}
