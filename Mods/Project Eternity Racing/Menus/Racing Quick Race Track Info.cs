using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The quick race's TrackInfo panel: the player's best time, best lap and most combat points on the course in the event, each a label and its
    /// value with the skin's FILabelVerySmall, regular_wide at a third of its cells' height. As the original's sequence does after GetTrackStats,
    /// every text is drawn with Text_Faded while the player has no time there.
    /// </summary>
    public class RacingQuickRaceTrackInfo
    {
        private const float TextScale = 0.33f;
        private const float LabelLeft = 0.68438f * 1280f;
        private const float ValueLeft = 0.84193f * 1280f;
        private const float BestTimeTop = 0.67361f * 720f;
        private const float BestLapTop = 0.70694f * 720f;
        private const float CombatPointsTop = 0.74028f * 720f;

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, RaceRecord ShownRecord, float Opacity)
        {
            RacingMenuTextMaterial TextMaterial = RacingMenuTextMaterial.Plain;
            if (ShownRecord.BestRaceTime == 0f)
            {
                TextMaterial = RacingMenuTextMaterial.Faded;
            }

            SpriteFont Font = Art.RegularFont;
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Font);
            Color TextColor = Color.White * Opacity;
            Art.UseText(TextMaterial);

            RaceHudLayout.DrawTopLeftText(g, Font, "Best Time:", new Vector2(LabelLeft, BestTimeTop), TextHeight, TextColor);
            RaceHudLayout.DrawTopLeftText(g, Font, FormatTime(ShownRecord.BestRaceTime), new Vector2(ValueLeft, BestTimeTop), TextHeight, TextColor);
            RaceHudLayout.DrawTopLeftText(g, Font, "Best Lap:", new Vector2(LabelLeft, BestLapTop), TextHeight, TextColor);
            RaceHudLayout.DrawTopLeftText(g, Font, FormatTime(ShownRecord.BestLapTime), new Vector2(ValueLeft, BestLapTop), TextHeight, TextColor);
            RaceHudLayout.DrawTopLeftText(g, Font, "Combat Points:", new Vector2(LabelLeft, CombatPointsTop), TextHeight, TextColor);
            RaceHudLayout.DrawTopLeftText(g, Font, ShownRecord.BestCombatPoints.ToString(), new Vector2(ValueLeft, CombatPointsTop), TextHeight, TextColor);
        }

        /// <summary>
        /// Minutes, seconds and thousandths, as the panel's default values, 0:00.000.
        /// </summary>
        private static string FormatTime(float Seconds)
        {
            int Milliseconds = (int)(Seconds * 1000f);

            return (Milliseconds / 60000) + ":" + (Milliseconds / 1000 % 60).ToString("00") + "." + (Milliseconds % 1000).ToString("000");
        }
    }
}
