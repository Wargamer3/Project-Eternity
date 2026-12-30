using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Where the player chooses what each character wears in all the scenes. Up and down go from one character to the other, left and right change their outfit, cancel goes back.
    /// </summary>
    public sealed class OutfitMenuScreen : GameScreen
    {
        private const string TitleText = "OUTFITS";
        private const string SceneOutfitText = "As in the scene";
        private const string HelpText = "Left / Right: another outfit";
        private const float ReferenceHeight = 720f;
        private const int TextLeft = 120;
        private const int OutfitLeft = 420;
        private const int TitleTop = 80;
        private const int FirstRowTop = 180;
        private const int RowHeight = 44;
        private const int HelpTop = 670;

        private StageWardrobe Wardrobe;
        private List<string> ListCharacterName;
        // The outfits of each character; the first one is the outfit of the scenes, without a name.
        private readonly List<List<string>> ListOutfitName;
        private SpriteFont TextFont;
        private int SelectedCharacterIndex;

        public OutfitMenuScreen()
            : base()
        {
            ListOutfitName = new List<List<string>>();
            SelectedCharacterIndex = 0;
            RequireFocus = true;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            TextFont = Content.Load<SpriteFont>("Initial Reality XIII/Fonts/Subtitle");
            Wardrobe = new StageWardrobe(Content.RootDirectory);
            ListCharacterName = Wardrobe.GetCharacterNames();
            foreach (string CharacterName in ListCharacterName)
            {
                List<string> ListName = Wardrobe.GetOutfitNames(CharacterName);
                ListName.Insert(0, string.Empty);
                ListOutfitName.Add(ListName);
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (InputHelper.InputCancelPressed() || InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                RemoveScreen(this);
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                SelectedCharacterIndex = (SelectedCharacterIndex + ListCharacterName.Count - 1) % ListCharacterName.Count;
            }
            else if (InputHelper.InputDownPressed())
            {
                SelectedCharacterIndex = (SelectedCharacterIndex + 1) % ListCharacterName.Count;
            }
            else if (InputHelper.InputLeftPressed())
            {
                ChangeOutfit(-1);
            }
            else if (InputHelper.InputRightPressed())
            {
                ChangeOutfit(1);
            }
        }

        private void ChangeOutfit(int Step)
        {
            string CharacterName = ListCharacterName[SelectedCharacterIndex];
            List<string> ListName = ListOutfitName[SelectedCharacterIndex];
            // An outfit whose file is gone counts as the one of the scenes.
            int OutfitIndex = MathHelper.Max(0, ListName.IndexOf(Wardrobe.GetWornOutfit(CharacterName)));
            Wardrobe.Wear(CharacterName, ListName[(OutfitIndex + Step + ListName.Count) % ListName.Count]);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(Color.Black);
            DrawText(g, TitleText, TextLeft, TitleTop, Color.White);
            DrawText(g, HelpText, TextLeft, HelpTop, Color.Gray);
            for (int C = 0; C < ListCharacterName.Count; C++)
            {
                Color RowColor = Color.Gray;
                if (C == SelectedCharacterIndex)
                {
                    RowColor = Color.White;
                }

                string OutfitName = Wardrobe.GetWornOutfit(ListCharacterName[C]);
                if (!ListOutfitName[C].Contains(OutfitName) || OutfitName.Length == 0)
                {
                    OutfitName = SceneOutfitText;
                }

                int RowTop = FirstRowTop + C * RowHeight;
                DrawText(g, ListCharacterName[C], TextLeft, RowTop, RowColor);
                DrawText(g, OutfitName, OutfitLeft, RowTop, RowColor);
            }
        }

        private void DrawText(CustomSpriteBatch g, string Text, int Left, int Top, Color TextColor)
        {
            float Ratio = Constants.Height / ReferenceHeight;
            g.DrawString(TextFont, Text, new Vector2(Left * Ratio, Top * Ratio), TextColor, 0, Vector2.Zero, Ratio, SpriteEffects.None, 0);
        }
    }
}
