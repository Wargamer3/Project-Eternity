using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The customization's 11_Customize_Paint, PAINT, over the ship seen whole: the paint type's name centred over the swatches, between LB and RB,
    /// and the type's swatches, the original's PaintSelect drawn as FIUIPaintSelectPresenter does, 32 pixel swatches in rows from 0.14531, 0.26537
    /// of the screen as wide as its 0.3974, the chosen one under the selection marker of the gloss sheet. LB and RB go through the paint types, the
    /// arrows through the swatches, and each choice paints the craft at once. A accepts the paint; B goes back, after 11_KeepChanges when another
    /// paint is on. The scene lists the paints of the paint sets the career opened, and the paint types that have some; with none opened,
    /// it lists nothing and A only closes it, as an empty list submits nothing.
    /// </summary>
    public sealed class RacingPaintScreen : GameScreen
    {
        private const string HeadingText = "PAINT";
        private const string MarkerSheetPath = "Racing/Menus/Gloss Paints";
        private const float SwatchSize = 32f;
        private const float GridLeft = 0.14531f * 1280f;
        private const float GridTop = 0.26537f * 720f;
        private const float GridRight = 0.3974f * 1280f;
        private const float TypeLeft = 186f;
        private const float TypeTop = 0.19861f * 720f;
        private const float TypeRight = 508.66635f;
        private const float TypeBottom = 0.25417f * 720f;
        private const float TypeTextScale = 0.5f;

        private static readonly Rectangle MarkerSource = new Rectangle(224, 224, 32, 32);

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly int SwatchesPerRow;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly List<RacingPaintType> ListShownType;
        private List<RacingPaintSwatch> ListShownPaint;
        private RacingMenuButtonBar ButtonBar;
        private Texture2D sprMarkerSheet;
        private int PaintTypeIndex;
        private int PaintIndex;

        public RacingPaintScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;

            SwatchesPerRow = (int)((GridRight - GridLeft) / SwatchSize);
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            ListShownType = new List<RacingPaintType>();
            ListShownPaint = new List<RacingPaintSwatch>();
            PaintTypeIndex = 0;
            PaintIndex = 0;
        }

        public override void Load()
        {
            sprMarkerSheet = Content.Load<Texture2D>(MarkerSheetPath);

            List<RacingMenuButtonHint> ListHint = new List<RacingMenuButtonHint>();
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListHint);

            foreach (RacingPaintType OfferedType in Showroom.CustomizationCatalog.ListPaintType)
            {
                List<RacingPaintSwatch> ListUnlockedPaint = OfferedType.GetListUnlockedPaint(Showroom.Progress);
                for (int P = 0; P < ListUnlockedPaint.Count; ++P)
                {
                    if (ListUnlockedPaint[P].IsWornBy(Edit.Craft.Paint))
                    {
                        PaintTypeIndex = ListShownType.Count;
                        PaintIndex = P;
                    }
                }

                if (ListUnlockedPaint.Count > 0)
                {
                    ListShownType.Add(OfferedType);
                }
            }

            if (ListShownType.Count > 0)
            {
                ListShownPaint = ListShownType[PaintTypeIndex].GetListUnlockedPaint(Showroom.Progress);
            }

            Showroom.ShowView(Edit, RacingShipCameraView.Views.Overview);
        }

        public override void Update(GameTime gameTime)
        {
            Showroom.Update(gameTime);
            SceneFadeIn.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            UpdatePaintType();
            UpdateSwatch();

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Edit.AcceptChanges();
                Showroom.Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
            else if (InputHelper.InputCancelPressed())
            {
                if (Edit.HasChangesToAccept())
                {
                    PushScreen(new RacingKeepChangesPopupScreen(Showroom, Edit, this));
                }
                else
                {
                    Showroom.Sounds.PlaySceneClosed();
                    RemoveScreen(this);
                }
            }
        }

        /// <summary>
        /// LB and RB choose the paint type before or after, round the types, keeping the swatch's place within the new type's.
        /// </summary>
        private void UpdatePaintType()
        {
            int Direction = 0;
            if (InputHelper.InputLButtonPressed())
            {
                Direction = -1;
            }
            else if (InputHelper.InputRButtonPressed())
            {
                Direction = 1;
            }

            if (Direction == 0 || ListShownType.Count == 0)
            {
                return;
            }

            int PaintTypeCount = ListShownType.Count;
            PaintTypeIndex = (PaintTypeIndex + Direction + PaintTypeCount) % PaintTypeCount;
            ListShownPaint = ListShownType[PaintTypeIndex].GetListUnlockedPaint(Showroom.Progress);
            if (PaintIndex >= ListShownPaint.Count)
            {
                PaintIndex = ListShownPaint.Count - 1;
            }

            Showroom.Sounds.PlayListMove(Direction);
            PaintCraft();
        }

        /// <summary>
        /// The arrows move the chosen swatch in the grid, round its rows and columns.
        /// </summary>
        private void UpdateSwatch()
        {
            int PaintCount = ListShownPaint.Count;
            if (PaintCount == 0)
            {
                return;
            }

            int Move = 0;
            if (InputHelper.InputLeftPressed())
            {
                Move = -1;
            }
            else if (InputHelper.InputRightPressed())
            {
                Move = 1;
            }
            else if (InputHelper.InputUpPressed())
            {
                Move = -SwatchesPerRow;
            }
            else if (InputHelper.InputDownPressed())
            {
                Move = SwatchesPerRow;
            }

            if (Move == 0)
            {
                return;
            }

            PaintIndex = ((PaintIndex + Move) % PaintCount + PaintCount) % PaintCount;
            if (Move < 0)
            {
                Showroom.Sounds.PlayListMove(-1);
            }
            else
            {
                Showroom.Sounds.PlayListMove(1);
            }

            PaintCraft();
        }

        private void PaintCraft()
        {
            ListShownPaint[PaintIndex].ApplyTo(Edit.Craft.Paint);
            Showroom.ShowEditedCraft(Edit);
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            Showroom.DrawScene();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Showroom.BeginDraw(g);
            float Opacity = SceneFadeIn.GetOpacity();
            Showroom.DrawHeading(g, HeadingText, Opacity);
            if (ListShownType.Count > 0)
            {
                DrawPaintType(g, Opacity);
            }

            Showroom.Art.UsePicture();
            for (int P = 0; P < ListShownPaint.Count; ++P)
            {
                float SwatchLeft = GridLeft + (P % SwatchesPerRow) * SwatchSize;
                float SwatchTop = GridTop + (P / SwatchesPerRow) * SwatchSize;
                RacingPaintSwatch DrawnPaint = ListShownPaint[P];
                RacingMenuArt.DrawFaces(g, DrawnPaint.sprSheet, DrawnPaint.SwatchSource, SwatchLeft, SwatchTop, SwatchLeft + SwatchSize, SwatchTop + SwatchSize, 0f, Opacity);
                if (P == PaintIndex)
                {
                    RacingMenuArt.DrawFaces(g, sprMarkerSheet, MarkerSource, SwatchLeft, SwatchTop, SwatchLeft + SwatchSize, SwatchTop + SwatchSize, 0f, Opacity);
                }
            }

            ButtonBar.Draw(g, Showroom.Art, 1f);
            Showroom.EndDraw(g);
        }

        /// <summary>
        /// The PaintType label, centred over the swatches, with LB against its left and RB from its right, inline buttons of the skin's default text
        /// style, centred on the label.
        /// </summary>
        private void DrawPaintType(CustomSpriteBatch g, float Opacity)
        {
            SpriteFont Font = Showroom.Art.RegularFont;
            Texture2D sprButtons = Showroom.Art.sprControllerButtons;
            float TextHeight = TypeTextScale * RaceHudLayout.GetCellHeight(Font);
            Vector2 TypeCentre = new Vector2((TypeLeft + TypeRight) / 2f, (TypeTop + TypeBottom) / 2f);
            Showroom.Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawCenteredText(g, Font, ListShownType[PaintTypeIndex].Name, TypeCentre, TextHeight, Color.White * Opacity);

            Rectangle LeftSource = RacingMenuArt.GetSourceRectangle(sprButtons, 0f, 0.5f, 0.125f, 0.5f);
            Rectangle RightSource = RacingMenuArt.GetSourceRectangle(sprButtons, 0.125f, 0.5f, 0.125f, 0.5f);
            float IconHeight = RacingMenuButtonHint.PaletteIconHeight;
            float IconWidth = IconHeight * LeftSource.Width / LeftSource.Height;
            float IconTop = TypeCentre.Y - IconHeight / 2f;
            Showroom.Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, sprButtons, LeftSource, TypeLeft - IconWidth, IconTop, TypeLeft, IconTop + IconHeight, 0f, Opacity);
            RacingMenuArt.DrawFaces(g, sprButtons, RightSource, TypeRight, IconTop, TypeRight + IconWidth, IconTop + IconHeight, 0f, Opacity);
        }
    }
}
