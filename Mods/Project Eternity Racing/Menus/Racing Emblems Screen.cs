using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An emblem set's emblems, the original's DecalSelect of 11_Customize_Decals: a row of tiles from 0.29766, 0.69861 to 0.72734, 0.87639 of
    /// the screen, the no emblem tile first, then the set's emblems, each in DecalBox_Mike_Mat, over the ship seen from its front view. Moving
    /// through the row puts the emblem on the craft at once, placed by its front, or takes it off. A accepts the emblem; B goes back, after
    /// 11_KeepDecal when another emblem is on.
    /// </summary>
    public sealed class RacingEmblemsScreen : GameScreen
    {
        private const string HeadingText = "EMBLEMS";

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly RacingEmblemSet EmblemSet;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingShipSelectTiles Tiles;
        private RacingMenuButtonBar ButtonBar;

        public RacingEmblemsScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit, RacingEmblemSet EmblemSet)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;
            this.EmblemSet = EmblemSet;

            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            Tiles = new RacingShipSelectTiles(0.29766f, 0.69861f, 0.72734f, 0.87639f, true);
        }

        public override void Load()
        {
            List<RacingMenuButtonHint> ListHint = new List<RacingMenuButtonHint>();
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListHint);

            List<Texture2D> ListPicture = new List<Texture2D>();
            ListPicture.Add(Showroom.Art.sprNoEmblem);
            ListPicture.AddRange(EmblemSet.LoadEmblems(Content));

            int SelectedIndex = 0;
            for (int E = 0; E < EmblemSet.ListEmblemPath.Count; ++E)
            {
                if (EmblemSet.ListEmblemPath[E] == Edit.Craft.Paint.DecalPath)
                {
                    SelectedIndex = E + 1;
                }
            }

            Tiles.SetEmblems(ListPicture, SelectedIndex);
        }

        public override void Update(GameTime gameTime)
        {
            Showroom.Update(gameTime);
            SceneFadeIn.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            int Direction = Tiles.UpdateSelection();
            if (Direction != 0)
            {
                Showroom.Sounds.PlayListMove(Direction);
                PutEmblem();
            }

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
        /// Puts the chosen emblem on the craft, placed by its front, or none from the first tile.
        /// </summary>
        private void PutEmblem()
        {
            if (Tiles.SelectedIndex == 0)
            {
                Edit.Craft.Paint.DecalPath = "";
            }
            else
            {
                Edit.Craft.Paint.DecalPath = EmblemSet.ListEmblemPath[Tiles.SelectedIndex - 1];
            }

            Edit.PlaceDecal();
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
            Tiles.Draw(g, Showroom.Art, Opacity, 0f);
            ButtonBar.Draw(g, Showroom.Art, 1f);
            Showroom.EndDraw(g);
        }
    }
}
