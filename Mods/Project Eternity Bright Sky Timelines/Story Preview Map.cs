using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light and the sky of the map a scene of Dark Cloud 2 is previewed on. The map's file has the light the game gives its characters and its parts, 1 keeping
    /// the colours of the pictures, and the colours of its sky; the clouds are in the file beside it.
    /// </summary>
    public class StoryPreviewMap
    {
        private const string SkyEnd = " Sky.glb";
        private const string MapEnd = " Map.glb";
        private const float BrightestLight = 255f / 128f;

        /// <summary>
        /// The lights in the space of the map, for its characters and for itself.
        /// </summary>
        public readonly DungeonLighting CharacterLighting;
        public readonly SceneLighting MapLighting;

        private readonly GraphicsDevice Device;
        private readonly string MapPath;
        private readonly DateTime WriteTime;
        private readonly GridSkyRing Ring;

        /// <summary>
        /// What is behind everything, as in the game: the colour of the sky's top.
        /// </summary>
        private readonly Color BackColor;

        /// <summary>
        /// Null for a map without a sky.
        /// </summary>
        private readonly CharacterModel Clouds;

        public StoryPreviewMap(GraphicsDevice Device, ContentManager Content, string MapPath)
        {
            this.Device = Device;
            this.MapPath = MapPath;
            WriteTime = File.GetLastWriteTimeUtc(MapPath);
            JsonObject Lights = ModelRoot.Load(MapPath).Extras as JsonObject;
            CharacterLighting = new DungeonLighting();
            CharacterLighting.Ambient = ReadVector(Lights["Ambient"]);
            MapLighting = new SceneLighting();
            MapLighting.LightDirections = new Vector4[DungeonLighting.LightCount];
            MapLighting.LightColors = new Vector3[DungeonLighting.LightCount];
            MapLighting.BrightestLight = BrightestLight;
            MapLighting.Ambient = ReadVector(Lights["MapAmbient"]);
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                CharacterLighting.ArrayLightDirection[L] = ReadVector(Lights["LightDirections"][L]);
                CharacterLighting.ArrayLightColor[L] = ReadVector(Lights["LightColors"][L]);
                MapLighting.LightDirections[L] = new Vector4(ReadVector(Lights["MapLightDirections"][L]), 0f);
                MapLighting.LightColors[L] = ReadVector(Lights["MapLightColors"][L]);
            }

            string SkyPath = MapPath.Substring(0, MapPath.Length - MapEnd.Length) + SkyEnd;
            BackColor = new Color(ReadVector(Lights["SkyTop"]));
            Ring = null;
            Clouds = null;
            if (File.Exists(SkyPath))
            {
                Ring = new GridSkyRing(Device);
                Ring.SetColors(BackColor, new Color(ReadVector(Lights["SkyFoot"])));
                Clouds = new CharacterModel(Device, Content, SkyPath);
            }
        }

        public static bool IsMap(string ModelPath)
        {
            return ModelPath.EndsWith(MapEnd, StringComparison.Ordinal);
        }

        private static Vector3 ReadVector(JsonNode Numbers)
        {
            return new Vector3(Numbers[0].GetValue<float>(), Numbers[1].GetValue<float>(), Numbers[2].GetValue<float>());
        }

        /// <summary>
        /// Whether it is that map as its file is now.
        /// </summary>
        public bool IsFor(GraphicsDevice Device, string MapPath)
        {
            return this.Device == Device && this.MapPath == MapPath && File.GetLastWriteTimeUtc(MapPath) == WriteTime;
        }

        /// <summary>
        /// The sky goes along with the camera, behind everything.
        /// </summary>
        public void DrawSky(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            Device.Clear(ClearOptions.Target, BackColor, 1f, 0);
            if (Clouds == null)
            {
                return;
            }

            DepthStencilState OldDepth = Device.DepthStencilState;
            RasterizerState OldRasterizer = Device.RasterizerState;
            Matrix SkyProjection = GridSkyRing.GetSkyProjection(Projection);
            Vector3 Eye = Matrix.Invert(View).Translation;
            Matrix Place = Matrix.CreateTranslation(Eye.X, 0f, Eye.Z);
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Ring.Draw(Device, View, SkyProjection, Place);
            Clouds.SetUnlit();
            Clouds.SetColor(new Vector3(CharacterModel.FullIntensity));
            Clouds.Draw(Device, new GameTime(), ModelEffect, View, SkyProjection, Place, 1f);
            Device.DepthStencilState = OldDepth;
            Device.RasterizerState = OldRasterizer;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
        }

        public void Dispose()
        {
            if (Clouds != null)
            {
                Clouds.Dispose();
                Ring.Dispose();
            }
        }
    }
}
