using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The lights a scene puts on the character being drawn, in place of those of the world. With a light of its own direction, the character takes nothing from the world: no sun,
    /// shadow, cloud, lamp nor baked light. With only lights placed at a point, it keeps the sun and the sky, and they take the place of the lamps.
    /// </summary>
    public sealed class SceneCharacterLight : IDisposable
    {
        // The shader reads four packets of lamps for each tile of the screen. With a single texel they are all the same one, so each lamp is added four times.
        private const float LampShare = 0.25f;

        private readonly Vector4[] ArrayLamp;
        private readonly Vector4[] ArrayLampColor;
        // One texel that gives the same lamps to the whole screen.
        private Texture2D LampTile;
        // How many lamps the texel names.
        private int WrittenLampCount;
        private int LampCount;
        private bool HasDirection;
        public bool IsShown { get; private set; }

        public SceneCharacterLight()
        {
            ArrayLamp = new Vector4[ScenePointLight.SlotCount];
            ArrayLampColor = new Vector4[ScenePointLight.SlotCount];
        }

        // RenderWorld: from the scene to what the pane being drawn shows.
        public void Show(GraphicsDevice Device, SceneLighting Lighting, Matrix RenderWorld)
        {
            IsShown = true;
            HasDirection = Lighting.LightDirections.Length > 0;
            LampCount = Math.Min(Lighting.ListPointLight.Count, ArrayLamp.Length);
            for (int L = 0; L < LampCount; L++)
            {
                PointLight Lamp = Lighting.ListPointLight[L];
                ArrayLamp[L] = new Vector4(Vector3.Transform(Lamp.Position, RenderWorld), Lamp.Radius);
                ArrayLampColor[L] = new Vector4(Lamp.Color * LampShare, 0f);
            }

            if (LampCount > 0)
            {
                WriteLampTile(Device);
            }
        }

        public void Hide()
        {
            IsShown = false;
        }

        // The light that comes from a direction. Its fourth part weighs too, as it does for the models the scene player draws itself.
        public static ModelLight GetModelLight(SceneLighting Lighting)
        {
            ModelLight DirectedLight = new ModelLight();
            DirectedLight.UseWorldNormals = true;
            DirectedLight.Ambient = Lighting.Ambient;
            DirectedLight.Direction = Vector4.Normalize(Lighting.LightDirections[0]);
            DirectedLight.Color = Lighting.LightColors[0];
            if (Lighting.LightDirections.Length > 1)
            {
                Vector4 FillDirection = Vector4.Normalize(Lighting.LightDirections[1]);
                DirectedLight.FillDirection = new Vector3(FillDirection.X, FillDirection.Y, FillDirection.Z);
                DirectedLight.FillColor = Lighting.LightColors[1];
            }

            return DirectedLight;
        }

        // Once the effect took the lights of the world.
        public void Apply(Effect Shade)
        {
            if (HasDirection)
            {
                Shade.Parameters["CascadeCast"].SetValue(0f);
                Shade.Parameters["Cloud"].SetValue(0f);
                Shade.Parameters["SkyCast"].SetValue(0f);
                Shade.Parameters["BakedCount"].SetValue(0f);
                Shade.Parameters["CandleCount"].SetValue(0f);
                Shade.Parameters["ShadowCandlePos"].SetValue(Vector4.Zero);
                Shade.Parameters["LampCount"].SetValue(0);
            }

            if (LampCount > 0)
            {
                Shade.Parameters["LampCount"].SetValue(LampCount);
                Shade.Parameters["Lamps"].SetValue(ArrayLamp);
                Shade.Parameters["LampColors"].SetValue(ArrayLampColor);
                Shade.Parameters["LampTiles"].SetValue(LampTile);
            }
        }

        // A texel names four lamps, counted from 1; 0 is none.
        private void WriteLampTile(GraphicsDevice Device)
        {
            if (LampTile == null || LampTile.IsDisposed)
            {
                LampTile = new Texture2D(Device, 1, 1, false, SurfaceFormat.Color);
                WrittenLampCount = 0;
            }

            if (WrittenLampCount == LampCount)
            {
                return;
            }

            byte[] ArrayLampNumber = new byte[4];
            for (int L = 0; L < LampCount; L++)
            {
                ArrayLampNumber[L] = Convert.ToByte(L + 1);
            }

            LampTile.SetData(ArrayLampNumber);
            WrittenLampCount = LampCount;
        }

        public void Dispose()
        {
            if (LampTile != null)
            {
                LampTile.Dispose();
                LampTile = null;
            }
        }
    }
}
