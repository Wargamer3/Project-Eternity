using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native speed display widget for the watched player: its speed in km/h or mph, as the player's options choose (0x82c92bc0 in default.xex), refreshed every SpeedUpdateDelay seconds, its rank with its suffix,
    /// and the brake boost meter, whose material instance follows the brakes' upgrade level. The meter's mask rises with the charge's share of the time
    /// before FadeToRedTime seconds ahead of the overheat, raised to BoostExponent, from NoBoostNumber to the level's MaxBoostNumber.
    /// In those last seconds, the meter turns red with their share raised to FadeToRedExponent.
    /// </summary>
    public class SpeedDisplayHud
    {
        private const float SpeedUpdateDelay = 0.1f;
        private const float KilometersPerHourPerSpeed = 0.036f;
        private const float MilesPerHourPerSpeed = 0.0225f;
        private const string KilometersPerHourUnit = "km/h";
        private const string MilesPerHourUnit = "mph";
        private const float FadeToRedTime = 0.13f;
        private const float BoostExponent = 0.5f;
        private const float FadeToRedExponent = 0.5f;
        private const float NoBoostNumber = -0.43f;
        private const float SpeedTextHeight = 28f;
        private const float RankTextHeight = 118.575f;
        private const float RankSuffixTextHeight = 32f;

        private static readonly Vector2 SpeedCenter = new Vector2(1079.2f, 645.7f);
        private static readonly Vector2 RankCenter = new Vector2(1029.568f, 596.1178f);
        private static readonly Vector2 RankSuffixCenter = new Vector2(1090f, 578.3f);
        private static readonly Vector2 BoostMeterCenter = new Vector2(1098.6675f, 529.1776f);
        private static readonly Vector2 BoostMeterSize = new Vector2(130.2284f, 236.232f);
        private static readonly string[] ArrayRankSuffix = new string[] { "ST", "ND", "RD", "TH", "TH", "TH", "TH", "TH" };
        /// <summary>
        /// Per brake upgrade level: the mask's highest place, and the BoostMeter_lvl material instances' UpgradeMask2, FillGradientPosition's G
        /// and FillGradientScale's G. The fifth level masks nothing.
        /// </summary>
        private static readonly float[] ArrayMaxBoostNumber = new float[] { 0.15f, 0.24f, 0.3f, 0.35f, 0.39f };
        private static readonly float[] ArrayUpgradeMask = new float[] { 0.338f, 0.24f, 0.18f, 0.13f, 0f };
        private static readonly float[] ArrayFillGradientPosition = new float[] { -0.53f, -0.36f, -0.24f, -0.15f, -0.08f };
        private static readonly float[] ArrayFillGradientScale = new float[] { 1.5f, 1.4f, 1.3f, 1.2f, 1.1f };

        private float SpeedUpdateTimeLeft;
        private string SpeedText;
        private float UnitsPerSpeed;
        private string SpeedUnit;

        public SpeedDisplayHud()
        {
            SpeedUpdateTimeLeft = 0f;
            SpeedText = string.Empty;
            SetSpeedUnit(RacingOptions.SpeedUnits.KilometersPerHour);
        }

        public void SetSpeedUnit(RacingOptions.SpeedUnits ShownSpeedUnit)
        {
            if (ShownSpeedUnit == RacingOptions.SpeedUnits.MilesPerHour)
            {
                UnitsPerSpeed = MilesPerHourPerSpeed;
                SpeedUnit = MilesPerHourUnit;
            }
            else
            {
                UnitsPerSpeed = KilometersPerHourPerSpeed;
                SpeedUnit = KilometersPerHourUnit;
            }

            SpeedUpdateTimeLeft = 0f;
        }

        public void Update(float DeltaTime, RaceProgress WatchedProgress)
        {
            SpeedUpdateTimeLeft -= DeltaTime;
            if (SpeedUpdateTimeLeft > 0f)
            {
                return;
            }

            SpeedUpdateTimeLeft = SpeedUpdateDelay;
            int ShownSpeed = (int)(WatchedProgress.Ship.Simulation.PhysicsState.LinearVelocityMagnitude * UnitsPerSpeed);
            SpeedText = ShownSpeed.ToString().PadLeft(3) + SpeedUnit;
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsBot)
            {
                return;
            }

            DrawBoostMeter(g, HudArt, WatchedProgress.Ship.Simulation);

            HudArt.UsePlain();
            RaceHudLayout.DrawCenteredText(g, HudArt.RegularFont, SpeedText, SpeedCenter, SpeedTextHeight, Color.White);

            if (!WatchedProgress.Ship.IsVampire)
            {
                RaceHudLayout.DrawCenteredText(g, HudArt.NumbersFont, WatchedProgress.Rank.ToString(), RankCenter, RankTextHeight, Color.White);
                RaceHudLayout.DrawCenteredText(g, HudArt.RegularFont, GetRankSuffix(WatchedProgress.Rank), RankSuffixCenter, RankSuffixTextHeight, Color.White);
            }
        }

        /// <summary>
        /// As the native tick: while the ship charges, the mask's place grows until the red fade starts; from there it stays and the meter turns red.
        /// Without a charge, the mask is at NoBoostNumber and the meter is not red.
        /// </summary>
        private static void DrawBoostMeter(CustomSpriteBatch g, RaceHudArt HudArt, ShipSimulation WatchedSimulation)
        {
            int LevelIndex = Math.Clamp(WatchedSimulation.Brakes.UpgradeLevel, 1, ArrayMaxBoostNumber.Length) - 1;
            float BoostRange = ArrayMaxBoostNumber[LevelIndex] - NoBoostNumber;
            float ChargeTime = WatchedSimulation.BrakeBoost.BrakeBoostTime;
            float GrowTime = WatchedSimulation.Thrust.BrakeBoostMaxTime - FadeToRedTime;
            float MaskPlace = NoBoostNumber;
            float Overheat = 0f;

            if (ChargeTime != 0f)
            {
                float GrowShare = MathF.Pow(ChargeTime / GrowTime, BoostExponent);
                if (GrowShare < 1f)
                {
                    MaskPlace = NoBoostNumber + BoostRange * GrowShare;
                }
                else
                {
                    MaskPlace = NoBoostNumber + BoostRange;
                    Overheat = MathF.Pow((ChargeTime - GrowTime) / FadeToRedTime, FadeToRedExponent);
                }
            }

            Vector2 FillGradientPosition = new Vector2(0f, ArrayFillGradientPosition[LevelIndex]);
            Vector2 BoostScale = new Vector2(0f, MaskPlace);
            HudArt.UseBoostMeter(ArrayUpgradeMask[LevelIndex], FillGradientPosition, ArrayFillGradientScale[LevelIndex], BoostScale, Overheat);
            RaceHudArt.DrawCentered(g, HudArt.sprBoostMeterBase, BoostMeterCenter, BoostMeterSize, Color.White);
        }

        private static string GetRankSuffix(int Rank)
        {
            if (Rank < 1 || Rank > ArrayRankSuffix.Length)
            {
                return ArrayRankSuffix[ArrayRankSuffix.Length - 1];
            }

            return ArrayRankSuffix[Rank - 1];
        }
    }
}
