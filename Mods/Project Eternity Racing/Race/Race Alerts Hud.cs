using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native alerts for the watched player, each a flashing container at the same place in the scene: missed checkpoint, wrong way, knockout warning
    /// and critical damage.
    /// A container holds the laps gradient behind its message and the alert's icon above, pulsing as the alerts material.
    /// Its opacity rises from InitialAlpha to BrightAlpha over FlashToBrightTime seconds, falls to NormalAlpha over FlashToNormalTime,
    /// and keeps going between them. Only the first alert in that order shows.
    /// As in the native vehicle, a ship goes the wrong way while it is in a track segment and its nose is turned more than 120 degrees from the segment's direction,
    /// unless it is being reset or has exploded.
    /// The original's scene has a critical damage container that nothing lights; here it shows while the ship's damage is high, as its critical damage
    /// warning loop plays, with the scene's message and the alert icons picture's fourth icon, which no alert of the original uses.
    /// </summary>
    public class RaceAlertsHud
    {
        private const float FlashToBrightTime = 0.2f;
        private const float FlashToNormalTime = 0.2f;
        private const float InitialAlpha = 0f;
        private const float BrightAlpha = 0.9f;
        private const float NormalAlpha = 0.3f;
        /// <summary>
        /// The alerts material mixes half of its icon with the icon times the sine of its period plus PulseOffset.
        /// </summary>
        private const float PulsePeriod = 1.3f;
        private const float PulseOffset = 0.5f;
        private const float PulseShare = 0.5f;
        /// <summary>
        /// Each alert's icon is a quarter of the alert icons picture's width, at its order in the picture.
        /// </summary>
        private const float AlertIconWidthShare = 0.25f;
        private const int MissedCheckpointIconIndex = 0;
        private const int WrongWayIconIndex = 1;
        private const int KnockoutWarningIconIndex = 2;
        private const int CriticalDamageIconIndex = 3;
        /// <summary>
        /// The nose's cosine to the segment's direction at or below which the ship goes the wrong way.
        /// </summary>
        private const float WrongWayCosine = -0.5f;
        private const float AlertTextHeight = 25.6f;
        /// <summary>
        /// The height of the containers' message in the original's scene, which a split view places at the same share of its height.
        /// </summary>
        public const float MessageCenterY = 129.03f;
        private const string MissedCheckpointMessage = "MISSED CHECKPOINT!";
        private const string WrongWayMessage = "WRONG WAY";
        private const string KnockoutWarningMessage = "KNOCKOUT WARNING";
        private const string CriticalDamageMessage = "CRITICAL DAMAGE LEVEL";

        private static readonly Vector2 MessageCenter = new Vector2(640f, MessageCenterY);
        private static readonly Vector2 GradientCenter = new Vector2(640f, 130.46f);
        private static readonly Vector2 GradientSize = new Vector2(365f, 33f);
        private static readonly Vector2 IconCenter = new Vector2(642.3f, 85.85f);
        private static readonly Vector2 IconSize = new Vector2(50f, 50f);

        private readonly KnockoutRace ActiveKnockoutRace;
        private float FlashTime;
        private bool IsShowingAlert;

        /// <summary>
        /// The knockout race is null outside knockout races.
        /// </summary>
        public RaceAlertsHud(KnockoutRace ActiveKnockoutRace)
        {
            this.ActiveKnockoutRace = ActiveKnockoutRace;

            FlashTime = 0f;
            IsShowingAlert = false;
        }

        /// <summary>
        /// A container starts its flash when its alert shows.
        /// </summary>
        public void Update(float DeltaTime, RaceProgress WatchedProgress)
        {
            bool WasShowingAlert = IsShowingAlert;
            IsShowingAlert = !WatchedProgress.IsBot && !WatchedProgress.IsFinished && GetAlertMessage(WatchedProgress).Length > 0;
            if (!IsShowingAlert || !WasShowingAlert)
            {
                FlashTime = 0f;
                return;
            }

            FlashTime += DeltaTime;
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            if (!IsShowingAlert)
            {
                return;
            }

            string AlertMessage = GetAlertMessage(WatchedProgress);
            if (AlertMessage.Length == 0)
            {
                return;
            }

            Color FlashColor = Color.White * GetFlashAlpha();

            HudArt.UsePlain();
            RaceHudArt.DrawCentered(g, HudArt.sprLapsGradient, GradientCenter, GradientSize, FlashColor);
            RaceHudLayout.DrawCenteredText(g, HudArt.RegularFont, AlertMessage, MessageCenter, AlertTextHeight, FlashColor);

            int IconWidth = (int)(HudArt.sprAlertIcons.Width * AlertIconWidthShare);
            Rectangle IconSource = new Rectangle(IconWidth * GetAlertIconIndex(WatchedProgress), 0, IconWidth, HudArt.sprAlertIcons.Height);
            HudArt.UseTinted(Vector3.Zero, PulseShare, PulsePeriod, PulseOffset);
            RaceHudArt.DrawCentered(g, HudArt.sprAlertIcons, IconSource, IconCenter, IconSize, 0f, FlashColor);
        }

        private float GetFlashAlpha()
        {
            if (FlashTime < FlashToBrightTime)
            {
                return MathHelper.Lerp(InitialAlpha, BrightAlpha, FlashTime / FlashToBrightTime);
            }

            float CycleTime = (FlashTime - FlashToBrightTime) % (FlashToNormalTime + FlashToBrightTime);
            if (CycleTime < FlashToNormalTime)
            {
                return MathHelper.Lerp(BrightAlpha, NormalAlpha, CycleTime / FlashToNormalTime);
            }

            return MathHelper.Lerp(NormalAlpha, BrightAlpha, (CycleTime - FlashToNormalTime) / FlashToBrightTime);
        }

        private int GetAlertIconIndex(RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsMissingCheckpoint)
            {
                return MissedCheckpointIconIndex;
            }

            if (IsGoingWrongWay(WatchedProgress))
            {
                return WrongWayIconIndex;
            }

            if (IsKnockoutWarned(WatchedProgress))
            {
                return KnockoutWarningIconIndex;
            }

            return CriticalDamageIconIndex;
        }

        private string GetAlertMessage(RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsMissingCheckpoint)
            {
                return MissedCheckpointMessage;
            }

            if (IsGoingWrongWay(WatchedProgress))
            {
                return WrongWayMessage;
            }

            if (IsKnockoutWarned(WatchedProgress))
            {
                return KnockoutWarningMessage;
            }

            if (WatchedProgress.Ship.Simulation.Damage.State == ShipDamage.DamageStates.HighDamage)
            {
                return CriticalDamageMessage;
            }

            return string.Empty;
        }

        private bool IsKnockoutWarned(RaceProgress WatchedProgress)
        {
            return ActiveKnockoutRace != null && ActiveKnockoutRace.ListWarnedProgress.Contains(WatchedProgress);
        }

        private static bool IsGoingWrongWay(RaceProgress WatchedProgress)
        {
            ShipSimulation WatchedSimulation = WatchedProgress.Ship.Simulation;
            if (WatchedSimulation.IsBeingReset || WatchedSimulation.Damage.State == ShipDamage.DamageStates.Sploded)
            {
                return false;
            }

            if (!WatchedProgress.ProgressSegment.IsInside(WatchedSimulation.PhysicsState.Position, 0f))
            {
                return false;
            }

            return System.Numerics.Vector3.Dot(WatchedSimulation.PhysicsState.LocalX, WatchedProgress.ProgressSegment.Direction) <= WrongWayCosine;
        }
    }
}
