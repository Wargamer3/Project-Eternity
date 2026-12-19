using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using NumericsVector2 = System.Numerics.Vector2;
using NumericsVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The quick race's track display, the original's FIUITrackDisplay (its update at 0x82d31eb0 in default.xex): the course's radar map picture
    /// and the start gate icon on the start gate. The part of the picture shown is the track's frame on it squared on its longer side about its
    /// centre, filling the display. The icon's box is centred on the start gate at 0.3 of the display's side, turned about its centre by the gate's
    /// yaw less a quarter turn. The start gate is placed on the radar area the race's minimap uses, the area grown about its centre by the
    /// track's map scale: across the picture along the simulation's Y, up it along its X. The scenery stays read while the courses shown are its own.
    /// </summary>
    public class RacingQuickRaceTrackDisplay
    {
        private const string MapsFolder = "Content/Racing/Maps/";
        private const string MapExtension = ".pem";
        private const string SceneryFolder = "Content/Racing/Scenery/";
        private const string SceneryExtension = ".glb";
        private const float IconShare = 0.3f;
        private const float RotatorUnitsPerRadian = 65536f / MathHelper.TwoPi;
        private const float IconYawOffset = 16383f;
        /// <summary>
        /// A collision box of the map file: its position, yaw, pitch, roll and scale, as CollisionBox reads them.
        /// </summary>
        private const int CollisionBoxByteCount = 9 * sizeof(float);

        private readonly float Left;
        private readonly float Top;
        private readonly float Size;
        private string LoadedSceneryPath;
        private RaceTrackScenery LoadedScenery;
        /// <summary>
        /// The course's radar map picture, null when its track has none.
        /// </summary>
        private Texture2D sprTrackPicture;
        private Rectangle PictureSource;
        private bool HasStartGate;
        /// <summary>
        /// The start gate on the display, in shares of its side from its top left corner.
        /// </summary>
        private Vector2 StartGatePosition;
        private float StartGateAngle;

        /// <summary>
        /// A display from its top left corner and side on the original's 1280 by 720 screen.
        /// </summary>
        public RacingQuickRaceTrackDisplay(float Left, float Top, float Size)
        {
            this.Left = Left;
            this.Top = Top;
            this.Size = Size;
            LoadedSceneryPath = string.Empty;
            LoadedScenery = null;
            sprTrackPicture = null;
            PictureSource = Rectangle.Empty;
            HasStartGate = false;
            StartGatePosition = Vector2.Zero;
            StartGateAngle = 0f;
        }

        /// <summary>
        /// Shows the track of the map, a path relative to the maps folder without its extension.
        /// </summary>
        public void ShowTrack(GraphicsDevice Device, string MapPath)
        {
            ReleasePicture();

            RacingTrackInfo TrackInfo = ReadTrackInfo(MapPath);
            if (TrackInfo.SceneryPath != LoadedSceneryPath)
            {
                LoadedSceneryPath = TrackInfo.SceneryPath;
                LoadedScenery = new RaceTrackScenery(SceneryFolder + TrackInfo.SceneryPath + SceneryExtension);
            }

            RaceTrackScenery TrackScenery = LoadedScenery;
            RaceTrackLayout Layout = TrackScenery.ListLayout[TrackInfo.TrackIndex];
            sprTrackPicture = Texture2D.FromStream(Device, new MemoryStream(TrackScenery.Document.ReadImageBytes(Layout.GetMiniMapImage())));

            NumericsVector2 TrackOrigin = Layout.GetMapOrigin();
            NumericsVector2 TrackSize = Layout.GetMapSize();
            float FrameSide = Math.Max(TrackSize.X, TrackSize.Y);
            Vector2 FrameOrigin = new Vector2(TrackOrigin.X + (TrackSize.X - FrameSide) * 0.5f, TrackOrigin.Y + (TrackSize.Y - FrameSide) * 0.5f);
            PictureSource = RacingMenuArt.GetSourceRectangle(sprTrackPicture, FrameOrigin.X, FrameOrigin.Y, FrameSide, FrameSide);

            HasStartGate = TrackScenery.HasRadarArea && Layout.ListCheckpoint.Count > 0;
            if (HasStartGate)
            {
                RaceTrackObject StartGate = Layout.ListCheckpoint[0];
                Vector2 AreaShare = GetRadarAreaShare(TrackScenery, Layout.GetMapScale(), StartGate.Location);
                StartGatePosition = new Vector2((AreaShare.Y - FrameOrigin.X) / FrameSide, (1f - AreaShare.X - FrameOrigin.Y) / FrameSide);
                StartGateAngle = (StartGate.Yaw - IconYawOffset) / RotatorUnitsPerRadian;
            }
        }

        /// <summary>
        /// The map's track information, after the collision boxes its file starts with, which it skips.
        /// </summary>
        private static RacingTrackInfo ReadTrackInfo(string MapPath)
        {
            FileStream FS = new FileStream(MapsFolder + MapPath + MapExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            int CollisionBoxCount = BR.ReadInt32();
            FS.Seek(CollisionBoxCount * CollisionBoxByteCount, SeekOrigin.Current);

            RacingTrackInfo TrackInfo = new RacingTrackInfo(BR);

            BR.Close();
            FS.Close();

            return TrackInfo;
        }

        /// <summary>
        /// The location on the radar area grown by the map scale, in shares of the area along the simulation's X and Y.
        /// </summary>
        private static Vector2 GetRadarAreaShare(RaceTrackScenery TrackScenery, float MapScale, NumericsVector3 Location)
        {
            Vector2 AreaMin = new Vector2(TrackScenery.RadarAreaMin.X, TrackScenery.RadarAreaMin.Y);
            Vector2 UnscaledAreaSize = new Vector2(TrackScenery.RadarAreaMax.X, TrackScenery.RadarAreaMax.Y) - AreaMin;
            Vector2 AreaCorner = AreaMin - UnscaledAreaSize * 0.5f * (MapScale - 1f);
            Vector2 AreaSize = UnscaledAreaSize * MapScale;

            return (new Vector2(Location.X, Location.Y) - AreaCorner) / AreaSize;
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, float Opacity)
        {
            if (sprTrackPicture == null)
            {
                return;
            }

            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, sprTrackPicture, PictureSource, Left, Top, Left + Size, Top + Size, 0f, Opacity);

            if (HasStartGate)
            {
                Vector2 IconCentre = new Vector2(Left, Top) + StartGatePosition * Size;
                float IconHalfSide = IconShare * Size * 0.5f;
                Texture2D sprIcon = Art.sprStartGateIcon;
                Rectangle IconSource = new Rectangle(0, 0, sprIcon.Width, sprIcon.Height);
                RacingMenuArt.DrawFaces(g, sprIcon, IconSource, IconCentre.X - IconHalfSide, IconCentre.Y - IconHalfSide, IconCentre.X + IconHalfSide, IconCentre.Y + IconHalfSide, StartGateAngle, Opacity);
            }
        }

        public void ReleasePicture()
        {
            if (sprTrackPicture != null)
            {
                sprTrackPicture.Dispose();
                sprTrackPicture = null;
            }
        }
    }
}
