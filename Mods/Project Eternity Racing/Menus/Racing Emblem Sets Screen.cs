using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The customization's 11_Customize_Decals, EMBLEMS: the emblem sets the career opened in a menu list over the ship seen from its front view, without the
    /// scene's stats, which it hides. A opens the chosen set's emblems, when the career opened one; B goes back to the customization.
    /// </summary>
    public sealed class RacingEmblemSetsScreen : GameScreen
    {
        private const string HeadingText = "EMBLEMS";

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly List<RacingEmblemSet> ListShownSet;
        private RacingMenuList MenuList;
        private RacingMenuButtonBar ButtonBar;
        private bool IsScreenAbove;

        public RacingEmblemSetsScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;

            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            ListShownSet = new List<RacingEmblemSet>();
            IsScreenAbove = false;
        }

        public override void Load()
        {
            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            List<RacingEmblemSet> ListEmblemSet = Showroom.CustomizationCatalog.ListEmblemSet;
            for (int S = 0; S < ListEmblemSet.Count; ++S)
            {
                if (Showroom.Progress.IsUnlocked(RacingCareerUnlock.EmblemSetsCategory, S))
                {
                    ListShownSet.Add(ListEmblemSet[S]);
                    ListEntry.Add(new RacingMenuEntry(ListEmblemSet[S].Name, true, null));
                }
            }

            MenuList = new RacingMenuList(ListEntry, RacingMenuFrame.MenuRegion);

            List<RacingMenuButtonHint> ListHint = new List<RacingMenuButtonHint>();
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListHint);

            Showroom.ShowView(Edit, RacingShipCameraView.Views.Front);
        }

        public override void Update(GameTime gameTime)
        {
            if (IsScreenAbove)
            {
                IsScreenAbove = false;
                Showroom.ShowView(Edit, RacingShipCameraView.Views.Front);
                SceneFadeIn.Restart();
            }

            Showroom.Update(gameTime);
            SceneFadeIn.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            int Direction = MenuList.UpdateSelection();
            if (Direction != 0)
            {
                Showroom.Sounds.PlayListMove(Direction);
            }

            if (InputHelper.InputConfirmPressed() && MenuList.HasEntries())
            {
                InputHelper.ResetState();
                Showroom.Sounds.PlaySceneOpened();
                IsScreenAbove = true;
                PushScreen(new RacingEmblemsScreen(Showroom, Edit, ListShownSet[MenuList.SelectedIndex]));
            }
            else if (InputHelper.InputCancelPressed())
            {
                Showroom.Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (!IsOnTop)
            {
                return;
            }

            Showroom.DrawScene();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Showroom.BeginDraw(g);
            float Opacity = SceneFadeIn.GetOpacity();
            Showroom.DrawHeading(g, HeadingText, Opacity);
            MenuList.Draw(g, Showroom.Art, Opacity);
            ButtonBar.Draw(g, Showroom.Art, 1f);
            Showroom.EndDraw(g);
        }
    }
}
