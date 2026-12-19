using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using NumericsVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native user names widget: a label above every other ship, its rank with its suffix, or a red "-V-" for a vampire, on a square background
    /// one and a bit times as wide as the rank, with the pilot's name above. The labels appear eight seconds into the race and fade in over four seconds.
    /// Their size follows the scene's curve on the ship's distance from the camera. A ship farther than the far threshold, knocked out or being reset
    /// has no label, and neither has a ship behind the camera past the close threshold; a shown label gets a margin before it hides, so it does not flicker.
    /// A closer ship behind the camera keeps its label at the bottom of the screen, mirrored across it.
    /// When a weapon hits a player, the attacker's label flashes the victim's color for a second; when a player's weapon hits a ship, its label flashes the attacker's.
    /// The background is the rank label picture; a hit adds its material's color times the hit curve to it.
    /// The player's options show no labels, the ranks alone, or the ranks and the names, as the widget's draw reads them (0x82cedaec in default.xex).
    /// </summary>
    public class UserNamesHud
    {
        /// <summary>
        /// Race time before the labels appear, and before a hit flashes one, in seconds.
        /// </summary>
        private const float TimeBeforeNames = 8f;
        private const float TimeBeforeHits = 8.004f;
        private const float NamesFadeInTime = 4f;
        /// <summary>
        /// Distances from the camera, in simulation units.
        /// </summary>
        private const float CloseTextThreshold = 15000f;
        private const float FarTextThreshold = 20000f;
        private const float FlickerBuffer = 500f;
        private const float HitShowTime = 1f;
        /// <summary>
        /// The rank's text scale before the distance curve, and the name's share of it. The scale applies to the font's own size.
        /// </summary>
        private const float RankTextScale = 0.4f;
        private const float NameTextShare = 0.7f;
        /// <summary>
        /// The background's side is the rank's width times this, and the rank's middle is this share of the side below its top.
        /// </summary>
        private const float BackgroundSidePerRankWidth = 1.152f;
        private const float RankCenterShare = 0.34375f;
        /// <summary>
        /// Share of the screen's height kept below a label held at the bottom.
        /// </summary>
        private const float BottomPaddingShare = 0.06f;
        /// <summary>
        /// A projected label stays this many pixels inside the screen's top and bottom.
        /// </summary>
        private const float ScreenEdgeMargin = 0.5f;
        private const string VampireRankText = "-V-";
        private const string RankFormat = "{0}{1}";

        private static readonly Color TextColor = Color.White;
        private static readonly Color VampireTextColor = new Color(1f, 0f, 0f);
        /// <summary>
        /// The colors of the victim and attacker hit materials.
        /// </summary>
        private static readonly Vector3 VictimHitColor = new Vector3(1f, 0f, 0f);
        private static readonly Vector3 AttackerHitColor = new Vector3(0f, 0f, 1f);
        private static readonly string[] ArrayRankSuffix = new string[] { "st", "nd", "rd", "th", "th", "th", "th", "th" };
        /// <summary>
        /// The scene's text scale curve, linear between its points: the distances and the scale at each.
        /// </summary>
        private static readonly float[] ArrayTextScaleDistance = new float[] { 0f, 5000f, 30000f };
        private static readonly float[] ArrayTextScale = new float[] { 1.3f, 0.9f, 0.3f };
        /// <summary>
        /// The scene's hit curves, the same for the attacker and the victim: the times in seconds and the flash's strength at each.
        /// </summary>
        private static readonly float[] ArrayHitTime = new float[] { 0f, 0.1f, 0.9f, 1f };
        private static readonly float[] ArrayHitStrength = new float[] { 0f, 1f, 1f, 0f };

        private readonly RaceStandings Standings;
        /// <summary>
        /// One label per ship, in the order of the standings' race progresses.
        /// </summary>
        private readonly List<UserNameLabel> ListLabel;
        private float RaceTime;
        private float NamesFader;
        private RacingOptions.OpponentLabels ShownOpponentLabel;
        /// <summary>
        /// The watched view's part of the screen, as the last update placed the labels in it.
        /// </summary>
        private Rectangle ViewBounds;

        public UserNamesHud(RaceStandings Standings)
        {
            this.Standings = Standings;

            ListLabel = new List<UserNameLabel>();
            RaceTime = 0f;
            NamesFader = 0f;
            ShownOpponentLabel = RacingOptions.OpponentLabels.NameAndRank;
            ViewBounds = Rectangle.Empty;
        }

        public void SetOpponentLabels(RacingOptions.OpponentLabels NewShownOpponentLabel)
        {
            ShownOpponentLabel = NewShownOpponentLabel;
        }

        /// <summary>
        /// Call after the weapons, so that the hits of the frame flash their labels. The labels are placed in the view's bounds, on the screen.
        /// </summary>
        public void Update(float DeltaTime, RaceProgress WatchedProgress, Camera3D Camera, Rectangle ViewBounds)
        {
            this.ViewBounds = ViewBounds;
            for (int R = ListLabel.Count; R < Standings.ListRaceProgress.Count; ++R)
            {
                ListLabel.Add(new UserNameLabel(Standings.ListRaceProgress[R]));
            }

            if (Standings.Countdown.IsRacing())
            {
                RaceTime += DeltaTime;
            }

            foreach (ShipHit ActiveHit in Standings.ListShipHit)
            {
                if (!ActiveHit.HitProgress.IsBot)
                {
                    ShowHit(ActiveHit.AttackerProgress, WatchedProgress, true);
                }

                if (!ActiveHit.AttackerProgress.IsBot)
                {
                    ShowHit(ActiveHit.HitProgress, WatchedProgress, false);
                }
            }

            if (RaceTime < TimeBeforeNames)
            {
                return;
            }

            if (NamesFader < NamesFadeInTime)
            {
                NamesFader += DeltaTime;
            }

            NumericsVector3 CameraLocation = ShipSimulationSpace.ToSimulationUnits(new NumericsVector3(Camera.CameraPosition3D.X, Camera.CameraPosition3D.Y, Camera.CameraPosition3D.Z));
            Matrix ViewProjection = Camera.View * Camera.Projection;

            foreach (UserNameLabel ActiveLabel in ListLabel)
            {
                if (ActiveLabel.ShownProgress == WatchedProgress)
                {
                    ActiveLabel.IsHidden = true;
                    continue;
                }

                if (ActiveLabel.IsShowingHit)
                {
                    UpdateHit(ActiveLabel, DeltaTime);
                }

                UpdateLabel(ActiveLabel, CameraLocation, ViewProjection, ViewBounds);
            }
        }

        private void ShowHit(RaceProgress FlashedProgress, RaceProgress WatchedProgress, bool WasVictim)
        {
            if (RaceTime < TimeBeforeHits || FlashedProgress == WatchedProgress || FlashedProgress.Ship.IsVampire)
            {
                return;
            }

            UserNameLabel FlashedLabel = ListLabel[Standings.ListRaceProgress.IndexOf(FlashedProgress)];
            FlashedLabel.IsShowingHit = true;
            FlashedLabel.WasVictim = WasVictim;
            FlashedLabel.TimeSinceHit = 0f;
        }

        private static void UpdateHit(UserNameLabel FlashedLabel, float DeltaTime)
        {
            FlashedLabel.TimeSinceHit += DeltaTime;
            if (FlashedLabel.TimeSinceHit >= HitShowTime)
            {
                FlashedLabel.IsShowingHit = false;
                FlashedLabel.TimeSinceHit = 0f;
            }
        }

        private static void UpdateLabel(UserNameLabel ActiveLabel, NumericsVector3 CameraLocation, Matrix ViewProjection, Rectangle ViewBounds)
        {
            ShipSimulation Simulation = ActiveLabel.ShownProgress.Ship.Simulation;
            float Distance = NumericsVector3.Distance(Simulation.PhysicsState.Position, CameraLocation);
            float VisibleBuffer = FlickerBuffer;
            if (ActiveLabel.IsHidden)
            {
                VisibleBuffer = 0f;
            }

            if (Distance > FarTextThreshold + VisibleBuffer || ActiveLabel.ShownProgress.IsKnockedOut || Simulation.IsBeingReset)
            {
                ActiveLabel.IsHidden = true;
                return;
            }

            NumericsVector3 SimulationAnchor = Simulation.PhysicsState.Position + new NumericsVector3(0f, 0f, Simulation.Physics.CollisionHalfHeight);
            NumericsVector3 WorldAnchor = ShipSimulationSpace.ToWorldUnits(SimulationAnchor);
            Vector4 ClipAnchor = Vector4.Transform(new Vector4(WorldAnchor.X, WorldAnchor.Y, WorldAnchor.Z, 1f), ViewProjection);

            ActiveLabel.IsBehindCamera = ClipAnchor.W < 0f;
            ActiveLabel.IsHidden = ActiveLabel.IsBehindCamera && Distance >= CloseTextThreshold + VisibleBuffer;
            if (ActiveLabel.IsHidden)
            {
                return;
            }

            ActiveLabel.Scale = GetCurveValue(ArrayTextScaleDistance, ArrayTextScale, Distance);
            UpdateRankText(ActiveLabel);

            float ViewX = (ClipAnchor.X / ClipAnchor.W + 1f) * 0.5f * ViewBounds.Width;
            float ViewY = (1f - ClipAnchor.Y / ClipAnchor.W) * 0.5f * ViewBounds.Height;
            ViewY = MathHelper.Clamp(ViewY, ScreenEdgeMargin, ViewBounds.Height - ScreenEdgeMargin);

            if (ActiveLabel.IsBehindCamera)
            {
                ViewX = ViewBounds.Width - ViewX;
                ViewY = ViewBounds.Height - BottomPaddingShare * ViewBounds.Height;
            }

            ActiveLabel.ScreenLocation = new Vector2(ViewBounds.X + ViewX, ViewBounds.Y + ViewY);
        }

        /// <summary>
        /// The rank follows the ship's rank, with its suffix. A vampire shows its mark instead.
        /// </summary>
        private static void UpdateRankText(UserNameLabel ActiveLabel)
        {
            RaceProgress ShownProgress = ActiveLabel.ShownProgress;
            if (ShownProgress.Ship.IsVampire)
            {
                ActiveLabel.RankText = VampireRankText;
                ActiveLabel.ShownRank = 0;
                return;
            }

            if (ShownProgress.Rank == ActiveLabel.ShownRank)
            {
                return;
            }

            int SuffixIndex = Math.Min(ShownProgress.Rank, ArrayRankSuffix.Length) - 1;
            ActiveLabel.ShownRank = ShownProgress.Rank;
            ActiveLabel.RankText = string.Format(RankFormat, ShownProgress.Rank, ArrayRankSuffix[SuffixIndex]);
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt)
        {
            if (RaceTime < TimeBeforeNames || ShownOpponentLabel == RacingOptions.OpponentLabels.Off)
            {
                return;
            }

            float Opacity = Math.Min(NamesFader / NamesFadeInTime, 1f);
            bool IsNameShown = ShownOpponentLabel == RacingOptions.OpponentLabels.NameAndRank;

            foreach (UserNameLabel ActiveLabel in ListLabel)
            {
                if (!ActiveLabel.IsHidden)
                {
                    DrawLabel(g, HudArt, ActiveLabel, Opacity, IsNameShown, ViewBounds);
                }
            }
        }

        private static void DrawLabel(CustomSpriteBatch g, RaceHudArt HudArt, UserNameLabel ShownLabel, float Opacity, bool IsNameShown, Rectangle ViewBounds)
        {
            SpriteFont Font = HudArt.RegularFont;
            float RankFontScale = RankTextScale * ShownLabel.Scale * RaceHudLayout.GetScreenScale();
            float NameFontScale = RankFontScale * NameTextShare;
            string PilotName = ShownLabel.ShownProgress.PilotName;
            float CellHeight = RaceHudLayout.GetCellHeight(Font);
            Vector2 RankSize = new Vector2(Font.MeasureString(ShownLabel.RankText).X, CellHeight) * RankFontScale;
            Vector2 NameSize = new Vector2(Font.MeasureString(PilotName).X, CellHeight) * NameFontScale;
            float BackgroundSide = RankSize.X * BackgroundSidePerRankWidth;

            float LabelX = ShownLabel.ScreenLocation.X;
            if (ShownLabel.IsBehindCamera)
            {
                float HalfWidth = Math.Max(BackgroundSide, NameSize.X) / 2f;
                LabelX = MathHelper.Clamp(LabelX, ViewBounds.Left + HalfWidth, ViewBounds.Right - HalfWidth);
            }

            float BackgroundTop = ShownLabel.ScreenLocation.Y - BackgroundSide;
            Color LabelTextColor = TextColor;
            if (ShownLabel.ShownProgress.Ship.IsVampire)
            {
                LabelTextColor = VampireTextColor;
            }

            HudArt.UseTinted(GetHitColor(ShownLabel), 0f, 1f, 1f);
            g.Draw(HudArt.sprRankLabel, new Rectangle((int)(LabelX - BackgroundSide / 2f), (int)BackgroundTop, (int)BackgroundSide, (int)BackgroundSide), Color.White * Opacity);

            HudArt.UsePlain();

            Vector2 RankTopLeft = new Vector2(LabelX - RankSize.X / 2f, BackgroundTop + BackgroundSide * RankCenterShare - RankSize.Y / 2f);
            g.DrawString(Font, ShownLabel.RankText, RankTopLeft, LabelTextColor * Opacity, 0f, Vector2.Zero, RankFontScale, SpriteEffects.None, 0f);
            if (!IsNameShown)
            {
                return;
            }

            Vector2 NameTopLeft = new Vector2(LabelX - NameSize.X / 2f, BackgroundTop - NameSize.Y);
            g.DrawString(Font, PilotName, NameTopLeft, LabelTextColor * Opacity, 0f, Vector2.Zero, NameFontScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// During a hit, the background adds the hit material's color times the hit curve.
        /// </summary>
        private static Vector3 GetHitColor(UserNameLabel ShownLabel)
        {
            if (!ShownLabel.IsShowingHit)
            {
                return Vector3.Zero;
            }

            Vector3 HitColor = AttackerHitColor;
            if (ShownLabel.WasVictim)
            {
                HitColor = VictimHitColor;
            }

            return HitColor * GetCurveValue(ArrayHitTime, ArrayHitStrength, ShownLabel.TimeSinceHit);
        }

        /// <summary>
        /// Linear between the curve's points, and held at its ends.
        /// </summary>
        private static float GetCurveValue(float[] ArrayInput, float[] ArrayOutput, float Input)
        {
            if (Input <= ArrayInput[0])
            {
                return ArrayOutput[0];
            }

            for (int P = 1; P < ArrayInput.Length; ++P)
            {
                if (Input < ArrayInput[P])
                {
                    float PointShare = (Input - ArrayInput[P - 1]) / (ArrayInput[P] - ArrayInput[P - 1]);

                    return MathHelper.Lerp(ArrayOutput[P - 1], ArrayOutput[P], PointShare);
                }
            }

            return ArrayOutput[ArrayOutput.Length - 1];
        }
    }
}
