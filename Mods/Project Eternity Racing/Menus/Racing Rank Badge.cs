using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The Rank panel of the result scenes: a rank in Numbers_wide at 0.85 of its cells, centred in RaceRank, and its suffix, ST, ND, RD or TH as the
    /// General strings write it, at 0.5 of the regular font's cells centred in NumberSuffix, docked on the rank's right part. The first three ranks
    /// are in Text_Glow_Gold, Silver and Bronze. In the series' result scenes, 16_SeriesResult and Podium_Overlay, the panel is 184 by 144 pixels,
    /// the player's name in Text_Glow_Blue is centred under it in Player1 and the combat champion's line under the name, with the combat point's icon.
    /// The race's result scenes and the two players' series scenes, 16_SeriesResult_2p and Podium_Overlay_2p, place their widgets themselves; the
    /// second player's name is in Text_Glow_Red.
    /// </summary>
    public static class RacingRankBadge
    {
        public const float PanelWidth = 184f;
        public const float PanelHeight = 144f;
        private const float RankTextScale = 0.85f;
        private const float SuffixTextScale = 0.5f;
        private const float NameTextScale = 0.6f;
        private const float CombatTextScale = 0.4f;
        private const float RankLeft = 0.09239f * PanelWidth;
        private const float RankTop = 0.23879f * PanelHeight;
        private const float RankWidth = 0.64131f * PanelWidth;
        private const float RankHeight = 0.71347f * PanelHeight;
        private const float SuffixLeft = RankLeft + 0.76271f * RankWidth;
        private const float SuffixTop = RankTop + 0.2044f * RankHeight;
        private const float SuffixWidth = 0.50847f * RankWidth;
        private const float SuffixHeight = 0.30728f * RankHeight;
        private const float NameLeft = -0.7174f * PanelWidth;
        private const float NameTop = 0.97219f * PanelHeight;
        private const float NameWidth = 2.43479f * PanelWidth;
        private const float NameHeight = 0.44444f * PanelHeight;
        private const float CombatTop = 1.29166f * PanelHeight;
        private const float CombatHeight = 0.27778f * PanelHeight;
        private const string CombatChampionText = "Combat Champion!";

        /// <summary>
        /// The Icon_CombatPoint part of the button icons picture: its left, top, width and height in shares of the picture.
        /// </summary>
        private static readonly Vector4 CombatIconCoordinates = new Vector4(0.375f, 0.5f, 0.125f, 0.5f);

        /// <summary>
        /// The rank in a series' result panel of 184 by 144 pixels.
        /// </summary>
        public static void DrawRank(CustomSpriteBatch g, RacingMenuArt Art, Vector2 PanelTopLeft, int Rank, float Opacity)
        {
            Vector2 RankCentre = PanelTopLeft + new Vector2(RankLeft + RankWidth / 2f, RankTop + RankHeight / 2f);
            Vector2 SuffixCentre = PanelTopLeft + new Vector2(SuffixLeft + SuffixWidth / 2f, SuffixTop + SuffixHeight / 2f);
            DrawRankAt(g, Art, RankCentre, SuffixCentre, Rank, Opacity);
        }

        /// <summary>
        /// The rank centred on RankCentre and its suffix centred on SuffixCentre, the centres of a scene's RaceRank and NumberSuffix.
        /// </summary>
        public static void DrawRankAt(CustomSpriteBatch g, RacingMenuArt Art, Vector2 RankCentre, Vector2 SuffixCentre, int Rank, float Opacity)
        {
            Art.UseText(GetRankMaterial(Rank));
            float RankTextHeight = RankTextScale * RaceHudLayout.GetCellHeight(Art.NumbersFont);
            RaceHudLayout.DrawCenteredText(g, Art.NumbersFont, Rank.ToString(), RankCentre, RankTextHeight, Color.White * Opacity);

            float SuffixTextHeight = SuffixTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, GetRankSuffix(Rank), SuffixCentre, SuffixTextHeight, Color.White * Opacity);
        }

        public static void DrawName(CustomSpriteBatch g, RacingMenuArt Art, Vector2 PanelTopLeft, string PilotName, float Opacity)
        {
            Vector2 NameCentre = PanelTopLeft + new Vector2(NameLeft + NameWidth / 2f, NameTop + NameHeight / 2f);
            DrawNameAt(g, Art, NameCentre, PilotName, RacingMenuTextMaterial.GlowBlue, Opacity);
        }

        /// <summary>
        /// The player's name, in its player's highlight, centred on NameCentre.
        /// </summary>
        public static void DrawNameAt(CustomSpriteBatch g, RacingMenuArt Art, Vector2 NameCentre, string PilotName, RacingMenuTextMaterial NameMaterial, float Opacity)
        {
            Art.UseText(NameMaterial);
            float NameTextHeight = NameTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, PilotName, NameCentre, NameTextHeight, Color.White * Opacity);
        }

        public static void DrawCombatChampion(CustomSpriteBatch g, RacingMenuArt Art, Vector2 PanelTopLeft, float Opacity)
        {
            Rectangle CombatBox = new Rectangle((int)(PanelTopLeft.X + NameLeft), (int)(PanelTopLeft.Y + CombatTop), (int)NameWidth, (int)CombatHeight);
            DrawCombatChampionLine(g, Art, CombatBox, Opacity);
        }

        /// <summary>
        /// The combat champion's line, the combat point's icon then its text, centred in its label's box.
        /// </summary>
        public static void DrawCombatChampionLine(CustomSpriteBatch g, RacingMenuArt Art, Rectangle CombatBox, float Opacity)
        {
            float CombatTextHeight = CombatTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RacingMenuIconLine.Draw(g, Art, Art.sprButtonIcons, CombatIconCoordinates, "", CombatChampionText, CombatBox, CombatTextHeight, RacingMenuTextMaterial.Plain, Opacity);
        }

        /// <summary>
        /// The combat champion's line from the left of its label's box, as a label without centred alignment writes it.
        /// </summary>
        public static void DrawLeftAlignedCombatChampionLine(CustomSpriteBatch g, RacingMenuArt Art, Rectangle CombatBox, float Opacity)
        {
            float CombatTextHeight = CombatTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RacingMenuIconLine.DrawLeftAligned(g, Art, Art.sprButtonIcons, CombatIconCoordinates, "", CombatChampionText, CombatBox, CombatTextHeight, RacingMenuTextMaterial.Plain, Opacity);
        }

        /// <summary>
        /// The combat point's icon in its own image's box and the combat champion's text from the left of its label's box, vertically centred,
        /// as Podium_Overlay_2p places them in separate widgets.
        /// </summary>
        public static void DrawCombatChampionWidgets(CustomSpriteBatch g, RacingMenuArt Art, Rectangle IconBox, Rectangle LabelBox, float IconAlpha, float LabelOpacity)
        {
            Rectangle IconSource = RacingMenuArt.GetSourceRectangle(Art.sprButtonIcons, CombatIconCoordinates.X, CombatIconCoordinates.Y, CombatIconCoordinates.Z, CombatIconCoordinates.W);
            Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, Art.sprButtonIcons, IconSource, IconBox.Left, IconBox.Top, IconBox.Right, IconBox.Bottom, 0f, IconAlpha);

            float CombatTextHeight = CombatTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Art.UseText(RacingMenuTextMaterial.Plain);
            Vector2 TextTopLeft = new Vector2(LabelBox.Left, (LabelBox.Top + LabelBox.Bottom - CombatTextHeight) / 2f);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, CombatChampionText, TextTopLeft, CombatTextHeight, Color.White * LabelOpacity);
        }

        public static RacingMenuTextMaterial GetRankMaterial(int Rank)
        {
            switch (Rank)
            {
                case 1:
                    return RacingMenuTextMaterial.GlowGold;

                case 2:
                    return RacingMenuTextMaterial.GlowSilver;

                case 3:
                    return RacingMenuTextMaterial.GlowBronze;

                default:
                    return RacingMenuTextMaterial.Plain;
            }
        }

        private static string GetRankSuffix(int Rank)
        {
            switch (Rank)
            {
                case 1:
                    return "ST";

                case 2:
                    return "ND";

                case 3:
                    return "RD";

                default:
                    return "TH";
            }
        }
    }
}
