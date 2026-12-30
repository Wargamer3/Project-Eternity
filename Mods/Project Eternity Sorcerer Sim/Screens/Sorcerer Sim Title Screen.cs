using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Continues a saved game or starts a new one with one of the starting sorcerers.
    /// </summary>
    public sealed class SorcererSimTitleScreen : GameScreen
    {
        private const string PieceModelFolder = "Content/Sorcerer Sim/Models";
        private enum Pages { SavedGames, NewGame }

        private const int RowHeight = 40;
        private const int FirstRowY = 160;

        private readonly List<string> ListRow;
        private List<string> ListSavedName;
        private List<string> ListStartingName;
        private Pages Page;
        private int RowIndex;
        private SpriteFont fntRow;

        // What a world needs, read while the player chooses a game.
        private WorldPreparation Preparation;

        public SorcererSimTitleScreen()
        {
            RequireDrawFocus = true;
            ListRow = new List<string>();
        }

        public override void Load()
        {
            fntRow = Content.Load<SpriteFont>("Fonts/Arial15");
            Preparation = new WorldPreparation(PieceModelFolder);
            CardResources.Prepare();
            OpenSavedGames();
        }

        private void OpenSavedGames()
        {
            Page = Pages.SavedGames;
            RowIndex = 0;
            ListSavedName = Sorcerer.GetSavedNames();
            ListRow.Clear();
            foreach (string SavedName in ListSavedName)
            {
                ListRow.Add("Continue   " + SavedName);
            }

            ListRow.Add("New game");
            ListRow.Add("Back to game list");
        }

        private void OpenNewGame()
        {
            Page = Pages.NewGame;
            RowIndex = 0;
            ListStartingName = StartingSorcerer.GetNames();
            ListRow.Clear();
            ListRow.AddRange(ListStartingName);
            ListRow.Add("Back");
        }

        public override void Update(GameTime gameTime)
        {
            if (InputHelper.InputUpPressed())
            {
                RowIndex--;
                if (RowIndex < 0)
                {
                    RowIndex = ListRow.Count - 1;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                RowIndex++;
                if (RowIndex >= ListRow.Count)
                {
                    RowIndex = 0;
                }
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                ChooseRow();
            }
            else if (InputHelper.InputCancelPressed())
            {
                InputHelper.ResetState();
                GoBack();
            }
        }

        private void ChooseRow()
        {
            switch (Page)
            {
                case Pages.SavedGames:
                    if (RowIndex < ListSavedName.Count)
                    {
                        PushScreen(new SorcererSimLoadScreen(this, ListSavedName[RowIndex], null, Preparation));
                    }
                    else if (RowIndex == ListSavedName.Count)
                    {
                        OpenNewGame();
                    }
                    else
                    {
                        GoBack();
                    }
                    break;

                case Pages.NewGame:
                    if (RowIndex < ListStartingName.Count)
                    {
                        StartingSorcerer Start = new StartingSorcerer(ListStartingName[RowIndex]);
                        PushScreen(new SorcererSimLoadScreen(this, Sorcerer.GetUnusedName(Start.Name), Start, Preparation));
                    }
                    else
                    {
                        GoBack();
                    }
                    break;
            }
        }

        private void GoBack()
        {
            if (Page == Pages.NewGame)
            {
                OpenSavedGames();
            }
            else
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height), new Color(24, 20, 34));

            string Title = "Sorcerer Sim";
            if (Page == Pages.NewGame)
            {
                Title = "Sorcerer Sim   /   Who are you?";
            }

            g.DrawString(fntRow, Title, new Vector2(60, 60), Color.White);
            for (int R = 0; R < ListRow.Count; R++)
            {
                Color RowColor = new Color(44, 38, 60);
                if (R == RowIndex)
                {
                    RowColor = new Color(104, 72, 136);
                }

                Rectangle RowBounds = new Rectangle(60, FirstRowY + R * RowHeight, 620, RowHeight - 6);
                g.Draw(sprPixel, RowBounds, RowColor);
                g.DrawString(fntRow, ListRow[R], new Vector2(RowBounds.X + 12, RowBounds.Y + 6), Color.White);
            }
        }
    }
}
