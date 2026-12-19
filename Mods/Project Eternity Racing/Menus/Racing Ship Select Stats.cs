using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The craft selection's Stats panel: the stats window behind six labels in regular_wide at 0.3, right-aligned and centred in their boxes, each
    /// with its progress bar to its right, from 0 to 100: the bar's base, its fill stretched over the value's share of the bar, and the base again over
    /// them. The children's places are shares of their owner's, their right and bottom values its width and height.
    /// While a part is tried in the garage, each stat compares the tried craft's value with the craft's, as 11_Customize_Parts' Plus and Minus bars:
    /// a gain shows the plus fill up to the tried value under the craft's fill, a loss the minus fill up to the craft's value under the tried one.
    /// </summary>
    public class RacingShipSelectStats
    {
        private const float PanelLeft = 0.65f * 1280f;
        private const float PanelTop = 0.18889f * 720f;
        private const float PanelWidth = (0.90625f - 0.65f) * 1280f;
        private const float PanelHeight = (0.38889f - 0.18889f) * 720f;
        private const float LabelLeftShare = 0.20123f;
        private const float LabelWidthShare = 0.29077f;
        private const float LabelHeightShare = 0.16875f;
        private const float LabelTextScale = 0.3f;
        private const float BarLeftShare = 1.13631f;
        private const float BarTopShare = 0.12199f;
        private const float BarWidthShare = 1.3421f;
        private const float BarHeightShare = 0.65041f;
        private const float MaxStatValue = 100f;

        private readonly List<string> ListLabel;
        private readonly List<float> ListLabelTopShare;

        public RacingShipSelectStats()
        {
            ListLabel = new List<string>();
            ListLabelTopShare = new List<float>();

            AddLabel("Top Speed", 0.07517f);
            AddLabel("Acceleration", 0.21365f);
            AddLabel("Handling", 0.35213f);
            AddLabel("Braking", 0.49059f);
            AddLabel("Mass", 0.62911f);
            AddLabel("Strength", 0.76757f);
        }

        private void AddLabel(string Label, float TopShare)
        {
            ListLabel.Add(Label);
            ListLabelTopShare.Add(TopShare);
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, RacingCraftStats ShownStats, float Opacity)
        {
            DrawComparison(g, Art, ShownStats, ShownStats, Opacity);
        }

        public void DrawComparison(CustomSpriteBatch g, RacingMenuArt Art, RacingCraftStats CraftStats, RacingCraftStats TriedStats, float Opacity)
        {
            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, Art.sprStatsWindow, new Rectangle(0, 0, Art.sprStatsWindow.Width, Art.sprStatsWindow.Height), PanelLeft - 0.09756f * PanelWidth,
                PanelTop - 0.08333f * PanelHeight, PanelLeft + (1.12194f - 0.09756f) * PanelWidth, PanelTop + (1.19444f - 0.08333f) * PanelHeight, 0f, Opacity);

            List<int> ListCraftValue = GetListValue(CraftStats);
            List<int> ListTriedValue = GetListValue(TriedStats);

            float LabelWidth = LabelWidthShare * PanelWidth;
            float LabelHeight = LabelHeightShare * PanelHeight;
            float LabelLeft = PanelLeft + LabelLeftShare * PanelWidth;
            float TextHeight = LabelTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            for (int L = 0; L < ListLabel.Count; ++L)
            {
                float LabelTop = PanelTop + ListLabelTopShare[L] * PanelHeight;
                float TextWidth = RaceHudLayout.GetReferenceTextWidth(Art.RegularFont, ListLabel[L], TextHeight);
                Art.UseText(RacingMenuTextMaterial.Plain);
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListLabel[L], new Vector2(LabelLeft + LabelWidth - TextWidth, LabelTop + (LabelHeight - TextHeight) * 0.5f), TextHeight, Color.White * Opacity);

                float BarLeft = LabelLeft + BarLeftShare * LabelWidth;
                float BarTop = LabelTop + BarTopShare * LabelHeight;
                DrawBar(g, Art, BarLeft, BarTop, BarLeft + BarWidthShare * LabelWidth, BarTop + BarHeightShare * LabelHeight, ListCraftValue[L], ListTriedValue[L], Opacity);
            }
        }

        private static List<int> GetListValue(RacingCraftStats ShownStats)
        {
            List<int> ListValue = new List<int>();
            ListValue.Add(ShownStats.TopSpeed);
            ListValue.Add(ShownStats.Acceleration);
            ListValue.Add(ShownStats.Handling);
            ListValue.Add(ShownStats.Braking);
            ListValue.Add(ShownStats.Mass);
            ListValue.Add(ShownStats.Strength);
            return ListValue;
        }

        private static void DrawBar(CustomSpriteBatch g, RacingMenuArt Art, float Left, float Top, float Right, float Bottom, int CraftValue, int TriedValue, float Opacity)
        {
            Rectangle BaseSource = new Rectangle(0, 0, Art.sprStatBarBase.Width, Art.sprStatBarBase.Height);
            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, Art.sprStatBarBase, BaseSource, Left, Top, Right, Bottom, 0f, Opacity);
            if (TriedValue > CraftValue)
            {
                DrawFill(g, Art.sprStatBarPlus, Left, Top, Right, Bottom, TriedValue, Opacity);
            }
            else if (TriedValue < CraftValue)
            {
                DrawFill(g, Art.sprStatBarMinus, Left, Top, Right, Bottom, CraftValue, Opacity);
            }

            DrawFill(g, Art.sprStatBarFill, Left, Top, Right, Bottom, MathHelper.Min(CraftValue, TriedValue), Opacity);
            RacingMenuArt.DrawFaces(g, Art.sprStatBarBase, BaseSource, Left, Top, Right, Bottom, 0f, Opacity);
        }

        private static void DrawFill(CustomSpriteBatch g, Texture2D sprFill, float Left, float Top, float Right, float Bottom, int Value, float Opacity)
        {
            float FillShare = MathHelper.Clamp(Value / MaxStatValue, 0f, 1f);
            if (FillShare > 0f)
            {
                RacingMenuArt.DrawFaces(g, sprFill, new Rectangle(0, 0, sprFill.Width, sprFill.Height), Left, Top, Left + (Right - Left) * FillShare, Bottom, 0f, Opacity);
            }
        }
    }
}
