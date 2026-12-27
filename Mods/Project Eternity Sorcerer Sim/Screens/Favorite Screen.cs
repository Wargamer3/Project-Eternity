using System;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Spends the points of a favorite creature, over the cards of its sorcerer. The card at the side is the one the next match is played with.
    /// </summary>
    public sealed class FavoriteScreen : GameScreen
    {
        public const Keys OpenKey = Keys.R;

        private static readonly Color BackgroundColor = new Color(24, 20, 34);
        private static readonly Color ButtonColor = new Color(140, 104, 176);
        private static readonly Color PointColor = new Color(255, 196, 60);
        private static readonly Color UnavailableColor = new Color(150, 150, 150);
        private static readonly Color UnavailableButtonColor = new Color(70, 62, 84);

        private const int NameRow = 0;
        private const int STRow = 1;
        private const int HPRow = 2;
        private const int FirstAbilityRow = 3;
        private const int MaximumNameLength = 20;

        // Measured on a screen 1080 pixels high.
        private const int TitleX = 48;
        private const int TitleY = 36;
        private const int PictureY = 112;
        private const int PictureWidth = 400;
        private const int PictureHeight = 500;
        private const int RowX = 492;
        private const int RowWidth = 640;
        private const int RowStep = 50;
        private const int RowHeight = 44;
        private const int ButtonSize = 36;
        private const int InfoX = 1170;
        private const int InfoY = 104;
        private const int HelpY = 790;
        private const int HelpHeight = 200;
        private const int HelpLineHeight = 34;
        private const int HintY = 1036;

        private readonly Sorcerer Trainer;
        private readonly CollectionCard TrainedCard;
        private readonly FavoriteTraining Training;
        // What the window of a card asks the price of a card to. Nothing changes the prices outside of a match.
        private readonly Player PriceReader;
        private readonly TextWrapCache HelpWrap;
        private readonly float Ratio;
        private int RowIndex;
        // Null when the name is not being changed.
        private TextInput NameInput;
        // The key that started it is still down, and it would be read as a letter of the name.
        private bool IsNameKeyDown;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndAdd;
        private FMODSound sndRemove;
        private FMODSound sndDeny;

        public FavoriteScreen(Sorcerer Trainer, CollectionCard TrainedCard)
        {
            RequireDrawFocus = true;
            this.Trainer = Trainer;
            this.TrainedCard = TrainedCard;
            Training = new FavoriteTraining(TrainedCard.Favorite);
            PriceReader = new Player(string.Empty, Trainer.Name, false);
            HelpWrap = new TextWrapCache();
            RowIndex = STRow;
            Ratio = Constants.Height / 1080f;
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndAdd = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndRemove = new FMODSound(FMODSystem, "Content/SFX/Cancel.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndMove);
            SoundSystem.ReleaseSound(sndAdd);
            SoundSystem.ReleaseSound(sndRemove);
            SoundSystem.ReleaseSound(sndDeny);
        }

        private static int GetStartOverRow()
        {
            return FirstAbilityRow + FavoriteAbilities.ListAbility.Count;
        }

        private static bool IsAbilityRow(int Row)
        {
            return Row >= FirstAbilityRow && Row < GetStartOverRow();
        }

        private static FavoriteAbility GetAbility(int Row)
        {
            return FavoriteAbilities.ListAbility[Row - FirstAbilityRow];
        }

        public override void Update(GameTime gameTime)
        {
            if (NameInput != null)
            {
                UpdateName(gameTime);
                return;
            }

            int PointedRow = GetPointedRow();
            if (PointedRow >= 0 && PointedRow != RowIndex && MouseHelper.MouseMoved())
            {
                RowIndex = PointedRow;
                sndMove.Play();
            }

            bool IsRowClicked = PointedRow == RowIndex && MouseHelper.InputLeftButtonPressed();
            bool IsLessClicked = IsRowClicked && HasButtons(RowIndex) && GetLessBounds(RowIndex).Contains(MouseHelper.MouseStateCurrent.Position);
            if (InputHelper.InputUpPressed())
            {
                RowIndex = (RowIndex + GetStartOverRow()) % (GetStartOverRow() + 1);
                sndMove.Play();
            }
            else if (InputHelper.InputDownPressed())
            {
                RowIndex = (RowIndex + 1) % (GetStartOverRow() + 1);
                sndMove.Play();
            }
            else if (InputHelper.InputLeftPressed() || IsLessClicked || (PointedRow == RowIndex && MouseHelper.InputRightButtonPressed()))
            {
                TakeBack();
            }
            else if (InputHelper.InputRightPressed())
            {
                Spend();
            }
            else if (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || IsRowClicked)
            {
                Choose();
            }
            else if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape) || KeyboardHelper.KeyPressed(OpenKey))
            {
                Leave();
            }
        }

        private void Choose()
        {
            if (RowIndex == NameRow)
            {
                StartName();
            }
            else if (RowIndex == GetStartOverRow())
            {
                StartOver();
            }
            else if (IsAbilityRow(RowIndex) && Training.HasLearned(GetAbility(RowIndex)))
            {
                TakeBack();
            }
            else
            {
                Spend();
            }
        }

        private void Spend()
        {
            if (RowIndex == STRow && Training.CanAddST())
            {
                Training.AddST();
                sndAdd.Play();
            }
            else if (RowIndex == HPRow && Training.CanAddHP())
            {
                Training.AddHP();
                sndAdd.Play();
            }
            else if (IsAbilityRow(RowIndex) && Training.CanLearn(GetAbility(RowIndex)))
            {
                Training.Learn(GetAbility(RowIndex));
                sndAdd.Play();
            }
            else
            {
                sndDeny.Play();
            }
        }

        private void TakeBack()
        {
            if (RowIndex == STRow && Training.CanTakeSTBack())
            {
                Training.TakeSTBack();
                sndRemove.Play();
            }
            else if (RowIndex == HPRow && Training.CanTakeHPBack())
            {
                Training.TakeHPBack();
                sndRemove.Play();
            }
            else if (IsAbilityRow(RowIndex) && Training.HasLearned(GetAbility(RowIndex)))
            {
                Training.Forget(GetAbility(RowIndex));
                sndRemove.Play();
            }
            else
            {
                sndDeny.Play();
            }
        }

        private void StartOver()
        {
            if (Training.CanStartOver())
            {
                Training.StartOver();
                sndRemove.Play();
            }
            else
            {
                sndDeny.Play();
            }
        }

        private void StartName()
        {
            Rectangle NameBounds = GetRowBounds(NameRow);
            NameInput = new TextInput(fntText, sprPixel, sprPixel, new Vector2(NameBounds.X + GetLength(100), NameBounds.Y), new Vector2(NameBounds.Width - GetLength(120), NameBounds.Height), ConfirmName);
            NameInput.SetText(Training.Trainee.Name);
            NameInput.Select();
            IsNameKeyDown = true;
        }

        private void UpdateName(GameTime gameTime)
        {
            if (IsNameKeyDown)
            {
                IsNameKeyDown = KeyboardHelper.KeyPressed().Length > 0;
            }
            else if (KeyboardHelper.KeyPressed(Keys.Escape))
            {
                NameInput = null;
            }
            else
            {
                NameInput.Update(gameTime);
            }
        }

        private void ConfirmName(TextInput Sender, string TypedName)
        {
            string NewName = TypedName.Trim();
            if (NewName.Length == 0 || NewName.Length > MaximumNameLength)
            {
                sndDeny.Play();
                return;
            }

            Training.Rename(NewName);
            NameInput = null;
            sndAdd.Play();
        }

        private void Leave()
        {
            if (Training.HasChanges)
            {
                TrainedCard.Card = Training.Card;
                Trainer.KeepFavorite(Training.Trainee);
            }

            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            g.DrawString(fntTitle, Training.Trainee.Name, GetPoint(TitleX, TitleY), Color.White);
            g.DrawStringRightAligned(fntTitle, "Points to spend: " + Training.Trainee.GetFreePoints(), GetPoint(RowX + RowWidth, TitleY), PointColor);

            g.Draw(Training.Card.sprCard, new Rectangle(GetLength(TitleX), GetLength(PictureY), GetLength(PictureWidth), GetLength(PictureHeight)), Color.White);
            g.DrawString(fntText, "Age " + Training.Trainee.Age, GetPoint(TitleX, PictureY + PictureHeight + 20), Color.White);
            string PointText = "Points earned: " + Training.Trainee.EarnedPoints + "   Used: " + Training.Trainee.Growth.GetSpentPoints();
            g.DrawString(fntText, PointText, GetPoint(TitleX, PictureY + PictureHeight + 54), Color.LightGray);

            for (int R = 0; R <= GetStartOverRow(); R++)
            {
                DrawRow(g, R);
            }

            // The window of a card has its own place on the screen.
            float InfoOffsetX = InfoX * Ratio - Card.InfoWindowX * Constants.Height / 720f;
            float InfoOffsetY = InfoY * Ratio - Card.InfoWindowY * Constants.Height / 720f;
            Training.Card.DrawCardInfo(g, CardSymbols.Symbols, fntTitle, PriceReader, InfoOffsetX, InfoOffsetY);
            DrawHelp(g);
            DrawHints(g);
        }

        private void DrawRow(CustomSpriteBatch g, int Row)
        {
            Rectangle RowBounds = GetRowBounds(Row);
            Color RowColor = BookScreen.RowColor;
            if (Row == RowIndex)
            {
                RowColor = BookScreen.SelectionColor;
            }

            g.Draw(sprPixel, RowBounds, RowColor);
            if (Row == NameRow)
            {
                DrawNameRow(g);
            }
            else if (Row == STRow)
            {
                DrawStatRow(g, Row, "ST", Training.Card.CurrentST, Training.CanTakeSTBack(), Training.CanAddST());
            }
            else if (Row == HPRow)
            {
                DrawStatRow(g, Row, "HP", Training.Card.MaxHP, Training.CanTakeHPBack(), Training.CanAddHP());
            }
            else if (Row == GetStartOverRow())
            {
                g.DrawString(fntText, "Take every point back", GetTextPosition(RowBounds, 16), Color.White);
            }
            else
            {
                DrawAbilityRow(g, RowBounds, GetAbility(Row));
            }
        }

        private void DrawNameRow(CustomSpriteBatch g)
        {
            Rectangle RowBounds = GetRowBounds(NameRow);
            g.DrawString(fntText, "Name", GetTextPosition(RowBounds, 16), Color.LightGray);
            if (NameInput != null)
            {
                NameInput.Draw(g);
            }
            else
            {
                g.DrawString(fntText, Training.Trainee.Name, GetTextPosition(RowBounds, 100), Color.White);
            }
        }

        private void DrawStatRow(CustomSpriteBatch g, int Row, string StatName, int StatValue, bool CanTakeBack, bool CanAdd)
        {
            Rectangle RowBounds = GetRowBounds(Row);
            g.DrawString(fntText, StatName, GetTextPosition(RowBounds, 16), Color.LightGray);
            g.DrawString(fntText, StatValue.ToString(), GetTextPosition(RowBounds, 100), Color.White);
            DrawButton(g, GetLessBounds(Row), "-", CanTakeBack);
            DrawButton(g, GetMoreBounds(Row), "+", CanAdd);
        }

        private void DrawButton(CustomSpriteBatch g, Rectangle ButtonBounds, string ButtonText, bool IsAvailable)
        {
            Color FaceColor = ButtonColor;
            Color TextColor = Color.White;
            if (!IsAvailable)
            {
                FaceColor = UnavailableButtonColor;
                TextColor = UnavailableColor;
            }

            g.Draw(sprPixel, ButtonBounds, FaceColor);
            g.DrawStringCentered(fntText, ButtonText, new Vector2(ButtonBounds.Center.X, ButtonBounds.Center.Y), TextColor);
        }

        private void DrawAbilityRow(CustomSpriteBatch g, Rectangle RowBounds, FavoriteAbility OfferedAbility)
        {
            Color TextColor = UnavailableColor;
            string PriceText = OfferedAbility.PointCost + " points";
            if (Training.HasLearned(OfferedAbility))
            {
                TextColor = PointColor;
                PriceText = "Learned";
            }
            else if (Training.HasByNature(OfferedAbility))
            {
                PriceText = "Already has it";
            }
            else if (Training.CanLearn(OfferedAbility))
            {
                TextColor = Color.White;
            }

            g.DrawString(fntText, OfferedAbility.Name, GetTextPosition(RowBounds, 16), TextColor);
            Vector2 PricePosition = GetTextPosition(RowBounds, RowWidth - 16);
            g.DrawStringRightAligned(fntText, PriceText, PricePosition, TextColor);
        }

        private void DrawHelp(CustomSpriteBatch g)
        {
            int HelpWidth = Card.InfoWindowWidth * Constants.Height / 720;
            MenuHelper.DrawNamedBox(g, "Information", GetPoint(InfoX, HelpY), HelpWidth, GetLength(HelpHeight));
            int LineY = HelpY + 26;
            foreach (string HelpLine in HelpWrap.WrapToWidth(fntText, GetHelp(), HelpWidth - GetLength(80)))
            {
                g.DrawString(fntText, HelpLine, GetPoint(InfoX + 40, LineY), SorcererStreetMap.TextColor);
                LineY += HelpLineHeight;
            }
        }

        private string GetHelp()
        {
            if (RowIndex == NameRow)
            {
                return "The name written on its card. It can have " + MaximumNameLength + " letters.";
            }

            if (RowIndex == STRow)
            {
                return "1 point gives ST+" + FavoriteGrowth.StatStep + ", up to " + FavoriteGrowth.HighestStat + ". The card costs " + FavoriteGrowth.GoldPerSTStep + "G more."
                    + GetWorldHelp("deals " + FavoriteGrowth.WorldDamagePerSTStep + " more damage");
            }

            if (RowIndex == HPRow)
            {
                return "1 point gives HP+" + FavoriteGrowth.StatStep + ", up to " + FavoriteGrowth.HighestStat + ". The card costs " + FavoriteGrowth.GoldPerHPStep + "G more."
                    + GetWorldHelp("has " + FavoriteGrowth.WorldHPPerHPStep + " more Hit Points");
            }

            if (RowIndex == GetStartOverRow())
            {
                return "The creature is as it was when it was captured, with all its points to spend again. It keeps its name and its age.";
            }

            FavoriteAbility PointedAbility = GetAbility(RowIndex);
            string AbilityHelp = PointedAbility.Help + " The card costs " + PointedAbility.GoldCost + "G more.\n";
            if (Training.HasLearned(PointedAbility))
            {
                return AbilityHelp + "Learned for " + PointedAbility.PointCost + " points.";
            }

            if (Training.HasByNature(PointedAbility))
            {
                return AbilityHelp + "Every " + Training.GetKindName() + " has this ability.";
            }

            if (Training.Trainee.Growth.ListAbility.Count == FavoriteGrowth.MaximumAbilityCount)
            {
                return AbilityHelp + "It already learned " + FavoriteGrowth.MaximumAbilityCount + " abilities, the most it can.";
            }

            return AbilityHelp + "It takes " + PointedAbility.PointCost + " points.";
        }

        private string GetWorldHelp(string WorldGain)
        {
            if (!Training.Trainee.CanWalk())
            {
                return string.Empty;
            }

            return "\nIn the fights of the world, it " + WorldGain + ".";
        }

        private void DrawHints(CustomSpriteBatch g)
        {
            string Hints = "Click or Enter: spend      Left or right click: take back      Escape: keep it and go back to the cards";
            if (NameInput != null)
            {
                Hints = "Enter: keep this name      Escape: keep the old one";
            }

            g.DrawString(fntText, Hints, GetPoint(TitleX, HintY), Color.LightGray);
        }

        private static bool HasButtons(int Row)
        {
            return Row == STRow || Row == HPRow;
        }

        // The row under the mouse, or -1.
        private int GetPointedRow()
        {
            for (int R = 0; R <= GetStartOverRow(); R++)
            {
                if (GetRowBounds(R).Contains(MouseHelper.MouseStateCurrent.Position))
                {
                    return R;
                }
            }

            return -1;
        }

        private Rectangle GetRowBounds(int Row)
        {
            return new Rectangle(GetLength(RowX), GetLength(PictureY + Row * RowStep), GetLength(RowWidth), GetLength(RowHeight));
        }

        private Rectangle GetLessBounds(int Row)
        {
            Rectangle MoreBounds = GetMoreBounds(Row);
            MoreBounds.X -= GetLength(ButtonSize + 10);
            return MoreBounds;
        }

        private Rectangle GetMoreBounds(int Row)
        {
            Rectangle RowBounds = GetRowBounds(Row);
            int Size = GetLength(ButtonSize);
            return new Rectangle(RowBounds.Right - Size - GetLength(10), RowBounds.Center.Y - Size / 2, Size, Size);
        }

        private Vector2 GetTextPosition(Rectangle RowBounds, int TextX)
        {
            return new Vector2(RowBounds.X + GetLength(TextX), RowBounds.Y + (RowBounds.Height - fntText.LineSpacing) / 2);
        }

        private int GetLength(int Length)
        {
            return Convert.ToInt32(Length * Ratio);
        }

        private Vector2 GetPoint(int X, int Y)
        {
            return new Vector2(GetLength(X), GetLength(Y));
        }
    }
}
