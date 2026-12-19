using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The garage's 11_Customize, CUSTOMIZATION, for one of the player's crafts: its ship seen from its class's body view, its stats, and Upgrades,
    /// Paint, Emblems and Done. Each of the first three opens its scene; Done saves the accepted changes to the craft's file and goes back.
    /// B goes back too, after 11_ShipSave when the accepted changes are not saved, as the original's IsShipDirty.
    /// </summary>
    public sealed class RacingCraftCustomizeScreen : GameScreen
    {
        private enum CustomizeChoices { Upgrades, Paint, Emblems, Done }

        private const string HeadingText = "CUSTOMIZATION";

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly List<CustomizeChoices> ListChoice;
        private RacingCustomizeScene Scene;
        private RacingCraftStats CraftStats;
        private bool IsScreenAbove;
        private bool IsSceneCovered;

        public RacingCraftCustomizeScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;

            ListChoice = new List<CustomizeChoices>();
            ListChoice.Add(CustomizeChoices.Upgrades);
            ListChoice.Add(CustomizeChoices.Paint);
            ListChoice.Add(CustomizeChoices.Emblems);
            ListChoice.Add(CustomizeChoices.Done);
            IsScreenAbove = false;
            IsSceneCovered = false;
        }

        public override void Load()
        {
            List<string> ListLabel = new List<string>();
            foreach (CustomizeChoices MenuChoice in ListChoice)
            {
                ListLabel.Add(MenuChoice.ToString());
            }

            Scene = new RacingCustomizeScene(Showroom, HeadingText, ListLabel);
            Showroom.Stage.ShowCraft(Edit.Vehicle, Edit.Craft, true);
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
                IsSceneCovered = false;
                ShowCraft();
                Scene.Activate();
            }

            Scene.Update(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                OpenChoice(ListChoice[Scene.MenuList.SelectedIndex]);
            }
            else if (InputHelper.InputCancelPressed())
            {
                if (Edit.HasChangesToSave())
                {
                    IsScreenAbove = true;
                    PushScreen(new RacingShipSavePopupScreen(Showroom, Edit, this));
                }
                else
                {
                    Showroom.Sounds.PlaySceneClosed();
                    RemoveScreen(this);
                }
            }
        }

        private void OpenChoice(CustomizeChoices Choice)
        {
            switch (Choice)
            {
                case CustomizeChoices.Upgrades:
                    OpenScene(new RacingUpgradeCategoriesScreen(Showroom, Edit));
                    break;

                case CustomizeChoices.Paint:
                    OpenScene(new RacingPaintScreen(Showroom, Edit));
                    break;

                case CustomizeChoices.Emblems:
                    OpenScene(new RacingEmblemSetsScreen(Showroom, Edit));
                    break;

                case CustomizeChoices.Done:
                    Edit.SaveChanges();
                    Showroom.Sounds.PlaySceneClosed();
                    RemoveScreen(this);
                    break;
            }
        }

        private void OpenScene(GameScreen ChoiceScreen)
        {
            Showroom.Sounds.PlaySceneOpened();
            IsScreenAbove = true;
            IsSceneCovered = true;
            PushScreen(ChoiceScreen);
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (IsSceneCovered)
            {
                return;
            }

            Showroom.DrawScene();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (IsSceneCovered)
            {
                return;
            }

            Scene.Draw(g, CraftStats, CraftStats);
        }
    }
}
