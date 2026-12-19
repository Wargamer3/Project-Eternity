using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using NumericsVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native radar map in the bottom left corner. The track's picture covers the scenery's radar area, grown about its center by the track's map scale,
    /// with the simulation's X up the picture and its Y to the right. The picture is as wide as the widget times the area's zoom, from 1 for an area of
    /// ReferenceAreaSize units to 2 for twice that, made smaller when the track's size on the picture times the zoom passes 1; the track's frame
    /// on the picture is centered in the widget, and the picture is not clipped.
    /// Over it, each ship still in the race turned the way it faces, then each checkpoint turned across the track, the watched player's next one blinking
    /// and the lap's gate as the start gate, then the blasts. The icons keep their size whatever the zoom.
    /// Human players are drawn with the first or second player's material, bots with the bots' or the vampire's.
    /// An air blast or EMP scales its mask down along the scene's scale curve and fades along its opacity curve; a smoke screen or a ship's explosion
    /// plays its flip book over its radius. A scenery without a radar area frames the track's own extent, square.
    /// </summary>
    public class MiniMapHud
    {
        /// <summary>
        /// The widget's place in the race scene, in the original's pixels.
        /// </summary>
        private const float WidgetLeft = 89.6f;
        private const float WidgetTop = 403.2f;
        private const float WidgetSize = 268.8f;
        /// <summary>
        /// The ship and checkpoint icons' share of the widget's width.
        /// </summary>
        private const float IconShare = 0.15f;
        private const float ReferenceAreaSize = 128000f;
        private const float MaxAreaZoom = 2f;
        /// <summary>
        /// The minimap icons material blinks with this period, mixing its color with itself times the sine plus 1.
        /// </summary>
        private const float IconBlinkPeriod = 0.7f;
        private const float IconBlinkOffset = 1f;
        private const float VampireBlink = 0.2f;
        private const float NextCheckpointBlink = 1f;
        /// <summary>
        /// The explosion's opacity falls from this to 0 over its duration.
        /// </summary>
        private const float ExplosionStartOpacity = 1.5f;
        private const int FlipBookColumns = 8;
        private const int FlipBookRows = 8;
        private const float SmokeFramesPerSecond = 12f;
        private const float ShipExplosionFramesPerSecond = 14f;

        /// <summary>
        /// The colors of the minimap icon materials P1_Ship, P2_Ship, AI_Ship, Checkpoint, Active_Checkpoint, StartGate and Active_StartGate.
        /// </summary>
        private static readonly Vector3 FirstPlayerColor = new Vector3(0.049f, 0.148f, 0.991f);
        private static readonly Vector3 OtherPlayerColor = new Vector3(0.974f, 0.002f, 0.005f);
        private static readonly Vector3 BotColor = new Vector3(0.029f, 0.029f, 0.029f);
        private static readonly Vector3 CheckpointColor = new Vector3(0.106f, 0.055f, 0.117f);
        private static readonly Vector3 NextCheckpointColor = new Vector3(0.055f, 0.745f, 0.966f);
        private static readonly Vector3 StartGateColor = new Vector3(0.117f, 0.076f, 0.122f);
        private static readonly Vector3 NextStartGateColor = new Vector3(0.055f, 0.745f, 0.966f);
        private static readonly Vector3 AirBlastColor = new Vector3(1f, 0.2f, 0.2f);
        private static readonly Vector3 EMPColor = new Vector3(0.4f, 1f, 0f);
        /// <summary>
        /// The scene's explosion scale curve, linear between its points: the times in seconds and the mask's scale at each.
        /// </summary>
        private static readonly float[] ArrayExplosionScaleTime = new float[] { 0f, 0.3f, 0.8f, 1f, 1.5f };
        private static readonly float[] ArrayExplosionScale = new float[] { 5.3f, 4f, 1.4f, 1.2f, 1f };

        private readonly RaceStandings Standings;
        private readonly RaceMiniMapBlasts MiniMapBlasts;
        /// <summary>
        /// The track's picture, null when the track has none.
        /// </summary>
        private readonly Texture2D sprTrackPicture;
        /// <summary>
        /// The radar area's corner of lowest X and Y and its size, in simulation units, after the track's map scale.
        /// </summary>
        private readonly Vector2 AreaCorner;
        private readonly Vector2 AreaSize;
        /// <summary>
        /// The picture's top left corner and side, in the original's pixels.
        /// </summary>
        private readonly Vector2 PictureTopLeft;
        private readonly float PictureSize;

        public MiniMapHud(RaceStandings Standings, RaceMiniMapBlasts MiniMapBlasts, RaceTrackScenery TrackScenery, RaceTrackLayout Layout, Texture2D sprTrackPicture)
        {
            this.Standings = Standings;
            this.MiniMapBlasts = MiniMapBlasts;
            this.sprTrackPicture = sprTrackPicture;

            NumericsVector3 AreaMin = TrackScenery.RadarAreaMin;
            NumericsVector3 AreaMax = TrackScenery.RadarAreaMax;
            if (!TrackScenery.HasRadarArea)
            {
                GetTrackArea(out AreaMin, out AreaMax);
            }

            float MapScale = Layout.GetMapScale();
            Vector2 UnscaledAreaSize = new Vector2(AreaMax.X - AreaMin.X, AreaMax.Y - AreaMin.Y);
            AreaCorner = new Vector2(AreaMin.X, AreaMin.Y) - UnscaledAreaSize * 0.5f * (MapScale - 1f);
            AreaSize = UnscaledAreaSize * MapScale;

            Vector2 TrackOrigin = new Vector2(Layout.GetMapOrigin().X, Layout.GetMapOrigin().Y);
            Vector2 TrackSize = new Vector2(Layout.GetMapSize().X, Layout.GetMapSize().Y);
            float AreaZoom = MathHelper.Clamp(AreaSize.X / ReferenceAreaSize, 1f, MaxAreaZoom);
            float PictureZoom = AreaZoom / Math.Max(1f, Math.Max(AreaZoom * TrackSize.X, AreaZoom * TrackSize.Y));
            Vector2 WidgetCenter = new Vector2(WidgetLeft + WidgetSize / 2f, WidgetTop + WidgetSize / 2f);

            PictureSize = WidgetSize * PictureZoom;
            PictureTopLeft = WidgetCenter - (TrackOrigin + TrackSize / 2f) * PictureSize;
        }

        /// <summary>
        /// The square about the track's segments, for a scenery without a radar area.
        /// </summary>
        private void GetTrackArea(out NumericsVector3 AreaMin, out NumericsVector3 AreaMax)
        {
            AreaMin = new NumericsVector3(float.MaxValue);
            AreaMax = new NumericsVector3(float.MinValue);
            foreach (TrackSegment ActiveSegment in Standings.Track.ListSegment)
            {
                AreaMin = NumericsVector3.Min(AreaMin, NumericsVector3.Min(ActiveSegment.StartLocation, ActiveSegment.EndLocation));
                AreaMax = NumericsVector3.Max(AreaMax, NumericsVector3.Max(ActiveSegment.StartLocation, ActiveSegment.EndLocation));
            }

            NumericsVector3 AreaCenter = (AreaMin + AreaMax) * 0.5f;
            float HalfSide = Math.Max(Math.Max(AreaMax.X - AreaMin.X, AreaMax.Y - AreaMin.Y), 1f) * 0.5f;
            AreaMin = AreaCenter - new NumericsVector3(HalfSide);
            AreaMax = AreaCenter + new NumericsVector3(HalfSide);
        }

        /// <summary>
        /// As the native radar map: the simulation's Y across the picture and its X up it, in the original's pixels.
        /// </summary>
        private Vector2 GetReferencePosition(NumericsVector3 Location)
        {
            float ReferenceX = PictureTopLeft.X + (Location.Y - AreaCorner.Y) * PictureSize / AreaSize.Y;
            float ReferenceY = PictureTopLeft.Y + PictureSize - (Location.X - AreaCorner.X) * PictureSize / AreaSize.X;

            return new Vector2(ReferenceX, ReferenceY);
        }

        /// <summary>
        /// The widget keeps its place and the map is scaled with the screen's height, so that it stays square.
        /// </summary>
        private static Vector2 GetScreenPosition(Vector2 ReferencePosition)
        {
            Vector2 WidgetTopLeft = new Vector2(WidgetLeft, WidgetTop);

            return RaceHudLayout.GetScreenPosition(WidgetTopLeft) + (ReferencePosition - WidgetTopLeft) * RaceHudLayout.GetScreenScale();
        }

        /// <summary>
        /// The icons point up the picture at no turn, along the simulation's X; a turn toward its Y turns them clockwise on the screen.
        /// </summary>
        private static float GetScreenAngle(NumericsVector3 Direction)
        {
            return MathF.Atan2(Direction.Y, Direction.X);
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsBot)
            {
                return;
            }

            float ScreenScale = RaceHudLayout.GetScreenScale();

            if (sprTrackPicture != null)
            {
                HudArt.UsePlain();
                Vector2 PictureScale = new Vector2(PictureSize * ScreenScale / sprTrackPicture.Width, PictureSize * ScreenScale / sprTrackPicture.Height);
                g.Draw(sprTrackPicture, GetScreenPosition(PictureTopLeft), null, Color.White, 0f, Vector2.Zero, PictureScale, SpriteEffects.None, 0f);
            }

            float IconSize = WidgetSize * IconShare * ScreenScale;
            foreach (RaceProgress ActiveProgress in Standings.ListRaceProgress)
            {
                if (!ActiveProgress.IsKnockedOut)
                {
                    ShipSimulation ActiveSimulation = ActiveProgress.Ship.Simulation;
                    Texture2D sprShipIcon = UseShipMaterial(HudArt, ActiveProgress);
                    float ShipAngle = GetScreenAngle(ActiveSimulation.PhysicsState.LocalX);
                    DrawIcon(g, sprShipIcon, GetReferencePosition(ActiveSimulation.PhysicsState.Position), ShipAngle, IconSize, Color.White);
                }
            }

            foreach (TrackCheckpoint ActiveCheckpoint in Standings.Track.ListCheckpoint)
            {
                bool IsNextCheckpoint = ActiveCheckpoint.CheckpointNumber == WatchedProgress.NextCheckpointIndex;
                Texture2D sprGateIcon = UseCheckpointMaterial(HudArt, ActiveCheckpoint.IsLapCompletion, IsNextCheckpoint);
                DrawIcon(g, sprGateIcon, GetReferencePosition(ActiveCheckpoint.Center), GetScreenAngle(ActiveCheckpoint.Direction), IconSize, Color.White);
            }

            foreach (MiniMapBlast ActiveBlast in MiniMapBlasts.ListBlast)
            {
                DrawBlast(g, HudArt, ActiveBlast, ScreenScale);
            }

            HudArt.UsePlain();
        }

        private Texture2D UseShipMaterial(RaceHudArt HudArt, RaceProgress ShownProgress)
        {
            if (ShownProgress.IsBot)
            {
                if (ShownProgress.Ship.IsVampire)
                {
                    HudArt.UseTinted(Vector3.Zero, VampireBlink, IconBlinkPeriod, IconBlinkOffset);
                    return HudArt.sprVampireShipIcon;
                }

                HudArt.UseTinted(BotColor, 0f, IconBlinkPeriod, IconBlinkOffset);
                return HudArt.sprShipIcon;
            }

            Vector3 PlayerColor = OtherPlayerColor;
            if (Standings.ListPlayerProgress[0] == ShownProgress)
            {
                PlayerColor = FirstPlayerColor;
            }

            HudArt.UseTinted(PlayerColor, 0f, IconBlinkPeriod, IconBlinkOffset);
            return HudArt.sprShipIcon;
        }

        private static Texture2D UseCheckpointMaterial(RaceHudArt HudArt, bool IsStartGate, bool IsNextCheckpoint)
        {
            if (IsStartGate)
            {
                if (IsNextCheckpoint)
                {
                    HudArt.UseTinted(NextStartGateColor, NextCheckpointBlink, IconBlinkPeriod, IconBlinkOffset);
                }
                else
                {
                    HudArt.UseTinted(StartGateColor, 0f, IconBlinkPeriod, IconBlinkOffset);
                }

                return HudArt.sprStartGateIcon;
            }

            if (IsNextCheckpoint)
            {
                HudArt.UseTinted(NextCheckpointColor, NextCheckpointBlink, IconBlinkPeriod, IconBlinkOffset);
            }
            else
            {
                HudArt.UseTinted(CheckpointColor, 0f, IconBlinkPeriod, IconBlinkOffset);
            }

            return HudArt.sprCheckpointIcon;
        }

        private static void DrawIcon(CustomSpriteBatch g, Texture2D sprIcon, Vector2 ReferenceCenter, float Angle, float ScreenSize, Color IconColor)
        {
            Vector2 Origin = new Vector2(sprIcon.Width / 2f, sprIcon.Height / 2f);
            Vector2 Scale = new Vector2(ScreenSize / sprIcon.Width, ScreenSize / sprIcon.Height);
            g.Draw(sprIcon, GetScreenPosition(ReferenceCenter), null, IconColor, Angle, Origin, Scale, SpriteEffects.None, 0f);
        }

        private void DrawBlast(CustomSpriteBatch g, RaceHudArt HudArt, MiniMapBlast ShownBlast, float ScreenScale)
        {
            float ScreenDiameter = ShownBlast.Radius * 2f * PictureSize / AreaSize.X * ScreenScale;
            Vector2 BlastCenter = GetReferencePosition(ShownBlast.Location);

            switch (ShownBlast.BlastType)
            {
                case MiniMapBlast.MiniMapBlastTypes.AirBlast:
                case MiniMapBlast.MiniMapBlastTypes.EMP:
                    float Opacity = Math.Min((1f - ShownBlast.TimeElapsed / ShownBlast.Duration) * ExplosionStartOpacity, 1f);
                    Vector3 BlastColor = AirBlastColor;
                    if (ShownBlast.BlastType == MiniMapBlast.MiniMapBlastTypes.EMP)
                    {
                        BlastColor = EMPColor;
                    }

                    HudArt.UseBlast(BlastColor, GetExplosionScale(ShownBlast.TimeElapsed));
                    DrawIcon(g, HudArt.sprBlastMask, BlastCenter, 0f, ScreenDiameter, Color.White * Opacity);
                    break;

                case MiniMapBlast.MiniMapBlastTypes.Smoke:
                    HudArt.UsePlain();
                    DrawFlipBook(g, HudArt.sprSmokeFlipBook, BlastCenter, ScreenDiameter, ShownBlast.TimeElapsed * SmokeFramesPerSecond);
                    break;

                case MiniMapBlast.MiniMapBlastTypes.ShipExplosion:
                    HudArt.UsePlain();
                    DrawFlipBook(g, HudArt.sprShipExplosionFlipBook, BlastCenter, ScreenDiameter, ShownBlast.TimeElapsed * ShipExplosionFramesPerSecond);
                    break;
            }
        }

        /// <summary>
        /// The flip book's frames run left to right and top to bottom, and the last one stays.
        /// </summary>
        private static void DrawFlipBook(CustomSpriteBatch g, Texture2D sprFlipBook, Vector2 ReferenceCenter, float ScreenSize, float FrameTime)
        {
            int FrameIndex = Math.Min((int)FrameTime, FlipBookColumns * FlipBookRows - 1);
            int FrameWidth = sprFlipBook.Width / FlipBookColumns;
            int FrameHeight = sprFlipBook.Height / FlipBookRows;
            Rectangle FrameSource = new Rectangle(FrameIndex % FlipBookColumns * FrameWidth, FrameIndex / FlipBookColumns * FrameHeight, FrameWidth, FrameHeight);
            Vector2 Origin = new Vector2(FrameWidth / 2f, FrameHeight / 2f);
            Vector2 Scale = new Vector2(ScreenSize / FrameWidth, ScreenSize / FrameHeight);
            g.Draw(sprFlipBook, GetScreenPosition(ReferenceCenter), FrameSource, Color.White, 0f, Origin, Scale, SpriteEffects.None, 0f);
        }

        private static float GetExplosionScale(float TimeElapsed)
        {
            for (int P = 1; P < ArrayExplosionScaleTime.Length; ++P)
            {
                if (TimeElapsed < ArrayExplosionScaleTime[P])
                {
                    float PointShare = (TimeElapsed - ArrayExplosionScaleTime[P - 1]) / (ArrayExplosionScaleTime[P] - ArrayExplosionScaleTime[P - 1]);

                    return MathHelper.Lerp(ArrayExplosionScale[P - 1], ArrayExplosionScale[P], PointShare);
                }
            }

            return ArrayExplosionScale[ArrayExplosionScale.Length - 1];
        }
    }
}
