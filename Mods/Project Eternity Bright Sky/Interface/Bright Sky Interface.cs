using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's HUD and menu pictures, and the ways the game draws them on its 640 by 480 screen.
    /// Colours follow the PS2 scale, where 0x80 is full brightness and full opacity. The sheets are premultiplied by their alpha when loaded.
    /// </summary>
    public class BrightSkyInterface
    {
        public const int ScreenWidth = 640;
        public const int ScreenHeight = 480;

        /// <summary>
        /// The pictures of a talk balloon: its letters, its page arrow and its paper.
        /// </summary>
        public const string LetterName = "gaiji";
        public const string PageArrowName = "syst04";
        public const string BalloonPaperName = "fuki256";
        public const int IconSize = 32;
        public const int IconsPerRow = 8;
        public const int FullIntensity = 0x80;

        /// <summary>
        /// The centred system window (DrawCentredMessage): its centre's height, its margins, the window's number value code (0xFBFF) and the
        /// code DungeonEventMessage writes its ValueText for.
        /// </summary>
        private const int CentredWindowY = 224;
        private const int CentredWindowMarginX = 0x20;
        private const int CentredWindowMarginY = 0x1C;
        private const short WindowValueCode = -0x401;
        private const short MessageValueTextCode = -0x2ED;

        public const int IconShadowAlpha = 0x50;
        private const int WindowCornerWidth = 16;
        private const int WindowCornerHeight = 14;
        private const int WindowMiddleWidth = 32;
        private const int WindowMiddleHeight = 36;
        private const int NumberOverlap = 1;

        /// <summary>
        /// DrawAtraBuildNum's digits and slash on the frame sheet, and how far each part of the count stands from the one at its right.
        /// </summary>
        private const int PartCountOffsetX = 8;
        private const int PartCountOffsetY = 5;
        private const int PartDigitSize = 12;
        private const int PartDigitV = 212;
        private const int PartSlashU = 120;
        private const int PartSlashShift = 10;
        private const int PartLeftShift = 7;

        private const int BracketSize = 16;
        private const int BracketU = 74;
        private const int BracketV = 72;
        private const float BracketStep = 0.2f;
        private const int LargeBracketU = 106;
        private const int LargeBracketV = 72;
        private const int LargeBracketWidth = 27;
        private const int LargeBracketHeight = 24;
        private const int HandV = 0x28;
        private const int HandShadowAlpha = 100;
        private const float HandSwayX = 7f;
        private const float HandSwayY = 5f;
        private const float HandSwayRateX = 0.08055366f;
        private const float HandSwayRateY = 0.11635529f;
        private const int HelpTextRows = 4;
        private const int HelpEdgeWidth = 24;
        private const int HelpEdgeHeight = 22;
        private const float HelpColumnWidth = 16f;
        private const float HelpRowHeight = 22f;
        private const int HelpWindowAlpha = 100;
        private const int MoneyCapWidth = 0x1A;
        private const int MoneyPlateHeight = 0x1B;

        /// <summary>
        /// The pointing hand of the stay frame sheet and the hand that holds a copy.
        /// </summary>
        public const int PointingHandU = 0x40;
        public const int HoldingHandU = 0x80;

        /// <summary>
        /// The hand about to pick up what is under it.
        /// </summary>
        public const int OpenHandU = 0x60;

        /// <summary>
        /// DrawMenuWaku counts its calls from 0 to 29: the brackets close in by a fifth of a texel each time, then jump back out.
        /// </summary>
        public const int BracketCycle = 30;

        private const float ArrowBob = 4f;
        private const int ArrowBobTicks = 79;
        private const int FadeColumnWidth = 2;
        private const int SceneFadeBrightness = 0x40;

        /// <summary>
        /// DrawAttachNumberOrWeapon: the +1 to +3 of an attachment that raises a weapon's values.
        /// </summary>
        private const int ValueMarkU = 0x84;
        private const int ValueMarkV = 0xB0;
        private const int ValueMarkWidth = 0x12;
        private const int ValueMarkHeight = 0x14;
        private const int ValueMarkCount = 3;

        public readonly Texture2D ItemPackSheet;
        public readonly Texture2D StayFrameSheet;
        public readonly Texture2D ItemIconSheet;
        public readonly Texture2D WeaponIconSheet;
        public readonly Texture2D StatusSheet;
        public readonly Texture2D PersonalBoardSheet;
        public readonly Texture2D BattleStatusSheet;

        /// <summary>
        /// The weapon page's sheet (wepstatus of the dungeon menu's btlmenu.img): the three boards of a weapon's values, its command buttons,
        /// the sockets, the name plate and the small digits.
        /// </summary>
        public readonly Texture2D WeaponStatusSheet;
        public readonly Texture2D AttackGaugeSheet;
        public readonly Texture2D PauseSheet;
        public readonly Texture2D CursorSheet;
        public readonly Texture2D HitMarkSheet;

        /// <summary>
        /// The rings on healing water (d00e01, a 64 by 64 cell at 0, 64).
        /// </summary>
        public readonly Texture2D WaterRingSheet;

        /// <summary>
        /// The two sheets of the run dust (fx_foot and fx_foot2 of the cave's dun/d01/effect/fx_foot.img), shown in turn.
        /// </summary>
        public readonly Texture2D FootDustSheet;
        public readonly Texture2D FootDustSecondSheet;

        /// <summary>
        /// Xiao's stones (basefx01, a 32 by 32 cell per slingshot) and Osmond's flame (c05w_h, a 128 by 128 cell per element).
        /// </summary>
        public readonly Texture2D StoneSheet;
        public readonly Texture2D FlameSheet;
        public readonly Texture2D GaijiSheet;

        /// <summary>
        /// The talk balloons' paper (fuki256 of meswin/fuki256.img, 128 by 128, tiled).
        /// </summary>
        public readonly Texture2D BalloonPaperSheet;

        /// <summary>
        /// The item shop's board sheet (shopbrd of commenu/language/itemshop.pak's itemshop.img): cells, tickets, check button, balance.
        /// </summary>
        public readonly Texture2D ShopBoardSheet;

        /// <summary>
        /// The message windows' page arrow (syst04, 16 by 16 at its corner).
        /// </summary>
        public readonly Texture2D PageArrowSheet;

        /// <summary>
        /// The Allies page's pictures (commenu/a_usa/charatex.img): the green ring, the six faces, the status panel, the empty places and the
        /// letters of the characters' names.
        /// </summary>
        public readonly Texture2D RingSheet;
        public readonly Texture2D CharacterStatusSheet;
        public readonly Texture2D EmptyPlaceSheet;
        public readonly Texture2D FrontEmptyPlaceSheet;
        public readonly Texture2D NameLetterSheet;

        /// <summary>
        /// The quick change ring's sheet (quickchara of commenu/a_usa/quickchr.pac's quickchr.img): the six 48 by 48 portraits, the money
        /// plate and its digits, the Stand-in Powder's icon and the small x.
        /// </summary>
        public readonly Texture2D QuickChangeSheet;
        public readonly GaijiFont Font;

        /// <summary>
        /// The party, whose names the descriptions show.
        /// </summary>
        public DungeonPartyMember[] ArrayMember;

        /// <summary>
        /// The powers of the weapons, which the menus describe, or null.
        /// </summary>
        public WeaponPowers Powers;

        private readonly Texture2D PixelTexture;
        private readonly Dictionary<string, Texture2D> DicCharacterSheetByName;

        /// <summary>
        /// Loads every sheet the import wrote. A missing sheet is added to ListLoadError.
        /// </summary>
        public BrightSkyInterface(GraphicsDevice Device, Texture2D PixelTexture, List<string> ListLoadError)
        {
            Powers = null;
            this.PixelTexture = PixelTexture;
            DicCharacterSheetByName = new Dictionary<string, Texture2D>();
            ItemPackSheet = LoadSheet(Device, "itempack", ListLoadError);
            StayFrameSheet = LoadSheet(Device, "stayframe", ListLoadError);
            ItemIconSheet = LoadSheet(Device, "itemicon", ListLoadError);
            WeaponIconSheet = LoadSheet(Device, "wepicon", ListLoadError);
            StatusSheet = LoadSheet(Device, "status", ListLoadError);
            PersonalBoardSheet = LoadSheet(Device, "perbrd", ListLoadError);
            BattleStatusSheet = LoadSheet(Device, "btstatus2", ListLoadError);
            WeaponStatusSheet = LoadSheet(Device, "wepstatus", ListLoadError);
            AttackGaugeSheet = LoadSheet(Device, "wepready", ListLoadError);
            PauseSheet = LoadSheet(Device, "pause", ListLoadError);
            CursorSheet = LoadSheet(Device, "d01e04", ListLoadError);
            HitMarkSheet = LoadSheet(Device, "basefx00", ListLoadError);
            WaterRingSheet = LoadSheet(Device, "d00e01", ListLoadError);
            FootDustSheet = LoadSheet(Device, "fx_foot", ListLoadError);
            FootDustSecondSheet = LoadSheet(Device, "fx_foot2", ListLoadError);
            StoneSheet = LoadSheet(Device, "basefx01", ListLoadError);
            FlameSheet = LoadSheet(Device, "c05w_h", ListLoadError);
            GaijiSheet = LoadSheet(Device, LetterName, ListLoadError);
            PageArrowSheet = LoadSheet(Device, PageArrowName, ListLoadError);
            BalloonPaperSheet = LoadSheet(Device, BalloonPaperName, ListLoadError);
            ShopBoardSheet = LoadSheet(Device, "shopbrd", ListLoadError);
            RingSheet = LoadSheet(Device, "dgring", ListLoadError);
            CharacterStatusSheet = LoadSheet(Device, "charastb", ListLoadError);
            EmptyPlaceSheet = LoadSheet(Device, "nonchara", ListLoadError);
            FrontEmptyPlaceSheet = LoadSheet(Device, "nonchara2", ListLoadError);
            NameLetterSheet = LoadSheet(Device, "alphabet", ListLoadError);
            QuickChangeSheet = LoadSheet(Device, "quickchara", ListLoadError);

            if (!File.Exists(GaijiFont.FontPath))
            {
                ListLoadError.Add("Missing " + GaijiFont.FontPath);
                Font = new GaijiFont();
            }
            else
            {
                Font = new GaijiFont(GaijiFont.FontPath);
            }
        }

        /// <summary>
        /// A sheet a character's or a dungeon's file names (a face, a floor title), loaded the first time. A missing sheet is added to ListLoadError and gives null.
        /// </summary>
        public Texture2D GetCharacterSheet(GraphicsDevice Device, string TextureName, List<string> ListLoadError)
        {
            Texture2D Sheet;
            if (DicCharacterSheetByName.TryGetValue(TextureName, out Sheet))
            {
                return Sheet;
            }

            Sheet = LoadSheet(Device, TextureName, ListLoadError);
            DicCharacterSheetByName.Add(TextureName, Sheet);
            return Sheet;
        }

        public static Texture2D LoadSheet(GraphicsDevice Device, string TextureName, List<string> ListLoadError)
        {
            string SheetPath = BrightSkyContent.InterfacePath + TextureName + BrightSkyContent.InterfaceExtension;
            if (!File.Exists(SheetPath))
            {
                ListLoadError.Add("Missing " + SheetPath);
                return null;
            }

            FileStream SheetStream = new FileStream(SheetPath, FileMode.Open, FileAccess.Read);
            Texture2D Sheet = Texture2D.FromStream(Device, SheetStream);
            SheetStream.Close();

            Color[] ArrayTexel = new Color[Sheet.Width * Sheet.Height];
            Sheet.GetData(ArrayTexel);
            for (int T = 0; T < ArrayTexel.Length; ++T)
            {
                ArrayTexel[T] = Color.FromNonPremultiplied(ArrayTexel[T].R, ArrayTexel[T].G, ArrayTexel[T].B, ArrayTexel[T].A);
            }

            Sheet.SetData(ArrayTexel);
            return Sheet;
        }

        /// <summary>
        /// A colour on the PS2 scale, where 0x80 is 1, premultiplied by its alpha as the sprite batch blends. Brighter values are clamped.
        /// </summary>
        public static Color GetColor(int Red, int Green, int Blue, int Alpha)
        {
            return Color.FromNonPremultiplied(GetChannel(Red), GetChannel(Green), GetChannel(Blue), GetChannel(Alpha));
        }

        /// <summary>
        /// The colour of a shape drawn without a texture, which the PS2 shows as it is, 0xFF being full; only its alpha is on the scale where 0x80 is 1.
        /// </summary>
        public static Color GetPlainColor(int Red, int Green, int Blue, int Alpha)
        {
            return Color.FromNonPremultiplied(Red, Green, Blue, GetChannel(Alpha));
        }

        private static int GetChannel(int Value)
        {
            return Math.Min(255, Math.Max(0, Value * 255 / FullIntensity));
        }

        public static Color GetAlpha(int Alpha)
        {
            return GetColor(FullIntensity, FullIntensity, FullIntensity, Alpha);
        }

        /// <summary>
        /// Text in the game's message font (see GaijiFont.DrawText), from the window's text origin X, Y.
        /// </summary>
        public void DrawText(CustomSpriteBatch g, string Text, int X, int Y, GaijiTextStyle Style, int Alpha)
        {
            Font.DrawText(g, GaijiSheet, Text, X, Y, Style, Alpha);
        }

        public void DrawText(CustomSpriteBatch g, string Text, int X, int Y, GaijiTextStyle Style, int WindowColor, int Alpha)
        {
            Font.DrawText(g, GaijiSheet, Text, X, Y, Style, WindowColor, Alpha);
        }

        public void DrawText(CustomSpriteBatch g, string Text, int X, int Y, GaijiTextStyle Style, int WindowColor, int Alpha, bool IsWide)
        {
            Font.DrawText(g, GaijiSheet, Text, X, Y, Style, WindowColor, Alpha, IsWide);
        }

        /// <summary>
        /// The texel rectangle U, V, Width, Height drawn at X, Y at its own size.
        /// </summary>
        public void DrawSprite(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int U, int V, int Width, int Height)
        {
            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), new Rectangle(U, V, Width, Height), Color.White);
        }

        public void DrawSprite(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int U, int V, int Width, int Height, Color SpriteColor)
        {
            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), new Rectangle(U, V, Width, Height), SpriteColor);
        }

        /// <summary>
        /// The texel rectangle stretched over the screen rectangle.
        /// </summary>
        public void DrawStretchedSprite(CustomSpriteBatch g, Texture2D Sheet, Rectangle ScreenRectangle, int U, int V, int Width, int Height, Color SpriteColor)
        {
            g.Draw(Sheet, ScreenRectangle, new Rectangle(U, V, Width, Height), SpriteColor);
        }

        /// <summary>
        /// A sprite added to what is under it (GS blend A=Cs B=0 C=As D=Cd), Alpha on the PS2 scale. The batch is restarted around it.
        /// </summary>
        public void DrawAdditiveSprite(CustomSpriteBatch g, Texture2D Sheet, Rectangle ScreenRectangle, int U, int V, int Width, int Height, int Alpha)
        {
            if (Alpha <= 0)
            {
                return;
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.Additive);
            g.Draw(Sheet, ScreenRectangle, new Rectangle(U, V, Width, Height), new Color(255, 255, 255, GetChannel(Alpha)));
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        public void FillBox(CustomSpriteBatch g, int X, int Y, int Width, int Height, Color BoxColor)
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            g.Draw(PixelTexture, new Rectangle(X, Y, Width, Height), BoxColor);
        }

        /// <summary>
        /// The game's untextured gauge fill: a horizontal blend from the left colour to the right one, drawn one column at a time.
        /// </summary>
        public void DrawGradient(CustomSpriteBatch g, int X, int Y, int Width, int Height, Color LeftColor, Color RightColor)
        {
            for (int C = 0; C < Width; ++C)
            {
                float Ratio = 0f;
                if (Width > 1)
                {
                    Ratio = C / (float)(Width - 1);
                }

                g.Draw(PixelTexture, new Rectangle(X + C, Y, 1, Height), Color.Lerp(LeftColor, RightColor, Ratio));
            }
        }

        /// <summary>
        /// DrawMenuNumber: digits right-aligned on RightX, each taken from (U + digit x Width, V) and moved left by Width - Overlap.
        /// The game draws them one texel shorter than the cell.
        /// </summary>
        public void DrawNumber(CustomSpriteBatch g, Texture2D Sheet, int Value, int RightX, int Y, int U, int V, int Width, int Height, int Overlap, Color DigitColor)
        {
            int RemainingValue = Math.Max(0, Value);
            int X = RightX - Width;

            do
            {
                int Digit = RemainingValue % 10;
                g.Draw(Sheet, new Rectangle(X, Y, Width, Height - 1), new Rectangle(U + Digit * Width, V, Width, Height - 1), DigitColor);
                RemainingValue /= 10;
                X -= Width - Overlap;
            }
            while (RemainingValue > 0);
        }

        /// <summary>
        /// DrawMenuNumber with its overlap of 1, returning where its leftmost digit starts.
        /// </summary>
        public int DrawMenuNumber(CustomSpriteBatch g, Texture2D Sheet, int Value, int RightX, int Y, int U, int V, int Width, int Height, Color DigitColor)
        {
            DrawNumber(g, Sheet, Value, RightX + NumberOverlap, Y, U, V, Width, Height, NumberOverlap, DigitColor);
            int DigitCount = Math.Max(0, Value).ToString().Length;
            return RightX - DigitCount * (Width - NumberOverlap);
        }

        /// <summary>
        /// DrawAtraBuildNum: a town part's copies left, a slash, its copies in all, in 12-texel digits 5 below Y.
        /// </summary>
        public void DrawPartCount(CustomSpriteBatch g, int X, int Y, int Left, int All, Color DigitColor)
        {
            int RightX = X + PartCountOffsetX + GetPartDigitsWidth(Left) + GetPartDigitsWidth(All);
            int SlashX = DrawMenuNumber(g, StayFrameSheet, All, RightX, Y + PartCountOffsetY, 0, PartDigitV, PartDigitSize, PartDigitSize, DigitColor);
            DrawSprite(g, StayFrameSheet, SlashX - PartSlashShift, Y + PartCountOffsetY, PartSlashU, PartDigitV, PartDigitSize, PartDigitSize, DigitColor);
            DrawMenuNumber(g, StayFrameSheet, Left, SlashX - PartLeftShift, Y + PartCountOffsetY, 0, PartDigitV, PartDigitSize, PartDigitSize, DigitColor);
        }

        private static int GetPartDigitsWidth(int Value)
        {
            if (Value >= 10)
            {
                return PartDigitSize * 2;
            }

            return PartDigitSize;
        }

        /// <summary>
        /// DrawIconParts: a 32 by 32 icon cell, 8 to a row, with a faint black shadow 2 to the right and 1 down.
        /// </summary>
        public void DrawIcon(CustomSpriteBatch g, Texture2D Sheet, int IconIndex, int X, int Y, int Size, int Alpha)
        {
            if (IconIndex < 0)
            {
                return;
            }

            Rectangle SourceRectangle = new Rectangle((IconIndex % IconsPerRow) * IconSize, (IconIndex / IconsPerRow) * IconSize, IconSize, IconSize);
            g.Draw(Sheet, new Rectangle(X + 2, Y + 1, Size, Size), SourceRectangle, GetColor(0, 0, 0, IconShadowAlpha * Alpha / FullIntensity));
            g.Draw(Sheet, new Rectangle(X, Y, Size, Size), SourceRectangle, GetAlpha(Alpha));
        }

        /// <summary>
        /// Items take their icon from the item sheet, weapons and attachments from the weapon sheet (RetCTex).
        /// </summary>
        public void DrawItemIcon(CustomSpriteBatch g, Item Definition, int X, int Y, int Size, int Alpha)
        {
            DrawIcon(g, ItemIconSheet, Definition.IconIndex, X, Y, Size, Alpha);
        }

        public void DrawWeaponIcon(CustomSpriteBatch g, Weapon Definition, int X, int Y, int Size, int Alpha)
        {
            DrawIcon(g, WeaponIconSheet, Definition.IconIndex, X, Y, Size, Alpha);
        }

        public void DrawAttachmentIcon(CustomSpriteBatch g, Attachment Definition, int X, int Y, int Size, int Alpha)
        {
            DrawIcon(g, WeaponIconSheet, Definition.IconIndex, X, Y, Size, Alpha);

            int Mark = Math.Min(ValueMarkCount, Definition.ValueMark);
            if (Mark > 0)
            {
                DrawSprite(g, StayFrameSheet, X + 12, Y + 10, (Mark - 1) * ValueMarkWidth + ValueMarkU, ValueMarkV, ValueMarkWidth, ValueMarkHeight, GetAlpha(Alpha));
            }

            //DrawAttachNumberOrWeapon: a SynthSphere shows the weapon it was made from.
            SynthesisSphere Sphere = Definition as SynthesisSphere;
            if (Sphere != null)
            {
                DrawIcon(g, WeaponIconSheet, Sphere.SourceWeapon.IconIndex, X, Y, Size, Alpha);
            }
        }

        /// <summary>
        /// DrawMenuWaku: four corner brackets of the stay frame sheet, Phase (0 to 29) fifths of a texel inside X, Y and the far edges
        /// X + Width and Y + Height. The far brackets start at those edges, so they stand outside the box.
        /// </summary>
        public void DrawMenuBrackets(CustomSpriteBatch g, float X, float Y, int Width, int Height, int Phase, int Alpha)
        {
            float Offset = BracketStep * Phase;
            int Left = (int)(X + Offset);
            int Top = (int)(Y + Offset);
            int Right = (int)(X + Width - Offset);
            int Bottom = (int)(Y + Height - Offset);
            Color BracketColor = GetAlpha(Alpha);

            DrawSprite(g, StayFrameSheet, Left, Top, BracketU, BracketV, BracketSize, BracketSize, BracketColor);
            DrawSprite(g, StayFrameSheet, Right, Top, BracketU + BracketSize, BracketV, BracketSize, BracketSize, BracketColor);
            DrawSprite(g, StayFrameSheet, Left, Bottom, BracketU, BracketV + BracketSize, BracketSize, BracketSize, BracketColor);
            DrawSprite(g, StayFrameSheet, Right, Bottom, BracketU + BracketSize, BracketV + BracketSize, BracketSize, BracketSize, BracketColor);
        }

        /// <summary>
        /// DrawMenuWaku of type 1: the larger corner brackets (27 by 24) of the stay frame sheet, closing in as the smaller ones do.
        /// </summary>
        public void DrawLargeMenuBrackets(CustomSpriteBatch g, float X, float Y, int Width, int Height, int Phase, int Alpha)
        {
            float Offset = BracketStep * Phase;
            int Left = (int)(X + Offset);
            int Top = (int)(Y + Offset);
            int Right = (int)(X + Width - Offset);
            int Bottom = (int)(Y + Height - Offset);
            Color BracketColor = GetAlpha(Alpha);

            DrawSprite(g, StayFrameSheet, Left, Top, LargeBracketU, LargeBracketV, LargeBracketWidth, LargeBracketHeight, BracketColor);
            DrawSprite(g, StayFrameSheet, Right, Top, LargeBracketU + LargeBracketWidth, LargeBracketV, LargeBracketWidth, LargeBracketHeight, BracketColor);
            DrawSprite(g, StayFrameSheet, Left, Bottom, LargeBracketU, LargeBracketV + LargeBracketHeight, LargeBracketWidth, LargeBracketHeight, BracketColor);
            DrawSprite(g, StayFrameSheet, Right, Bottom, LargeBracketU + LargeBracketWidth, LargeBracketV + LargeBracketHeight, LargeBracketWidth, LargeBracketHeight,
                BracketColor);
        }

        /// <summary>
        /// DrawMenuObjectVibe with its shadow: the hand sways 7 texels across and 5 down as the menu's frames pass (DrawObjectVibe), its
        /// shadow swaying with it 5 to the right and 3 down.
        /// </summary>
        public void DrawHand(CustomSpriteBatch g, int X, int Y, int VibeTicks, int HandU)
        {
            Point HandPosition = GetHandPosition(X, Y, VibeTicks);
            DrawSprite(g, StayFrameSheet, HandPosition.X + 5, HandPosition.Y + 3, HandU, HandV, IconSize, IconSize, GetColor(0, 0, 0, HandShadowAlpha));
            DrawSprite(g, StayFrameSheet, HandPosition.X, HandPosition.Y, HandU, HandV, IconSize, IconSize);
        }

        /// <summary>
        /// Where the hand set at X, Y is in its sway, for what it holds to follow it.
        /// </summary>
        public static Point GetHandPosition(int X, int Y, int VibeTicks)
        {
            return new Point((int)(X + HandSwayX * Math.Cos(HandSwayRateX * VibeTicks)), (int)(Y + HandSwayY * Math.Sin(HandSwayRateY * VibeTicks)));
        }

        /// <summary>
        /// DrawBtlMenuLRCursor: the L and R arrows, the second one Width further, bobbing 4 lines together.
        /// </summary>
        public void DrawPageArrows(CustomSpriteBatch g, int X, int Y, int Width, int Ticks, int Alpha)
        {
            int BobY = Y + (int)(ArrowBob * Math.Sin(Math.PI * (Ticks % ArrowBobTicks - 40) / 40));
            DrawSprite(g, PersonalBoardSheet, X, BobY, 0x62, 0x14, 0x1A, 0x18, GetAlpha(Alpha));
            DrawSprite(g, PersonalBoardSheet, X + Width, BobY, 0x7C, 0x14, 0x1A, 0x18, GetAlpha(Alpha));
        }

        /// <summary>
        /// FadeTexX: the picture under the menu, at the menu's half brightness, laid over from X on with an opacity that goes from LeftAlpha to
        /// RightAlpha. Scene is the size of the whole picture whatever the device's.
        /// </summary>
        public void DrawSceneFade(CustomSpriteBatch g, Texture2D Scene, int X, int Width, int LeftAlpha, int RightAlpha)
        {
            if (Scene == null)
            {
                return;
            }

            for (int C = 0; C < Width; C += FadeColumnWidth)
            {
                int ColumnWidth = Math.Min(FadeColumnWidth, Width - C);
                int Alpha = LeftAlpha + (RightAlpha - LeftAlpha) * C / Width;
                Rectangle SourceRectangle = new Rectangle((X + C) * Scene.Width / ScreenWidth, 0, Math.Max(1, ColumnWidth * Scene.Width / ScreenWidth), Scene.Height);
                g.Draw(Scene, new Rectangle(X + C, 0, ColumnWidth, ScreenHeight), SourceRectangle,
                    GetColor(SceneFadeBrightness, SceneFadeBrightness, SceneFadeBrightness, Alpha));
            }
        }

        /// <summary>
        /// CommonMoneyBoardDraw: the money plate of the personal board sheet, 2 below Y, with the money right-aligned 0x55 from X.
        /// </summary>
        public void DrawMoneyBoard(CustomSpriteBatch g, int X, int Y, int Money, int Alpha)
        {
            Color BoardColor = GetAlpha(Alpha);
            int Top = Y + 2;
            DrawStretchedSprite(g, PersonalBoardSheet, new Rectangle(X, Top, MoneyCapWidth, MoneyPlateHeight), 0x160, 0xC0, MoneyCapWidth, 0x1C, BoardColor);
            DrawStretchedSprite(g, PersonalBoardSheet, new Rectangle(X + MoneyCapWidth, Top, 0x2A, MoneyPlateHeight), 0x17A, 0xC0, 0x20, 0x1C, BoardColor);
            DrawStretchedSprite(g, PersonalBoardSheet, new Rectangle(X + 0x44, Top, MoneyCapWidth, MoneyPlateHeight), 0x19A, 0xC0, MoneyCapWidth, 0x1C, BoardColor);
            DrawNumber(g, PersonalBoardSheet, Money, X + 0x55, Y + 8, 0, 0xDC, 12, 12, 0, BoardColor);
        }

        /// <summary>
        /// CommonMenuMes2 with the system window, centred (MES_POS_CENTRE): a message of a .mes file, its rows centred in a stay frame window
        /// centred on (320, 224), as wide as its longest row plus 0x20 and as high as its rows plus 0x1C. ValueText takes the place of the
        /// window's number value (0xFBFF). False when the message is missing.
        /// </summary>
        public bool DrawCentredMessage(CustomSpriteBatch g, byte[] ArrayMessage, int MessageNumber, string ValueText, int Alpha)
        {
            if (MessageNumber <= 0 || ArrayMessage == null)
            {
                return false;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return false;
            }

            for (int C = 0; C < ArrayCode.Length; ++C)
            {
                if (ArrayCode[C] == WindowValueCode)
                {
                    ArrayCode[C] = MessageValueTextCode;
                }
            }

            DungeonEventMessage Message = new DungeonEventMessage(ArrayCode, ValueText, CharacterNameTag.GetNames(ArrayMember));
            if (Message.ListPage.Count == 0)
            {
                return false;
            }

            GaijiTextStyle Style = GaijiFont.MenuStyle;
            List<DungeonEventLine> ListLine = Message.ListPage[0];
            int Widest = 0;
            foreach (DungeonEventLine ActiveLine in ListLine)
            {
                Widest = Math.Max(Widest, Font.MeasureWidth(ActiveLine.MarkedText, Style));
            }

            int Width = Widest + CentredWindowMarginX;
            int Height = Style.CharHeight * ListLine.Count + CentredWindowMarginY;
            int X = ScreenWidth / 2 - Width / 2;
            int Y = CentredWindowY - Height / 2;
            DrawWindow(g, X, Y, Width, Height, Alpha);
            for (int L = 0; L < ListLine.Count; ++L)
            {
                int LineWidth = Font.MeasureWidth(ListLine[L].MarkedText, Style);
                DrawText(g, ListLine[L].MarkedText, ScreenWidth / 2 - LineWidth / 2, Y + CentredWindowMarginY / 2 + L * Style.CharHeight, Style, Alpha);
            }

            return true;
        }

        /// <summary>
        /// What the menus say about a weapon.
        /// </summary>
        public string GetWeaponDescription(OwnedWeapon ShownWeapon)
        {
            if (Powers == null)
            {
                return ShownWeapon.Definition.Description;
            }

            return Powers.GetDescription(ShownWeapon);
        }

        /// <summary>
        /// A description with the characters' current names, cut into lines no wider than Width.
        /// </summary>
        public List<string> GetDescriptionLines(string Description, int Width, GaijiTextStyle Style)
        {
            return Font.FitToWidth(CharacterNameTag.WriteNames(Description, ArrayMember), Width, Style);
        }

        /// <summary>
        /// Lines of a menu message (ClsMes), one under the other from X, Y.
        /// </summary>
        public void DrawLines(CustomSpriteBatch g, List<string> ListLine, int X, int Y)
        {
            for (int L = 0; L < ListLine.Count; ++L)
            {
                DrawText(g, ListLine[L], X, Y + L * GaijiFont.MenuStyle.CharHeight, GaijiFont.MenuStyle, FullIntensity);
            }
        }

        /// <summary>
        /// Lines of a menu message with the system window around them.
        /// </summary>
        public void DrawFramedLines(CustomSpriteBatch g, List<string> ListLine, int X, int Y)
        {
            DrawWindow(g, X - CentredWindowMarginX / 2, Y - CentredWindowMarginY / 2, GetWidestLine(ListLine) + CentredWindowMarginX,
                ListLine.Count * GaijiFont.MenuStyle.CharHeight + CentredWindowMarginY, FullIntensity);
            DrawLines(g, ListLine, X, Y);
        }

        /// <summary>
        /// DrawFramedLines in the middle of the screen.
        /// </summary>
        public void DrawCentredLines(CustomSpriteBatch g, List<string> ListLine)
        {
            DrawFramedLines(g, ListLine, ScreenWidth / 2 - GetWidestLine(ListLine) / 2, CentredWindowY - ListLine.Count * GaijiFont.MenuStyle.CharHeight / 2);
        }

        private int GetWidestLine(List<string> ListLine)
        {
            int Widest = 0;
            foreach (string ActiveLine in ListLine)
            {
                Widest = Math.Max(Widest, Font.MeasureWidth(ActiveLine, GaijiFont.MenuStyle));
            }

            return Widest;
        }

        /// <summary>
        /// The text of a menu's help window (CommonMenuMes2), which its 4 rows keep in their middle.
        /// </summary>
        public void DrawHelpLines(CustomSpriteBatch g, List<string> ListLine, int X, int Y, int Alpha)
        {
            GaijiTextStyle Style = GaijiFont.MenuStyle;
            int LineCount = Math.Min(ListLine.Count, HelpTextRows);
            int CentreY = Style.CharHeight * (HelpTextRows - LineCount) / 2;
            for (int L = 0; L < LineCount; ++L)
            {
                DrawText(g, ListLine[L], X, Y + CentreY + L * Style.CharHeight, Style, Alpha);
            }
        }

        /// <summary>
        /// MenuHelpWinDraw: a help window whose middle is Columns times 16 texels wide and Rows times 22 high, between edges 24 wide and
        /// 22 high, drawn at 100/128 of Alpha.
        /// </summary>
        public void DrawHelpWindow(CustomSpriteBatch g, int X, int Y, float Columns, float Rows, int Alpha)
        {
            int Width = HelpEdgeWidth * 2 + (int)(Columns * HelpColumnWidth);
            int Height = HelpEdgeHeight * 2 + (int)(Rows * HelpRowHeight);
            DrawWindow(g, X, Y, Width, Height, Alpha * HelpWindowAlpha / FullIntensity);
        }

        /// <summary>
        /// MyMenuHelpWinDraw: the dark rounded box of the stay frame sheet as a nine-slice, corners 16 by 14 and stretched middles.
        /// </summary>
        public void DrawWindow(CustomSpriteBatch g, int X, int Y, int Width, int Height, int Alpha)
        {
            Color WindowColor = GetAlpha(Alpha);
            int InnerWidth = Width - WindowCornerWidth * 2;
            int InnerHeight = Height - WindowCornerHeight * 2;
            int RightX = X + Width - WindowCornerWidth;
            int BottomY = Y + Height - WindowCornerHeight;

            DrawSprite(g, StayFrameSheet, X, Y, 0, 0, WindowCornerWidth, WindowCornerHeight, WindowColor);
            DrawStretchedSprite(g, StayFrameSheet, new Rectangle(X + WindowCornerWidth, Y, InnerWidth, WindowCornerHeight), WindowCornerWidth, 0, WindowMiddleWidth, WindowCornerHeight, WindowColor);
            DrawSprite(g, StayFrameSheet, RightX, Y, WindowCornerWidth + WindowMiddleWidth, 0, WindowCornerWidth, WindowCornerHeight, WindowColor);

            DrawStretchedSprite(g, StayFrameSheet, new Rectangle(X, Y + WindowCornerHeight, WindowCornerWidth, InnerHeight), 0, WindowCornerHeight, WindowCornerWidth, WindowMiddleHeight, WindowColor);
            DrawStretchedSprite(g, StayFrameSheet, new Rectangle(X + WindowCornerWidth, Y + WindowCornerHeight, InnerWidth, InnerHeight), WindowCornerWidth, WindowCornerHeight, WindowMiddleWidth, WindowMiddleHeight, WindowColor);
            DrawStretchedSprite(g, StayFrameSheet, new Rectangle(RightX, Y + WindowCornerHeight, WindowCornerWidth, InnerHeight), WindowCornerWidth + WindowMiddleWidth, WindowCornerHeight, WindowCornerWidth, WindowMiddleHeight, WindowColor);

            DrawSprite(g, StayFrameSheet, X, BottomY, 0, WindowCornerHeight + WindowMiddleHeight, WindowCornerWidth, WindowCornerHeight, WindowColor);
            DrawStretchedSprite(g, StayFrameSheet, new Rectangle(X + WindowCornerWidth, BottomY, InnerWidth, WindowCornerHeight), WindowCornerWidth, WindowCornerHeight + WindowMiddleHeight, WindowMiddleWidth, WindowCornerHeight, WindowColor);
            DrawSprite(g, StayFrameSheet, RightX, BottomY, WindowCornerWidth + WindowMiddleWidth, WindowCornerHeight + WindowMiddleHeight, WindowCornerWidth, WindowCornerHeight, WindowColor);
        }
    }
}
