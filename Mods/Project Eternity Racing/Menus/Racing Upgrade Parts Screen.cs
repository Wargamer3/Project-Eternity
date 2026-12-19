using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A category's parts, as the original's 11_Customize_Engine and the other categories' scenes: the vehicle's parts of the category that the
    /// career opened, from the craft's, over the ship seen from the category's view. Moving through the list puts the part on the craft at once, its front placing the
    /// decal, and the stats compare it with the craft as accepted, with their Plus and Minus bars. A accepts the part; B goes back, after
    /// 11_KeepChanges when another part is on.
    /// </summary>
    public sealed class RacingUpgradePartsScreen : GameScreen
    {
        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly RacingUpgradeCategory Category;
        private List<int> ListShownPartIndex;
        private RacingCustomizeScene Scene;
        private RacingCraftStats CraftStats;
        private RacingCraftStats TriedStats;

        public RacingUpgradePartsScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit, RacingUpgradeCategory Category)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;
            this.Category = Category;
        }

        public override void Load()
        {
            ListShownPartIndex = Category.GetListUnlockedPartIndex(Edit.Vehicle, Showroom.Progress);
            List<string> ListPartLabel = Category.GetListPartLabel(Edit.Vehicle);
            List<string> ListShownLabel = new List<string>();
            foreach (int ShownPartIndex in ListShownPartIndex)
            {
                ListShownLabel.Add(ListPartLabel[ShownPartIndex]);
            }

            Scene = new RacingCustomizeScene(Showroom, Category.Title, ListShownLabel);
            int CraftPartIndex = Category.GetCraftPartIndex(Edit.Vehicle, Edit.Craft);
            if (ListShownPartIndex.Contains(CraftPartIndex))
            {
                Scene.MenuList.SelectEntry(ListShownPartIndex.IndexOf(CraftPartIndex));
            }

            Showroom.ShowView(Edit, Category.View);
            CraftStats = new RacingCraftStats(Edit.Vehicle, Edit.Craft);
            TriedStats = CraftStats;
        }

        public override void Update(GameTime gameTime)
        {
            int Direction = Scene.Update(gameTime);
            if (Direction != 0)
            {
                Category.SetCraftPart(Edit.Vehicle, Edit.Craft, ListShownPartIndex[Scene.MenuList.SelectedIndex]);
                Edit.PlaceDecal();
                Showroom.ShowEditedCraft(Edit);
                TriedStats = new RacingCraftStats(Edit.Vehicle, Edit.Craft);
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

        public override void BeginDraw(CustomSpriteBatch g)
        {
            Showroom.DrawScene();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Scene.Draw(g, CraftStats, TriedStats);
        }
    }
}
