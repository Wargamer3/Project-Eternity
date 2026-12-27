using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Monster Notes (CMosBookMenu): a page for each monster the party defeated, with its model, its rewards, what it is weak to, what it drops, where it
    /// lives and how many were beaten. The places are those of the American game, whose screen is 416 lines high.
    /// </summary>
    public class DarkCloud2MonsterBook
    {
        private enum Steps { Closed, Opening, Page, Closing }

        private const string FrameSheetName = "mosbox";
        private const string LabelSheetName = "memomos";
        private const string BackgroundSheetName = "mosbg";
        private const string StandMotion = "立ち";
        private const int SoundCursor = 0;
        private const int SoundCancel = 5;

        private const int PageStep = 10;
        private const float OpeningStep = 1f / 50f;
        private const float ClosingStep = 1f / 60f;
        private const float ScrollStep = 0.5f;
        private const int LoadWaitTicks = 20;
        private const int ShowWaitTicks = 16;

        /// <summary>
        /// The parts of the wooden board, of the model's frame and of a line of text: the left end, the middle to stretch and the right end.
        /// </summary>
        private static readonly Rectangle[][] ArrayBoardSource =
        {
            new Rectangle[] { new Rectangle(0x77, 0xBD, 0x26, 0x24), new Rectangle(0x9C, 0xBD, 0x4, 0x24), new Rectangle(0xA1, 0xBD, 0x26, 0x24) },
            new Rectangle[] { new Rectangle(0x77, 0xE1, 0x26, 0xC), new Rectangle(0x9C, 0xE1, 0x4, 0xC), new Rectangle(0xA1, 0xE1, 0x26, 0xC) },
            new Rectangle[] { new Rectangle(0x77, 0xED, 0x26, 0x24), new Rectangle(0x9C, 0xED, 0x4, 0x24), new Rectangle(0xA1, 0xED, 0x26, 0x24) },
        };

        private static readonly Rectangle[][] ArrayFrameSource =
        {
            new Rectangle[] { new Rectangle(0x1E, 0xA5, 0x32, 0x36), new Rectangle(0x50, 0xA5, 0x2, 0x36), new Rectangle(0x54, 0xA5, 0x22, 0x36) },
            new Rectangle[] { new Rectangle(0x1E, 0xDA, 0x32, 0x4), new Rectangle(0x50, 0xDA, 0x2, 0x4), new Rectangle(0x54, 0xDA, 0x22, 0x4) },
            new Rectangle[] { new Rectangle(0x1E, 0xDF, 0x32, 0x32), new Rectangle(0x50, 0xDF, 0x2, 0x32), new Rectangle(0x54, 0xDF, 0x22, 0x32) },
        };

        private static readonly Rectangle[] ArrayPlateSource =
        {
            new Rectangle(0x93, 0x2D, 0xA, 0x20), new Rectangle(0x9D, 0x2D, 0x2, 0x20), new Rectangle(0xA1, 0x2D, 0xA, 0x20),
        };

        private static readonly Rectangle[] ArrayBoardPlace =
        {
            new Rectangle(0x16, 0x2C, 0x1CC, 0x24), new Rectangle(0x16, 0x50, 0x1CC, 0x116), new Rectangle(0x16, 0x166, 0x1CC, 0x24),
        };

        private static readonly Rectangle[] ArrayFramePlace =
        {
            new Rectangle(0x20, 0x3A, 0xD6, 0x36), new Rectangle(0x20, 0x70, 0xD6, 0x92), new Rectangle(0x20, 0x102, 0xD6, 0x32),
        };

        /// <summary>
        /// The plates: the ABS and the money, the weaknesses, the two lines of weapons, the three items, the habitat and the page's number.
        /// </summary>
        private static readonly Rectangle[] ArrayPlatePlace =
        {
            new Rectangle(0x114, 0x4A, 0x52, 0x20), new Rectangle(0x16C, 0x4A, 0x52, 0x20), new Rectangle(0x114, 0x7C, 0xB0, 0x20),
            new Rectangle(0x114, 0xAE, 0xB0, 0x20), new Rectangle(0x114, 0xE0, 0xB0, 0x20), new Rectangle(0x114, 0x112, 0xB0, 0x20),
            new Rectangle(0x114, 0x134, 0xB0, 0x20), new Rectangle(0x114, 0x156, 0xB0, 0x20), new Rectangle(0x36, 0x142, 0xB0, 0x20),
            new Rectangle(0x140, 0xC, 0x9C, 0x20),
        };

        /// <summary>
        /// The words of the page, one under the other in their picture, and where each goes.
        /// </summary>
        private static readonly Vector2[] ArrayLabelPlace =
        {
            new Vector2(0x114, 0x3A), new Vector2(0x114, 0x6C), new Vector2(0x114, 0x9E), new Vector2(0x114, 0xD0), new Vector2(0x114, 0x102),
            new Vector2(0x36, 0x130), new Vector2(0x36, 0x168),
        };

        private static readonly Rectangle LabelSource = new Rectangle(0, 0x82, 0xB0, 0x12);
        private static readonly Rectangle TitleSource = new Rectangle(0, 0, 0xA8, 0x16);
        private static readonly Vector2 TitlePlace = new Vector2(18f, 16f);
        private static readonly Rectangle AbsSource = new Rectangle(0xC, 0x2C, 0xC, 0x10);
        private static readonly Vector2 AbsPlace = new Vector2(0x11F, 0x53);
        private static readonly Rectangle MoneySource = new Rectangle(0xC, 0x16, 0x14, 0x16);
        private static readonly Vector2 MoneyPlace = new Vector2(0x172, 0x4F);
        private static readonly Rectangle LineTopSource = new Rectangle(0, 0x16, 0xC, 0x14);
        private static readonly Rectangle LineMiddleSource = new Rectangle(0, 0x2A, 0xC, 0x4);
        private static readonly Rectangle LineBottomSource = new Rectangle(0, 0x2E, 0xC, 0x14);
        private static readonly Rectangle LinePlace = new Rectangle(0xFB, 0x3A, 0xC, 0x13C);
        private const int BoardShadow = 4;

        /// <summary>
        /// The kinds of weapons, as in the pictures: the tools, the swords, the guns, the hammers, the armbands, the magic and the machines.
        /// </summary>
        private static readonly Point[] ArrayWeaponSource =
        {
            new Point(0xA8, 0), new Point(0xBE, 0), new Point(0xD4, 0), new Point(0xEA, 0), new Point(0xBE, 0x16), new Point(0xD4, 0x16), new Point(0xEA, 0x16),
        };

        private const int WeaponSize = 0x16;
        private const int WeaponLeft = 0x11B;
        private const int StrongTop = 0xB3;
        private const int WeakTop = 0xE5;
        private const int StrongRate = 101;
        private const int WeakRate = 51;
        private const int WeakElement = 50;

        /// <summary>
        /// The picture of each kind of damage rate; those after them have none.
        /// </summary>
        private static readonly int[] ArrayWeaponKind = { 0, 2, 4, 3, 1, 5, 6, 6, 6, 6 };

        private static readonly string[] ArrayTypeName =
        {
            "???", "Beast", "Windup", "Aquatic", "Flora", "Magical Creature", "Darkling", "Reptile Family", "Spirit", "Undead", "Card", "???",
        };

        private static readonly string[] ArrayElementName = { "Fl.", "Ch.", "Li.", "Cy.", "Sm.", "Ex.", "Be.", "Sc." };

        /// <summary>
        /// The title of the second dungeon is too long for the page.
        /// </summary>
        private const string ShortWoodName = "Rainbow Butterfly Wd.";

        private const int DigitWidth = 12;
        private const int DigitHeight = 13;
        private const int DigitTop = 0x14A;
        private const int RewardTop = 0x52;
        private const int AbsRight = 0x156;
        private const int MoneyRight = 0x1AE;
        private const int CountRight = 0xD0;
        private const int CountTop = 0x16A;
        private const int WindowMiddle = 0x92;
        private const int NameTop = 0x52;
        private const int TypeLeft = 0x4E;
        private const int TypeTop = 0x108;
        private const int AreaTop = 0x148;
        private const int ElementLeft = 0x11E;
        private const int ElementTop = 0x82;
        private const int ItemLeft = 0x11A;
        private const int ItemTop = 0x116;
        private const int ItemHeight = 0x22;
        private const int NumberLeft = 0x14C;
        private const int NumberTop = 0x12;
        private const int FullAlpha = 128;

        /// <summary>
        /// The model behind its frame: the menus' lens on the point 100 away, the monster to the left, 5.8 high.
        /// </summary>
        private static readonly Rectangle WindowPlace = new Rectangle(52, 74, 182, 220);
        private static readonly Color WindowColor = new Color(13, 13, 13);
        private static readonly Rectangle ModelClip = new Rectangle(0x20, 0x4E, 0xC9, 0xCD);
        private static readonly Vector3 ModelCamera = new Vector3(0f, 0f, 100f);
        private static readonly Vector3 ModelPlace = new Vector3(-12.8f, -7f, 0f);
        private const float ModelHeight = 5.8f;
        private const float MenuProjection = 800f;

        private readonly BrightSky2Interface Interface;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly GridMapTitles MapTitles;
        private readonly RasterizerState ClipState;
        private readonly Texture2D FrameSheet;
        private readonly Texture2D LabelSheet;
        private readonly Texture2D BackgroundSheet;
        private readonly List<int> ListStrongKind;
        private readonly List<int> ListWeakKind;
        private readonly List<string> ListItemName;
        private List<Monster> ListMonster;
        private MonsterKillCounts KillCounts;
        private CharacterModel Model;
        private ActionMotion ModelMotion;
        private Steps ActiveStep;
        private int Page;
        private int LoadWait;
        private int ShowWait;
        private bool IsSkipFrame;
        private bool IsModelLoaded;
        private float Opacity;
        private float Scroll;
        private string TypeName;
        private string AreaName;
        private string ElementNames;

        public readonly List<int> ListSound;

        public DarkCloud2MonsterBook(GraphicsDevice Device, BrightSky2Interface Interface, DarkCloud2ItemTable ItemTable, GridMapTitles MapTitles,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.ItemTable = ItemTable;
            this.MapTitles = MapTitles;
            FrameSheet = LoadSheet(Device, FrameSheetName, ListLoadError);
            LabelSheet = LoadSheet(Device, LabelSheetName, ListLoadError);
            BackgroundSheet = LoadSheet(Device, BackgroundSheetName, ListLoadError);
            ClipState = new RasterizerState();
            ClipState.CullMode = CullMode.None;
            ClipState.ScissorTestEnable = true;
            ListStrongKind = new List<int>();
            ListWeakKind = new List<int>();
            ListItemName = new List<string>();
            ListMonster = new List<Monster>();
            ListSound = new List<int>();
            ActiveStep = Steps.Closed;
            TypeName = string.Empty;
            AreaName = string.Empty;
            ElementNames = string.Empty;
        }

        public bool IsOpen
        {
            get
            {
                return ActiveStep != Steps.Closed;
            }
        }

        /// <summary>
        /// The player is taken elsewhere: the menu is gone at once.
        /// </summary>
        public void CloseAtOnce()
        {
            ActiveStep = Steps.Closed;
        }

        private static Texture2D LoadSheet(GraphicsDevice Device, string SheetName, List<string> ListLoadError)
        {
            return BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MonsterBookTextureFolder, SheetName), ListLoadError);
        }

        /// <summary>
        /// The book on its first page; ListMonster holds the monsters of its pages in their order.
        /// </summary>
        public void Open(List<Monster> ListMonster, MonsterKillCounts KillCounts)
        {
            this.ListMonster = ListMonster;
            this.KillCounts = KillCounts;
            ActiveStep = Steps.Opening;
            Opacity = 0f;
            Scroll = 0f;
            Page = 0;
            ShowPage();
        }

        /// <summary>
        /// The monster whose model the page waits for, or null.
        /// </summary>
        public Monster GetMissingMonster()
        {
            if (IsModelLoaded || ActiveStep != Steps.Page || LoadWait < LoadWaitTicks)
            {
                return null;
            }

            return ListMonster[Page];
        }

        public void SetModel(CharacterModel Model)
        {
            this.Model = Model;
            IsModelLoaded = true;
            ShowWait = 0;
            ModelMotion = new ActionMotion(ListMonster[Page].ListMotion, ListMonster[Page].ListMotionName);
            ModelMotion.SetMotion(StandMotion, ActionMotion.Restart);
        }

        /// <summary>
        /// The words of the page; its model comes once the party stays on it.
        /// </summary>
        private void ShowPage()
        {
            Model = null;
            ModelMotion = null;
            IsModelLoaded = ListMonster.Count == 0;
            LoadWait = 0;
            ListStrongKind.Clear();
            ListWeakKind.Clear();
            ListItemName.Clear();
            TypeName = string.Empty;
            AreaName = string.Empty;
            ElementNames = string.Empty;
            if (ListMonster.Count == 0)
            {
                return;
            }

            Monster ShownMonster = ListMonster[Page];
            TypeName = ArrayTypeName[Math.Max(0, ShownMonster.BadgeNumber)];
            AreaName = GetAreaName(ShownMonster.BookArea);
            for (int K = 0; K < ArrayWeaponKind.Length; ++K)
            {
                if (ShownMonster.ArrayAttackKindRate[K] >= StrongRate && !ListStrongKind.Contains(ArrayWeaponKind[K]))
                {
                    ListStrongKind.Add(ArrayWeaponKind[K]);
                }

                if (ShownMonster.ArrayAttackKindRate[K] < WeakRate && !ListWeakKind.Contains(ArrayWeaponKind[K]))
                {
                    ListWeakKind.Add(ArrayWeaponKind[K]);
                }
            }

            ListStrongKind.Sort();
            ListWeakKind.Sort();
            for (int E = 0; E < ArrayElementName.Length; ++E)
            {
                if (ShownMonster.ArrayElementResist[E] >= WeakElement)
                {
                    ElementNames += ArrayElementName[E];
                }
            }

            foreach (int ActiveItem in ShownMonster.ArrayDropItem)
            {
                if (ActiveItem > 0)
                {
                    ListItemName.Add(ItemTable.GetName(ActiveItem));
                }
            }
        }

        private string GetAreaName(int Area)
        {
            if (Area < 0)
            {
                return string.Empty;
            }

            int DungeonNumber = Area + GridDungeon.FirstDungeon;
            if (DungeonNumber == GridDungeon.ButterflyWood)
            {
                return ShortWoodName;
            }

            return MapTitles.GetTitle(TownRoom.GetFloorMapNumber(DungeonNumber));
        }

        public void Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            Scroll = (Scroll + ScrollStep) % BackgroundSheet.Width;
            switch (ActiveStep)
            {
                case Steps.Opening:
                    Opacity = Math.Min(1f, Opacity + OpeningStep);
                    if (Opacity >= 1f)
                    {
                        ActiveStep = Steps.Page;
                    }
                    break;

                case Steps.Page:
                    UpdatePage(Pad);
                    break;

                case Steps.Closing:
                    Opacity = Math.Max(0f, Opacity - ClosingStep);
                    if (Opacity <= 0f)
                    {
                        ActiveStep = Steps.Closed;
                    }
                    break;
            }

            StepModel();
        }

        private void UpdatePage(VillageMenuPad Pad)
        {
            int Step = GetPageStep(Pad);
            if (Step != 0 && ListMonster.Count > 0)
            {
                Page += Step;
                if (Page < 0)
                {
                    Page = ListMonster.Count - 1;
                }
                else if (Page >= ListMonster.Count)
                {
                    Page = 0;
                }

                ListSound.Add(SoundCursor);
                ShowPage();
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                ActiveStep = Steps.Closing;
            }
        }

        private static int GetPageStep(VillageMenuPad Pad)
        {
            int Step = 0;
            if (Pad.IsLeftPressed)
            {
                --Step;
            }

            if (Pad.IsRightPressed)
            {
                ++Step;
            }

            if (Pad.IsPageUpPressed)
            {
                Step -= PageStep;
            }

            if (Pad.IsPageDownPressed)
            {
                Step += PageStep;
            }

            return Step;
        }

        /// <summary>
        /// The model moves every other frame and shows after its wait.
        /// </summary>
        private void StepModel()
        {
            if (ActiveStep == Steps.Page && !IsModelLoaded)
            {
                ++LoadWait;
            }

            if (ModelMotion == null)
            {
                return;
            }

            IsSkipFrame = !IsSkipFrame;
            if (IsSkipFrame)
            {
                ModelMotion.NormalDrive();
            }

            ++ShowWait;
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawBackground(g);
            for (int B = 0; B < ArrayBoardPlace.Length; ++B)
            {
                Rectangle ShadowPlace = ArrayBoardPlace[B];
                ShadowPlace.Offset(BoardShadow, BoardShadow);
                DrawParts(g, ShadowPlace, ArrayBoardSource[B], Color.Black * 0.5f);
            }

            for (int B = 0; B < ArrayBoardPlace.Length; ++B)
            {
                DrawParts(g, ArrayBoardPlace[B], ArrayBoardSource[B], Color.White);
            }

            Interface.FillBox(g, WindowPlace.Left, WindowPlace.Top, WindowPlace.Right, WindowPlace.Bottom, WindowColor);
            foreach (Rectangle PlatePlace in ArrayPlatePlace)
            {
                DrawParts(g, PlatePlace, ArrayPlateSource, Color.White);
            }

            DrawLabels(g);
            g.End();
            DrawModel(g.GraphicsDevice, gameTime, ModelEffect);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int F = 0; F < ArrayFramePlace.Length; ++F)
            {
                DrawParts(g, ArrayFramePlace[F], ArrayFrameSource[F], Color.White);
            }

            DrawTexts(g);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * (1f - Opacity));
            g.End();
        }

        private void DrawBackground(CustomSpriteBatch g)
        {
            for (int X = (int)Scroll - BackgroundSheet.Width; X < BrightSky2Interface.ScreenWidth; X += BackgroundSheet.Width)
            {
                for (int Y = (int)Scroll - BackgroundSheet.Height; Y < BrightSky2Interface.MenuHeight; Y += BackgroundSheet.Height)
                {
                    g.Draw(BackgroundSheet, new Vector2(X, Y), Color.White);
                }
            }
        }

        /// <summary>
        /// Menu3DivideTextureDraw: the two ends at their size and the middle between them.
        /// </summary>
        private void DrawParts(CustomSpriteBatch g, Rectangle Place, Rectangle[] ArraySource, Color SpriteColor)
        {
            int LeftWidth = ArraySource[0].Width;
            int RightWidth = ArraySource[2].Width;
            g.Draw(FrameSheet, new Rectangle(Place.X, Place.Y, LeftWidth, Place.Height), ArraySource[0], SpriteColor);
            g.Draw(FrameSheet, new Rectangle(Place.X + LeftWidth, Place.Y, Place.Width - LeftWidth - RightWidth, Place.Height), ArraySource[1], SpriteColor);
            g.Draw(FrameSheet, new Rectangle(Place.Right - RightWidth, Place.Y, RightWidth, Place.Height), ArraySource[2], SpriteColor);
        }

        private void DrawLabels(CustomSpriteBatch g)
        {
            g.Draw(LabelSheet, TitlePlace, TitleSource, Color.White);
            Rectangle Source = LabelSource;
            foreach (Vector2 LabelPlace in ArrayLabelPlace)
            {
                g.Draw(LabelSheet, LabelPlace, Source, Color.White);
                Source.Y += LabelSource.Height;
            }

            g.Draw(LabelSheet, AbsPlace, AbsSource, Color.White);
            g.Draw(LabelSheet, MoneyPlace, MoneySource, Color.White);
            DrawWeapons(g, ListStrongKind, StrongTop);
            DrawWeapons(g, ListWeakKind, WeakTop);
            g.Draw(LabelSheet, new Rectangle(LinePlace.X, LinePlace.Y, LinePlace.Width, LineTopSource.Height), LineTopSource, Color.White);
            g.Draw(LabelSheet, new Rectangle(LinePlace.X, LinePlace.Y + LineTopSource.Height, LinePlace.Width,
                LinePlace.Height - LineTopSource.Height - LineBottomSource.Height), LineMiddleSource, Color.White);
            g.Draw(LabelSheet, new Rectangle(LinePlace.X, LinePlace.Bottom - LineBottomSource.Height, LinePlace.Width, LineBottomSource.Height), LineBottomSource,
                Color.White);
        }

        private void DrawWeapons(CustomSpriteBatch g, List<int> ListKind, int Top)
        {
            for (int K = 0; K < ListKind.Count; ++K)
            {
                Point Source = ArrayWeaponSource[ListKind[K]];
                g.Draw(LabelSheet, new Vector2(WeaponLeft + K * WeaponSize, Top), new Rectangle(Source.X, Source.Y, WeaponSize, WeaponSize), Color.White);
            }
        }

        private void DrawTexts(CustomSpriteBatch g)
        {
            int PageNumber = 0;
            int Abs = 0;
            int Money = 0;
            int KillCount = 0;
            if (ListMonster.Count > 0)
            {
                Monster ShownMonster = ListMonster[Page];
                PageNumber = Page + 1;
                Abs = ShownMonster.Abs;
                Money = ShownMonster.Money;
                KillCount = KillCounts.GetCount(ShownMonster.Number);
                DrawText(g, ShownMonster.Name, WindowMiddle - Interface.Font.GetTextWidth(ShownMonster.Name) / 2, NameTop);
            }

            DrawNumber(g, Abs, AbsRight, RewardTop, DigitWidth - 1);
            DrawNumber(g, Money, MoneyRight, RewardTop, DigitWidth - 1);
            DrawNumber(g, KillCount, CountRight, CountTop, DigitWidth - 2);
            DrawText(g, TypeName, TypeLeft, TypeTop);
            DrawText(g, AreaName, WindowMiddle - Interface.Font.GetTextWidth(AreaName) / 2, AreaTop);
            DrawText(g, ElementNames, ElementLeft, ElementTop);
            for (int I = 0; I < ListItemName.Count; ++I)
            {
                DrawText(g, ListItemName[I], ItemLeft, ItemTop + I * ItemHeight);
            }

            string PageText = "  File  " + PageNumber.ToString().PadLeft(3) + "/" + ListMonster.Count.ToString().PadLeft(3);
            DrawText(g, PageText, NumberLeft, NumberTop);
        }

        private void DrawText(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        /// <summary>
        /// DrawMenuNumber: LastX is the place of the last digit.
        /// </summary>
        private void DrawNumber(CustomSpriteBatch g, int Value, int LastX, int Y, int Spacing)
        {
            string Digits = Value.ToString();
            for (int D = 0; D < Digits.Length; ++D)
            {
                Rectangle Source = new Rectangle((Digits[D] - '0') * DigitWidth, DigitTop, DigitWidth, DigitHeight);
                g.Draw(FrameSheet, new Vector2(LastX - (Digits.Length - 1 - D) * Spacing, Y), Source, Color.White);
            }
        }

        private void DrawModel(GraphicsDevice Device, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (Model == null || ShowWait <= ShowWaitTicks)
            {
                return;
            }

            Viewport View = Device.Viewport;
            float ScaleX = View.Width / (float)BrightSky2Interface.ScreenWidth;
            float ScaleY = View.Height / (float)BrightSky2Interface.MenuHeight;
            Rectangle Clip = new Rectangle(View.X + (int)(ModelClip.X * ScaleX), View.Y + (int)(ModelClip.Y * ScaleY),
                (int)Math.Ceiling(ModelClip.Width * ScaleX), (int)Math.Ceiling(ModelClip.Height * ScaleY));
            Device.ScissorRectangle = Rectangle.Intersect(Clip, View.Bounds);
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = ClipState;
            ModelMotion.Pose(Model);
            float Scale = 1f;
            float Height = ListMonster[Page].BodyHeight;
            if (Math.Abs(Height) > 1f)
            {
                Scale = ModelHeight / Height;
            }

            Model.SetColor(new Vector3(CharacterModel.FullIntensity));
            Model.SetUnlit();
            Model.Draw(Device, gameTime, ModelEffect, Matrix.CreateLookAt(ModelCamera, Vector3.Zero, Vector3.Up),
                Matrix.CreatePerspective(BrightSky2Interface.ModelFrameWidth / MenuProjection, BrightSky2Interface.ModelFrameHeight / MenuProjection, 1f, 1000f),
                Matrix.CreateScale(Scale) * Matrix.CreateTranslation(ModelPlace), 1f);
            Device.RasterizerState = RasterizerState.CullNone;
        }
    }
}
