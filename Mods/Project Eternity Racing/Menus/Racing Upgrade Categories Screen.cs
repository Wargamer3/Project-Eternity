using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The customization's 11_Customize_Parts, UPGRADES: the upgrade categories, Engines to Spoilers, with the craft's stats over its ship seen from
    /// its body view. A opens the chosen category's parts; B goes back to the customization.
    /// </summary>
    public sealed class RacingUpgradeCategoriesScreen : GameScreen
    {
        private const string HeadingText = "UPGRADES";

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private RacingCustomizeScene Scene;
        private RacingCraftStats CraftStats;
        private bool IsScreenAbove;

        public RacingUpgradeCategoriesScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;
            IsScreenAbove = false;
        }

        public override void Load()
        {
            List<string> ListLabel = new List<string>();
            foreach (RacingUpgradeCategory ListedCategory in Showroom.CustomizationCatalog.ListUpgradeCategory)
            {
                ListLabel.Add(ListedCategory.Label);
            }

            Scene = new RacingCustomizeScene(Showroom, HeadingText, ListLabel);
            ShowCraft();
        }

        private void ShowCraft()
        {
            Showroom.ShowView(Edit, RacingShipCameraView.Views.Body);
            CraftStats = new RacingCraftStats(Edit.Vehicle, Edit.Craft);
        }

        public override void Update(GameTime gameTime)
        {
            if (IsScreenAbove)
            {
                IsScreenAbove = false;
                ShowCraft();
                Scene.Activate();
            }

            Scene.Update(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Showroom.Sounds.PlaySceneOpened();
                IsScreenAbove = true;
                PushScreen(new RacingUpgradePartsScreen(Showroom, Edit, Showroom.CustomizationCatalog.ListUpgradeCategory[Scene.MenuList.SelectedIndex]));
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
            Scene.Draw(g, CraftStats, CraftStats);
        }
    }
}
