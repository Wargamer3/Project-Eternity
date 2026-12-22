using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class AIStrategyScreen : GameScreen
    {
        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntOxanimumRegularSmall;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Bot EditedBot;
        private readonly string PageTitle;
        private readonly List<AIStrategySetting> ListSetting;

        private LobbyMenuList SettingList;

        public AIStrategyScreen(Bot EditedBot, string PageTitle, List<AIStrategySetting> ListSetting)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.EditedBot = EditedBot;
            this.PageTitle = PageTitle;
            this.ListSetting = ListSetting;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumRegularSmall = Content.Load<SpriteFont>("Fonts/Oxanium Regular Small");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            SettingList = new LobbyMenuList(sprFrameTop, fntOxanimumRegularSmall);
            FillSettingRows();
        }

        private void FillSettingRows()
        {
            PlayerCharacterAIParameters Parameters = EditedBot.Character.PlayerCharacterAIParameter;
            SettingList.ListRow.Clear();
            foreach (AIStrategySetting ListedSetting in ListSetting)
            {
                SettingList.ListRow.Add(ListedSetting.Label + "   " + Parameters.GetSetting(ListedSetting.Setting));
            }

            SettingList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            SettingList.Update(gameTime);

            if (SettingList.CursorIndex < ListSetting.Count)
            {
                UpdateSelectedSetting(ListSetting[SettingList.CursorIndex]);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                RemoveScreen(this);
            }

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void UpdateSelectedSetting(AIStrategySetting SelectedSetting)
        {
            PlayerCharacterAIParameters Parameters = EditedBot.Character.PlayerCharacterAIParameter;
            byte Value = Parameters.GetSetting(SelectedSetting.Setting);

            if (InputHelper.InputLeftPressed() && Value > AIStrategySetting.MinimumValue)
            {
                Parameters.SetSetting(SelectedSetting.Setting, (byte)(Value - 1));
                FillSettingRows();
            }
            else if (InputHelper.InputRightPressed() && Value < SelectedSetting.MaximumValue)
            {
                Parameters.SetSetting(SelectedSetting.Setting, (byte)(Value + 1));
                FillSettingRows();
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "AI EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            g.DrawStringMiddleAligned(fntMenuText, EditedBot.Name + "/" + PageTitle, new Vector2(Constants.Width / 2, (int)(80 * Ratio)), ColorText);

            SettingList.Draw(g);

            string HelpText = "Return to AI editing";
            if (SettingList.CursorIndex < ListSetting.Count)
            {
                AIStrategySetting SelectedSetting = ListSetting[SettingList.CursorIndex];
                DrawSettingInformation(g, SelectedSetting);
                HelpText = SelectedSetting.LowText + " " + AIStrategySetting.MinimumValue + " - " + SelectedSetting.MaximumValue + " " + SelectedSetting.HighText;
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            float HintX = SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);
            g.DrawStringRightAligned(fntMenuText, "Left/Right Adjust", new Vector2(HintX - 30 * Ratio, (int)(2018 * Ratio)), ColorText);
        }

        private void DrawSettingInformation(CustomSpriteBatch g, AIStrategySetting SelectedSetting)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;

            int OffsetX = (int)(2750 * Ratio);
            int OffsetY = (int)(400 * Ratio);
            int InformationWidth = (int)(792 * Ratio);
            byte Value = EditedBot.Character.PlayerCharacterAIParameter.GetSetting(SelectedSetting.Setting);

            g.Draw(sprExtraFrame, new Vector2(OffsetX, OffsetY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);

            int DrawX = OffsetX;
            int DrawY = OffsetY + (int)(50 * Ratio);
            g.DrawString(fntMenuText, "Algorithm Parameters", new Vector2(DrawX + 10, DrawY - 20), ColorText);
            DrawY += (int)(20 * Ratio);
            g.DrawString(fntMenuText, SelectedSetting.Category, new Vector2(DrawX + 15, DrawY), ColorText);
            DrawX = OffsetX + (int)(82 * Ratio);
            DrawY += (int)(80 * Ratio);
            g.DrawLine(sprPixel, new Vector2(DrawX + 10, DrawY), new Vector2(DrawX + InformationWidth - 20, DrawY), ColorText);
            DrawY += (int)(30 * Ratio);

            float TextX = DrawX + 25;
            float TextWidth = OffsetX + 800 * Ratio - TextX;
            g.DrawString(fntMenuText, FitTextToWidth(fntMenuText, SelectedSetting.Label, TextWidth), new Vector2(TextX, DrawY), ColorText);
            DrawY += (int)(200 * Ratio);

            g.DrawString(fntMenuText, SelectedSetting.LowText, new Vector2(TextX, DrawY), ColorText);
            g.DrawStringRightAligned(fntMenuText, SelectedSetting.HighText, new Vector2(TextX + TextWidth, DrawY), ColorText);
            DrawY += (int)(70 * Ratio);

            float StepWidth = TextWidth / SelectedSetting.MaximumValue;
            for (int V = AIStrategySetting.MinimumValue; V <= SelectedSetting.MaximumValue; ++V)
            {
                Rectangle StepBox = new Rectangle((int)(TextX + (V - 1) * StepWidth), DrawY, (int)(StepWidth - 6 * Ratio), (int)(40 * Ratio));
                Color StepColor = Color.FromNonPremultiplied(180, 180, 180, 255);
                if (V <= Value)
                {
                    StepColor = ColorText;
                }

                g.Draw(sprPixel, StepBox, null, StepColor, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
            }

            DrawY += (int)(70 * Ratio);
            g.DrawStringMiddleAligned(fntMenuText, Value.ToString(), new Vector2(TextX + TextWidth / 2, DrawY), ColorText);
        }
    }
}
