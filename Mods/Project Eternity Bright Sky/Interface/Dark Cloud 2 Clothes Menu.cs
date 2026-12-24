using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The clothes a new game starts with (CMenuCostumeSel): the hat, the clothes and the shoes of Max, then of Monica once a save has finished the seventh
    /// chapter, which also brings the clothes that save has found.
    /// </summary>
    public class DarkCloud2ClothesMenu
    {
        /// <summary>
        /// Dressed asks for the character in the clothes now chosen.
        /// </summary>
        public enum MenuResults { None, Dressed, Started, Closed }

        private enum Steps { Notice, Rows, Ask, StartFade, CloseFade }

        /// <summary>
        /// CostumeAttr of MenuCostumeInit: the clothes every game can start with.
        /// </summary>
        private static readonly int[] ArrayFirstItem = { 111, 112, 114, 117, 118, 119, 124, 127, 129, 133, 258, 259, 260, 263, 266 };

        private static readonly CostumePiece.Kinds[] ArrayRowKind = { CostumePiece.Kinds.Head, CostumePiece.Kinds.Clothes, CostumePiece.Kinds.Feet };
        private const int RowCount = 3;
        private const int LineConfirm = 3;
        private const int LineNoChange = 4;

        private const int MessageConfirmMax = 4600;
        private const int MessageSelectMax = 4601;
        private const int MessageConfirmMonica = 4603;
        private const int MessageSelectMonica = 4604;
        private const int MessageNoChange = 4605;
        private const string HelpText = "Q/E: Turn  Page Up/Down: Zoom";

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        private const int FadeFrames = 40;
        private const float TileSpeed = 0.5f;
        private const int TileShade = 108;
        private const int FullAlpha = 128;
        private const int ShadowAlpha = 0x30;
        private const int ShadowOffset = 4;
        private const int LitShade = 0xA4;

        private const int TitlePlace = 24;
        private const int RowTop = 0x50;
        private const int RowDrop = 0x42;
        private const int LabelLeft = 46;
        private const int LineLeft = 70;
        private const int LineDrop = 0x1E;
        private const int NameLeft = 0x4E;
        private const int NameTop = 0x72;
        private const int ArrowDrop = 3;
        private const int LeftArrowLeft = 55;
        private const int RightArrowLeft = 249;
        private const float ArrowReach = 6f;
        private const float ArrowStep = 0.07853982f;
        private const int ConfirmLeft = 112;
        private const int ConfirmTop = 288;
        private const int NoChangeLeft = 74;
        private const int NoChangeTop = 328;
        private const int HandRowTop = 0x6E;
        private const int HandConfirmLeft = 70;
        private const int HandNoChangeLeft = 32;
        private const float HandRate = 4f;
        private const float HandSnap = 0.5f;
        private const int HelpLeft = 40;
        private const int HelpTop = 376;
        private const int HelpInset = 4;
        private const int HelpRise = 8;
        private const int HelpHeight = 32;
        private static readonly Rectangle TitleSource = new Rectangle(0, 234, 200, 22);
        private static readonly Rectangle TileSource = new Rectangle(256, 0, 256, 256);
        private static readonly Rectangle LineSource = new Rectangle(0, 0, 176, 32);
        private static readonly Rectangle LabelSource = new Rectangle(0, 182, 56, 26);
        private static readonly Rectangle ConfirmSource = new Rectangle(0, 208, 120, 26);
        private static readonly Rectangle NoChangeSource = new Rectangle(0, 156, 170, 26);
        private static readonly Rectangle LeftArrowSource = new Rectangle(0, 32, 16, 22);
        private static readonly Rectangle RightArrowSource = new Rectangle(16, 32, 16, 22);

        /// <summary>
        /// The menu's own camera and its projection of 800 over the menus' frame.
        /// </summary>
        private const float MenuProjection = 800f;
        private static readonly Vector3 CameraPosition = new Vector3(0f, 3f, 100f);
        private static readonly Vector3 StandPosition = new Vector3(15f, -14f, 4f);
        private const float StartTurn = 0.1f;
        private const float TurnSpeed = 0.05f;
        private const float ZoomSpeed = 0.9f;
        private const float ZoomShift = 0.1f;
        private const float NearestZ = 21f;
        private const string StandMotion = "立ち";

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly ActionCommandWindow Question;
        private readonly Texture2D Sheet;
        public readonly List<int> ListSound;

        /// <summary>
        /// The clothes to choose from, by row, and the place of the chosen one in each.
        /// </summary>
        private readonly List<int>[] ArrayRowItem;
        private readonly int[] ArraySelected;
        private readonly List<int> ListOpenItem;
        private StoryEventCharacter Character;
        private Steps Step;
        private bool IsMonicaIncluded;
        private int Line;
        private int FadeTime;
        private float TileShift;
        private float ArrowTurn;
        private Vector2 HandPlace;
        private int HandTime;
        private Vector3 Position;
        private float Turn;
        public bool IsOpen;

        /// <summary>
        /// Whose clothes are on the board.
        /// </summary>
        public int CharacterNumber;

        /// <summary>
        /// Monica starts in the clothes chosen here, and not in those of a princess.
        /// </summary>
        public bool IsMonicaDressed;

        public DarkCloud2ClothesMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, DarkCloud2ItemTable ItemTable,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            this.ItemTable = ItemTable;
            Question = new ActionCommandWindow(Interface, Window, ListLoadError);
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, BrightSky2Content.ClothesMenuSheetName),
                ListLoadError);
            ListSound = new List<int>();
            ArrayRowItem = new List<int>[RowCount];
            for (int R = 0; R < RowCount; ++R)
            {
                ArrayRowItem[R] = new List<int>();
            }

            ArraySelected = new int[RowCount];
            ListOpenItem = new List<int>();
            Character = null;
            Step = Steps.Notice;
            IsMonicaIncluded = false;
            Line = 0;
            FadeTime = 0;
            TileShift = 0f;
            ArrowTurn = 0f;
            HandPlace = Vector2.Zero;
            HandTime = 0;
            Position = StandPosition;
            Turn = StartTurn;
            IsOpen = false;
            CharacterNumber = ActionCharacter.CharacterMax;
            IsMonicaDressed = false;
        }

        /// <summary>
        /// ListFoundItem holds the clothes of the saves that finished the seventh chapter, HasLateSave whether there is one.
        /// </summary>
        public void Open(bool HasLateSave, List<int> ListFoundItem)
        {
            IsOpen = true;
            IsMonicaIncluded = HasLateSave;
            IsMonicaDressed = false;
            ListOpenItem.Clear();
            ListOpenItem.AddRange(ArrayFirstItem);
            foreach (int FoundItem in ListFoundItem)
            {
                if (!ListOpenItem.Contains(FoundItem))
                {
                    ListOpenItem.Add(FoundItem);
                }
            }

            ListOpenItem.Sort();
            Line = 0;
            FadeTime = 0;
            TileShift = 0f;
            ArrowTurn = 0f;
            HandTime = 0;
            HandPlace = GetHandGoal();
            Position = StandPosition;
            Turn = StartTurn;
            SetWearer(ActionCharacter.CharacterMax, CostumePiece.GetStartingItems(ActionCharacter.CharacterMax));
            OpenNotice(MessageSelectMax);
        }

        /// <summary>
        /// UpdateCostumeList: the rows of a character, each on what ArrayWornItem has of its kind.
        /// </summary>
        private void SetWearer(int NewCharacterNumber, int[] ArrayWornItem)
        {
            CharacterNumber = NewCharacterNumber;
            for (int R = 0; R < RowCount; ++R)
            {
                ArrayRowItem[R].Clear();
                foreach (int OpenItem in ListOpenItem)
                {
                    int ItemType = ItemTable.GetInfo(OpenItem).Type;
                    if (CostumePiece.GetOwner(ItemType) == CharacterNumber && CostumePiece.GetKind(ItemType) == ArrayRowKind[R])
                    {
                        ArrayRowItem[R].Add(OpenItem);
                    }
                }

                ArraySelected[R] = Math.Max(0, ArrayRowItem[R].IndexOf(ArrayWornItem[(int)ArrayRowKind[R]]));
            }
        }

        private void OpenNotice(int MessageNumber)
        {
            Step = Steps.Notice;
            Question.OpenNotice(Messages.GetText(MessageNumber));
        }

        /// <summary>
        /// Puts the chosen clothes in the ones a member wears.
        /// </summary>
        public void Wear(int[] ArrayWornItem)
        {
            for (int R = 0; R < RowCount; ++R)
            {
                ArrayWornItem[(int)ArrayRowKind[R]] = ArrayRowItem[R][ArraySelected[R]];
            }
        }

        public void SetCharacter(StoryEventCharacter NewCharacter)
        {
            Character = NewCharacter;
            if (Character != null)
            {
                Character.SetMotion(StandMotion, 0, StoryEventObject.OwnStep);
            }
        }

        public MenuResults Update(VillageMenuPad Pad, float TurnWay, float ZoomWay)
        {
            ListSound.Clear();
            ++HandTime;
            TileShift = (TileShift + TileSpeed) % TileSource.Width;
            ArrowTurn = (ArrowTurn + ArrowStep) % MathHelper.TwoPi;
            FadeTime = Math.Min(FadeFrames, FadeTime + 1);
            Vector2 HandGoal = GetHandGoal();
            HandPlace = new Vector2(Slide(HandPlace.X, HandGoal.X), Slide(HandPlace.Y, HandGoal.Y));
            switch (Step)
            {
                case Steps.Notice:
                    if (FadeTime >= FadeFrames && (Pad.IsConfirmPressed || Pad.IsCancelPressed))
                    {
                        ListSound.Add(SoundDecide);
                        Question.Close();
                        Step = Steps.Rows;
                    }
                    break;

                case Steps.Rows:
                    MoveCharacter(TurnWay, ZoomWay);
                    return UpdateRows(Pad);

                case Steps.Ask:
                    return UpdateQuestion(Pad);

                case Steps.StartFade:
                    if (FadeTime >= FadeFrames)
                    {
                        IsOpen = false;
                        return MenuResults.Started;
                    }
                    break;

                case Steps.CloseFade:
                    if (FadeTime >= FadeFrames)
                    {
                        IsOpen = false;
                        return MenuResults.Closed;
                    }
                    break;
            }

            return MenuResults.None;
        }

        private static float Slide(float Place, float Goal)
        {
            if (Math.Abs(Goal - Place) <= HandSnap)
            {
                return Goal;
            }

            return Place + (Goal - Place) / HandRate;
        }

        private Vector2 GetHandGoal()
        {
            if (Line == LineConfirm)
            {
                return new Vector2(HandConfirmLeft, ConfirmTop);
            }

            if (Line == LineNoChange)
            {
                return new Vector2(HandNoChangeLeft, NoChangeTop);
            }

            return new Vector2(0f, HandRowTop + Line * RowDrop);
        }

        private void MoveCharacter(float TurnWay, float ZoomWay)
        {
            Turn = MathHelper.WrapAngle(Turn + TurnSpeed * TurnWay);
            float NewZ = Position.Z + ZoomSpeed * ZoomWay;
            if (NewZ >= StandPosition.Z && NewZ <= NearestZ)
            {
                Position = new Vector3(Position.X - ZoomShift * ZoomWay, Position.Y, NewZ);
            }
        }

        private MenuResults UpdateRows(VillageMenuPad Pad)
        {
            int LineCount = LineConfirm + 1;
            if (CharacterNumber == ActionCharacter.CharacterMonica)
            {
                LineCount = LineNoChange + 1;
            }

            if (Pad.IsUpPressed)
            {
                Line = (Line + LineCount - 1) % LineCount;
                ArrowTurn = 0f;
                ListSound.Add(SoundCursor);
            }
            else if (Pad.IsDownPressed)
            {
                Line = (Line + 1) % LineCount;
                ArrowTurn = 0f;
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.CloseFade;
                FadeTime = 0;
                return MenuResults.None;
            }

            if (Pad.IsConfirmPressed && Line >= LineConfirm)
            {
                ListSound.Add(SoundDecide);
                Step = Steps.Ask;
                int MessageNumber = MessageConfirmMax;
                if (Line == LineNoChange)
                {
                    MessageNumber = MessageNoChange;
                }
                else if (CharacterNumber == ActionCharacter.CharacterMonica)
                {
                    MessageNumber = MessageConfirmMonica;
                }

                Question.OpenAsk(Messages.GetText(MessageNumber), 1);
                return MenuResults.None;
            }

            if (Line < RowCount && Pad.IsLeftPressed != Pad.IsRightPressed)
            {
                int Way = 1;
                if (Pad.IsLeftPressed)
                {
                    Way = -1;
                }

                int ItemCount = ArrayRowItem[Line].Count;
                ArraySelected[Line] = (ArraySelected[Line] + Way + ItemCount) % ItemCount;
                ListSound.Add(SoundCursor);
                return MenuResults.Dressed;
            }

            return MenuResults.None;
        }

        private MenuResults UpdateQuestion(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Answer = Question.Update(false, false, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed, Pad.IsCancelPressed);
            if (Answer == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }
            else if (Answer == ActionCommandWindow.WindowResults.No)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Rows;
            }
            else if (Answer == ActionCommandWindow.WindowResults.Yes)
            {
                ListSound.Add(SoundDecide);
                if (IsMonicaIncluded && CharacterNumber == ActionCharacter.CharacterMax)
                {
                    SetWearer(ActionCharacter.CharacterMonica, CostumePiece.GetPrincessItems());
                    OpenNotice(MessageSelectMonica);
                    return MenuResults.Dressed;
                }

                IsMonicaDressed = CharacterNumber == ActionCharacter.CharacterMonica && Line == LineConfirm;
                Step = Steps.StartFade;
                FadeTime = 0;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// A tick of the character's motion.
        /// </summary>
        public void StepCharacter(ActionSounds Sounds)
        {
            if (Character != null)
            {
                Character.Step(Sounds);
            }
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (Sheet != null)
            {
                DrawTiles(g);
                g.Draw(Sheet, new Rectangle(TitlePlace, TitlePlace, TitleSource.Width, TitleSource.Height), TitleSource, Color.White);
            }

            g.End();
            DrawCharacter(g.GraphicsDevice, gameTime, ModelEffect, Lighting);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (Sheet != null)
            {
                for (int R = 0; R < RowCount; ++R)
                {
                    DrawRow(g, R);
                }

                if (Step == Steps.Rows)
                {
                    DrawPiece(g, ConfirmSource, ConfirmLeft, ConfirmTop, GetLineColor(LineConfirm));
                    if (CharacterNumber == ActionCharacter.CharacterMonica)
                    {
                        DrawPiece(g, NoChangeSource, NoChangeLeft, NoChangeTop, GetLineColor(LineNoChange));
                    }
                }
            }

            if (Step == Steps.Rows)
            {
                Window.DrawSelectCursor(g, (int)HandPlace.X, (int)HandPlace.Y, HandTime, FullAlpha);
                int HelpWidth = Interface.Font.GetTextWidth(HelpText);
                Interface.FillBox(g, HelpLeft - HelpInset, HelpTop - HelpRise, HelpLeft + HelpWidth + HelpInset, HelpTop - HelpRise + HelpHeight, Color.Black * 0.5f);
                Interface.Font.DrawText(g, HelpText, HelpLeft, HelpTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            }

            g.End();
            Question.Draw(g);
            DrawFade(g);
        }

        private void DrawTiles(CustomSpriteBatch g)
        {
            Color TileColor = BrightSkyInterface.GetColor(TileShade, TileShade, TileShade, FullAlpha);
            for (int Y = (int)TileShift - TileSource.Height; Y < BrightSky2Interface.MenuHeight; Y += TileSource.Height)
            {
                for (int X = (int)TileShift - TileSource.Width; X < BrightSky2Interface.ScreenWidth; X += TileSource.Width)
                {
                    g.Draw(Sheet, new Rectangle(X, Y, TileSource.Width, TileSource.Height), TileSource, TileColor);
                }
            }
        }

        private void DrawCharacter(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting)
        {
            if (Character == null)
            {
                return;
            }

            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            Matrix View = Matrix.CreateLookAt(CameraPosition, Vector3.Zero, Vector3.Up);
            Matrix Projection = Matrix.CreatePerspective(BrightSky2Interface.ModelFrameWidth / MenuProjection, BrightSky2Interface.ModelFrameHeight / MenuProjection, 1f, 1000f);
            Character.SetLight(false, new Vector3(CharacterModel.FullIntensity));
            Character.SetPosition(Position);
            Character.SetRotation(new Vector3(0f, Turn, 0f));
            Character.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
        }

        private Color GetLineColor(int DrawnLine)
        {
            if (DrawnLine == Line)
            {
                return BrightSkyInterface.GetColor(LitShade, LitShade, LitShade, FullAlpha);
            }

            return Color.White;
        }

        private void DrawPiece(CustomSpriteBatch g, Rectangle Source, int Left, int Top, Color PieceColor)
        {
            g.Draw(Sheet, new Rectangle(Left + ShadowOffset, Top + ShadowOffset, Source.Width, Source.Height), Source, BrightSkyInterface.GetColor(0, 0, 0, ShadowAlpha));
            g.Draw(Sheet, new Rectangle(Left, Top, Source.Width, Source.Height), Source, PieceColor);
        }

        private void DrawRow(CustomSpriteBatch g, int Row)
        {
            int Top = RowTop + Row * RowDrop;
            int Wave = 0;
            if (Row == Line)
            {
                Wave = (int)Math.Abs(ArrowReach * Math.Sin(ArrowTurn));
            }

            Rectangle RowLabelSource = LabelSource;
            RowLabelSource.X += Row * LabelSource.Width;
            Color RowColor = GetLineColor(Row);
            DrawPiece(g, RowLabelSource, LabelLeft, Top, RowColor);
            DrawPiece(g, LineSource, LineLeft, Top + LineDrop, RowColor);
            DrawPiece(g, LeftArrowSource, LeftArrowLeft - Wave, Top + LineDrop + ArrowDrop, RowColor);
            DrawPiece(g, RightArrowSource, RightArrowLeft + Wave, Top + LineDrop + ArrowDrop, RowColor);
            string ItemName = ItemTable.GetInfo(ArrayRowItem[Row][ArraySelected[Row]]).Name;
            Interface.Font.DrawText(g, ItemName, NameLeft, NameTop + Row * RowDrop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        private void DrawFade(CustomSpriteBatch g)
        {
            float Darkness = 1f - FadeTime / (float)FadeFrames;
            if (Step == Steps.StartFade || Step == Steps.CloseFade)
            {
                Darkness = 1f - Darkness;
            }
            else if (Step != Steps.Notice)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Darkness);
            g.End();
        }
    }
}
