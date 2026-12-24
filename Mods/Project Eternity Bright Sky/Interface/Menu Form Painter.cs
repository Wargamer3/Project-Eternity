using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CMenuPosDataForm::MenuFormDrawNormal for the forms of a menu's scripts: each part in the order its script gave it, pictures from the
    /// sheets the menu loaded (with their shadows), numbers once the menu sets them, filled boxes, and the palette switches of clut_reload
    /// (MenuReloadCLUT: the darkened copy of a sheet for the parts after a switch to 0, the sheet's own after a switch to 1). The menu sets what
    /// changes from frame to frame: the numbers, the widths of its gauges, the parts it moved and the parts it hides.
    /// </summary>
    public class MenuFormPainter
    {
        public readonly MenuLayout Layout;
        public readonly Dictionary<string, int> DicNumberByPart;
        public readonly Dictionary<string, int> DicWidthByPart;
        public readonly Dictionary<string, Vector2> DicPlaceByPart;
        public readonly List<string> ListHiddenPart;

        /// <summary>
        /// The colours the menu gave parts in place of their scripts', in the game's scale (128 full).
        /// </summary>
        public readonly Dictionary<string, Color> DicColorByPart;

        /// <summary>
        /// The form's rgba[3], over the colours of its parts, 1 for a form fully there.
        /// </summary>
        public float Opacity;

        /// <summary>
        /// The frames the parts with a PARTVIBER have swayed, or NoSway to leave them at their places.
        /// </summary>
        public int SwayFrames;
        public const int NoSway = -1;

        private readonly BrightSky2Interface Interface;
        private readonly Dictionary<string, Texture2D> DicSheetByName;
        private readonly Dictionary<string, Texture2D> DicDarkenedSheetByName;
        private bool IsDarkened;

        public MenuFormPainter(BrightSky2Interface Interface, MenuLayout Layout)
        {
            this.Interface = Interface;
            this.Layout = Layout;
            DicNumberByPart = new Dictionary<string, int>();
            DicWidthByPart = new Dictionary<string, int>();
            DicPlaceByPart = new Dictionary<string, Vector2>();
            ListHiddenPart = new List<string>();
            DicColorByPart = new Dictionary<string, Color>();
            DicSheetByName = new Dictionary<string, Texture2D>();
            DicDarkenedSheetByName = new Dictionary<string, Texture2D>();
            IsDarkened = false;
            Opacity = 1f;
            SwayFrames = NoSway;
        }

        public void AddSheet(string SheetName, Texture2D Sheet)
        {
            DicSheetByName[SheetName] = Sheet;
        }

        /// <summary>
        /// The copy of a sheet the parts after a clut_reload to 0 are drawn from.
        /// </summary>
        public void AddDarkenedSheet(string SheetName, Texture2D Sheet)
        {
            DicDarkenedSheetByName[SheetName] = Sheet;
        }

        public Texture2D GetSheet(string SheetName)
        {
            Texture2D Sheet;
            if (IsDarkened && DicDarkenedSheetByName.TryGetValue(SheetName, out Sheet))
            {
                return Sheet;
            }

            if (DicSheetByName.TryGetValue(SheetName, out Sheet))
            {
                return Sheet;
            }

            return null;
        }

        /// <summary>
        /// The sheet and rectangle a TD entry names, or null when the menu has neither.
        /// </summary>
        public Texture2D GetPicture(string PictureName, out Rectangle Source)
        {
            string SheetName;
            if (!Layout.DicRectangleByName.TryGetValue(PictureName, out Source) || !Layout.DicSheetByName.TryGetValue(PictureName, out SheetName))
            {
                Source = Rectangle.Empty;
                return null;
            }

            return GetSheet(SheetName);
        }

        /// <summary>
        /// Where the part is in its form: the place the menu moved it to, or its script's.
        /// </summary>
        public Vector2 GetPartPlace(MenuFormPart ActivePart)
        {
            Vector2 Place;
            if (DicPlaceByPart.TryGetValue(ActivePart.Name, out Place))
            {
                return Place;
            }

            Place = new Vector2(ActivePart.X, ActivePart.Y);
            if (SwayFrames != NoSway && ActivePart.SwayFramesX != 0)
            {
                Place.X += ActivePart.SwayX * (float)Math.Cos(MathHelper.Pi / ActivePart.SwayFramesX * SwayFrames);
            }

            if (SwayFrames != NoSway && ActivePart.SwayFramesY != 0)
            {
                Place.Y += ActivePart.SwayY * (float)Math.Sin(MathHelper.Pi / ActivePart.SwayFramesY * SwayFrames);
            }

            return Place;
        }

        /// <summary>
        /// The width a picture part is drawn: its script's, or its picture's when the script gives none.
        /// </summary>
        public int GetPartWidth(MenuFormPart ActivePart)
        {
            if (ActivePart.Width >= 0)
            {
                return ActivePart.Width;
            }

            Rectangle Source;
            if (Layout.DicRectangleByName.TryGetValue(ActivePart.TextureName, out Source))
            {
                return Source.Width;
            }

            return 0;
        }

        /// <summary>
        /// The form's parts at Position plus each part's place, the shown ones in their script's order.
        /// </summary>
        public void DrawForm(CustomSpriteBatch g, MenuForm ActiveForm, Vector2 Position)
        {
            if (ActiveForm == null)
            {
                return;
            }

            IsDarkened = false;
            foreach (MenuFormPart ActivePart in ActiveForm.ListPart)
            {
                if (ListHiddenPart.Contains(ActivePart.Name))
                {
                    continue;
                }

                Vector2 Place = Position + GetPartPlace(ActivePart);
                int X = (int)Place.X;
                int Y = (int)Place.Y;
                switch (ActivePart.Kind)
                {
                    case MenuFormPart.PartKinds.Normal:
                    case MenuFormPart.PartKinds.Normal2:
                        DrawPicturePart(g, ActivePart, X, Y);
                        break;

                    case MenuFormPart.PartKinds.Number1:
                    case MenuFormPart.PartKinds.Number2:
                        DrawNumberPart(g, ActivePart, X, Y);
                        break;

                    case MenuFormPart.PartKinds.FillBox:
                        int BoxAlpha = Math.Min(255, ActivePart.PartColor.A * 255 / 128);
                        Interface.FillBox(g, X, Y, X + ActivePart.Width, Y + ActivePart.Height,
                            Color.FromNonPremultiplied(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B, BoxAlpha) * Opacity);
                        break;

                    case MenuFormPart.PartKinds.ClutReload:
                        IsDarkened = ActivePart.Info == 0;
                        break;
                }
            }

            IsDarkened = false;
        }

        private void DrawPicturePart(CustomSpriteBatch g, MenuFormPart ActivePart, int X, int Y)
        {
            Rectangle Source;
            Texture2D Sheet = GetPicture(ActivePart.TextureName, out Source);
            if (Sheet == null)
            {
                return;
            }

            int Width = Source.Width;
            int Height = Source.Height;
            if (ActivePart.Width >= 0)
            {
                Width = ActivePart.Width;
                Height = ActivePart.Height;
            }

            int SetWidth;
            if (DicWidthByPart.TryGetValue(ActivePart.Name, out SetWidth))
            {
                Width = SetWidth;
            }

            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            Color PartColor = BrightSkyInterface.GetColor(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B, ActivePart.PartColor.A) * Opacity;
            if (ActivePart.HasShadow)
            {
                Color Shadow = BrightSkyInterface.GetColor(0, 0, 0, ActivePart.PartColor.A / 3) * Opacity;
                g.Draw(Sheet, new Rectangle(X + ActivePart.ShadowOffset, Y + ActivePart.ShadowOffset, Width, Height), Source, Shadow);
            }

            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), Source, PartColor);
        }

        /// <summary>
        /// PrimDrawNumber: the digits right to left from X, each a step of the digit's width plus the part's own step apart; a number only
        /// shows once the menu sets it.
        /// </summary>
        private void DrawNumberPart(CustomSpriteBatch g, MenuFormPart ActivePart, int X, int Y)
        {
            int Value;
            Rectangle Source;
            Texture2D Sheet = GetPicture(ActivePart.TextureName, out Source);
            if (Sheet == null || !DicNumberByPart.TryGetValue(ActivePart.Name, out Value) || Value < 0)
            {
                return;
            }

            int Step = Source.Width + ActivePart.Width;
            int DigitCount = Math.Max(1, Value.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
            int Padding = -1;
            int Alignment = ActivePart.Info;
            if (ActivePart.Kind == MenuFormPart.PartKinds.Number2)
            {
                // SetMenuDrawNumberKeta: zeros up to the part's count of digits.
                Padding = ActivePart.Info;
                DigitCount = Math.Max(DigitCount, Padding);
                Alignment = 0;
            }

            int PutX = X;
            int PutY = Y;
            if (Alignment == 1)
            {
                PutX = (int)(PutX + 0.5f * Step * (DigitCount - 1));
            }

            if (Alignment == 2)
            {
                if (Padding < 0)
                {
                    PutX += Step * (DigitCount - 1);
                }
                else
                {
                    PutX += Step * (Padding - 1);
                }
            }

            Color PartColor;
            if (!DicColorByPart.TryGetValue(ActivePart.Name, out PartColor))
            {
                PartColor = ActivePart.PartColor;
            }

            Color DigitColor = BrightSkyInterface.GetColor(PartColor.R, PartColor.G, PartColor.B, PartColor.A) * Opacity;
            int Remaining = Value;
            for (int D = 0; D < DigitCount; ++D)
            {
                PutX -= Step;
                Rectangle DigitSource = new Rectangle(Source.X + Source.Width * (Remaining % 10), Source.Y, Source.Width, Source.Height);
                g.Draw(Sheet, new Rectangle(PutX, PutY, Source.Width, Source.Height), DigitSource, DigitColor);
                PutY -= ActivePart.Height;
                Remaining /= 10;
            }
        }
    }
}
