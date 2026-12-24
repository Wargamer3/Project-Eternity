using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the preview of a scene takes from the map it plays on: its lights, its wind and what the scene's own models do not show of it, a town's sky or a
    /// dungeon's floor. The last one is kept for the next preview, since the editor loads its preview again after many of its changes.
    /// </summary>
    public class ScenePreviewMap
    {
        /// <summary>
        /// The hour a new game's clock starts at.
        /// </summary>
        public const float ShownHour = 10f;

        /// <summary>
        /// A strip of two triangles over the whole picture.
        /// </summary>
        private const int BackgroundCornerCount = 4;

        private static ScenePreviewMap KeptMap = null;

        /// <summary>
        /// Null for a map without lights, such as a folder that only holds characters.
        /// </summary>
        public readonly DungeonLighting Lighting;

        /// <summary>
        /// Null where no wind blows.
        /// </summary>
        public readonly DungeonWind Wind;

        private readonly GraphicsDevice Device;
        private readonly string Folder;
        private readonly DateTime WriteTime;
        private readonly DungeonSky Sky;
        private readonly ScenePreviewFloor Floor;

        /// <summary>
        /// A town's or a house's, null for a dungeon's floor.
        /// </summary>
        private readonly DungeonPartSet MapSet;

        /// <summary>
        /// Fills the picture with the map's background colour.
        /// </summary>
        private readonly VertexPositionColor[] ArrayBackgroundCorner;
        private readonly BasicEffect BackgroundEffect;

        /// <summary>
        /// The shadows of the picture under way: the characters', then the map's own.
        /// </summary>
        public readonly DungeonShadows Shadows;

        /// <summary>
        /// Null until a scene shows them.
        /// </summary>
        private ScenePreviewMapShadow MapShadow;

        /// <summary>
        /// The state of the device before a draw.
        /// </summary>
        private BlendState PreviousBlend;
        private DepthStencilState PreviousDepth;
        private RasterizerState PreviousRaster;
        private SamplerState PreviousSampler;

        private ScenePreviewMap(GraphicsDevice Device, ContentManager Content, string Folder)
        {
            this.Device = Device;
            this.Folder = Folder;
            Lighting = null;
            Wind = null;
            Sky = null;
            Floor = null;
            MapSet = null;
            MapShadow = null;
            Shadows = new DungeonShadows(Device);
            ArrayBackgroundCorner = new VertexPositionColor[BackgroundCornerCount];
            BackgroundEffect = new BasicEffect(Device);
            BackgroundEffect.VertexColorEnabled = true;
            if (ScenePreviewFloor.HasFloor(Folder))
            {
                WriteTime = DateTime.MinValue;
                Floor = new ScenePreviewFloor(Content, Folder);
                Lighting = Floor.PartSet.Lighting;
                return;
            }

            DungeonSceneMap Map = CreateMap(Folder);
            string ConfigPath = BrightSkyContent.DataPath + Map.ConfigPath;
            WriteTime = File.GetLastWriteTimeUtc(ConfigPath);
            if (!File.Exists(ConfigPath))
            {
                return;
            }

            MapSet = new DungeonPartSet(ConfigPath);
            MapSet.SetClock(ShownHour);
            Lighting = MapSet.Lighting;
            if (!Map.IsInterior)
            {
                Wind = new DungeonWind(new Random(0));
                Wind.Set(MapSet.WindDirection, MapSet.WindVelocity);
            }

            if (DungeonSky.HasSky(MapSet))
            {
                Sky = new DungeonSky(Device, Content, MapSet, Map.Folder, new List<string>());
            }
        }

        /// <summary>
        /// The map of that folder of the game's data (see CreateMap).
        /// </summary>
        public static ScenePreviewMap Load(GraphicsDevice Device, ContentManager Content, string Folder)
        {
            ScenePreviewMap LoadedMap = KeptMap;
            KeptMap = null;
            if (LoadedMap != null && LoadedMap.IsFor(Device, Folder))
            {
                return LoadedMap;
            }

            if (LoadedMap != null)
            {
                LoadedMap.Dispose();
            }

            return new ScenePreviewMap(Device, Content, Folder);
        }

        /// <summary>
        /// Keeps the map for the next preview, in place of the one kept before.
        /// </summary>
        public void Keep()
        {
            if (KeptMap != null)
            {
                KeptMap.Dispose();
            }

            KeptMap = this;
        }

        /// <summary>
        /// Whether the scene plays on a dungeon's floor.
        /// </summary>
        public bool IsDungeonFloor
        {
            get
            {
                return Floor != null;
            }
        }

        /// <summary>
        /// Fills the picture with the background colour of the map, which the game clears its screen with even for a scene that leaves the map out. Only
        /// the picture's part of the screen, which a clear would not keep to.
        /// </summary>
        public void DrawBackground()
        {
            Color BackgroundColor = Color.Black;
            if (Floor != null)
            {
                BackgroundColor = Floor.PartSet.BackgroundColor;
            }
            else if (MapSet != null)
            {
                BackgroundColor = MapSet.BackgroundColor;
            }

            ArrayBackgroundCorner[0] = new VertexPositionColor(new Vector3(-1f, 1f, 0f), BackgroundColor);
            ArrayBackgroundCorner[1] = new VertexPositionColor(new Vector3(1f, 1f, 0f), BackgroundColor);
            ArrayBackgroundCorner[2] = new VertexPositionColor(new Vector3(-1f, -1f, 0f), BackgroundColor);
            ArrayBackgroundCorner[3] = new VertexPositionColor(new Vector3(1f, -1f, 0f), BackgroundColor);
            KeepState();
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass ActivePass in BackgroundEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayBackgroundCorner, 0, BackgroundCornerCount - 2);
            }

            RestoreState();
        }

        /// <summary>
        /// Draws the sky and, for a scene that has no model of the map itself, the dungeon's floor. Lights are those of the moment.
        /// </summary>
        public void Draw(DungeonLighting Lights, bool HasMapModel, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, float StoryFrame)
        {
            if (Sky == null && (Floor == null || HasMapModel))
            {
                return;
            }

            KeepState();
            bool WasFogEnabled = ModelEffect.FogEnabled;
            float PreviousFogStart = ModelEffect.FogStart;
            float PreviousFogEnd = ModelEffect.FogEnd;
            Vector3 PreviousFogColor = ModelEffect.FogColor;

            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            if (Sky != null)
            {
                Sky.SetFrames(StoryFrame);
                Sky.Draw(Device, new GameTime(), ModelEffect, View, Projection, Matrix.Invert(View).Translation);
            }

            if (Floor != null && !HasMapModel)
            {
                Floor.PartSet.ApplyFog(ModelEffect, true);
                Floor.Draw(Device, Lights, ModelEffect, View, Projection);
            }

            ModelEffect.FogEnabled = WasFogEnabled;
            ModelEffect.FogStart = PreviousFogStart;
            ModelEffect.FogEnd = PreviousFogEnd;
            ModelEffect.FogColor = PreviousFogColor;
            RestoreState();
        }

        /// <summary>
        /// The way the shadows fall in these lights.
        /// </summary>
        public Vector3 GetShadowDirection(DungeonLighting Lights)
        {
            if (Floor != null)
            {
                return DungeonShadows.GetShadowDirection(Lights.ArrayLightDirection[0]);
            }

            return DungeonShadows.GetTownDirection(Lights.ArrayLightDirection[0]);
        }

        /// <summary>
        /// Draws the shadows of the characters added since the picture began.
        /// </summary>
        public void DrawCharacterShadows(Matrix View, Matrix Projection)
        {
            KeepState();
            if (Floor != null)
            {
                Shadows.Draw(View, Projection);
            }
            else
            {
                Shadows.DrawTown(View, Projection);
            }

            RestoreState();
        }

        /// <summary>
        /// Draws the shadows of a town's own parts on all that is drawn. MapModelPath is the model that shows the map.
        /// </summary>
        public void DrawMapShadows(string MapModelPath, DungeonLighting Lights, Matrix View, Matrix Projection)
        {
            if (Floor != null)
            {
                return;
            }

            if (MapShadow == null || MapShadow.MapModelPath != MapModelPath)
            {
                MapShadow = new ScenePreviewMapShadow(MapModelPath);
            }

            KeepState();
            MapShadow.Draw(Shadows, MapSet, GetShadowDirection(Lights), View, Projection);
            RestoreState();
        }

        private void KeepState()
        {
            PreviousBlend = Device.BlendState;
            PreviousDepth = Device.DepthStencilState;
            PreviousRaster = Device.RasterizerState;
            PreviousSampler = Device.SamplerStates[0];
        }

        private void RestoreState()
        {
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
            Device.SamplerStates[0] = PreviousSampler;
        }

        private void Dispose()
        {
            BackgroundEffect.Dispose();
            if (Sky != null)
            {
                Sky.Dispose();
            }

            if (Floor != null)
            {
                Floor.Dispose();
            }
        }

        private bool IsFor(GraphicsDevice Device, string Folder)
        {
            if (this.Device != Device || this.Folder != Folder)
            {
                return false;
            }

            return Floor != null || File.GetLastWriteTimeUtc(BrightSkyContent.DataPath + CreateMap(Folder).ConfigPath) == WriteTime;
        }

        /// <summary>
        /// A map or, for a folder such as gedit/e01/in/i01h02, the interior of a house by day.
        /// </summary>
        public static DungeonSceneMap CreateMap(string Folder)
        {
            string InteriorSeparator = "/" + DungeonSceneMap.InteriorFolder + "/";
            int InteriorIndex = Folder.IndexOf(InteriorSeparator, StringComparison.Ordinal);
            if (InteriorIndex < 0)
            {
                return new DungeonSceneMap(DungeonSceneMap.NoScene, Folder);
            }

            DungeonSceneMap TownMap = new DungeonSceneMap(DungeonSceneMap.NoScene, Folder.Substring(0, InteriorIndex));
            return new DungeonSceneMap(TownMap, Folder.Substring(InteriorIndex + InteriorSeparator.Length), DungeonPartSet.DayPeriod);
        }
    }
}
