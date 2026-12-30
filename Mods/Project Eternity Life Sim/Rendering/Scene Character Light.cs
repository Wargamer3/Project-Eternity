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
        // A light of the scene player lights a surface that faces it with this share of its color.
        private const float FacingShare = 0.70710678f;

        // What Lamp Cells.fxh reads: the places of the lamps in the first row, their colors in the second one, then the only cell of the picture, which holds them all.
        private readonly Vector4[] ArrayLampTexel;
        private Texture2D LampTable;
        private int LampCount;
        private bool HasDirection;
        public bool IsShown { get; private set; }

        public SceneCharacterLight()
        {
            ArrayLampTexel = new Vector4[ScenePointLight.SlotCount * 3];
        }

        // RenderWorld: from the scene to what the pane being drawn shows.
        public void Show(GraphicsDevice Device, SceneLighting Lighting, Matrix RenderWorld)
        {
            IsShown = true;
            HasDirection = Lighting.LightDirections.Length > 0;
            LampCount = Math.Min(Lighting.ListPointLight.Count, ScenePointLight.SlotCount);
            for (int L = 0; L < LampCount; L++)
            {
                PointLight Lamp = Lighting.ListPointLight[L];
                ArrayLampTexel[L] = new Vector4(Vector3.Transform(Lamp.Position, RenderWorld), Lamp.Radius);
                ArrayLampTexel[ScenePointLight.SlotCount + L] = new Vector4(Lamp.Color, 0f);
            }

            if (LampCount > 0)
            {
                WriteLampTable(Device);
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
            DirectedLight.Ambient = ScreenLight.FromScreen(Lighting.Ambient);
            DirectedLight.Direction = Vector4.Normalize(Lighting.LightDirections[0]);
            DirectedLight.Color = ScreenLight.GetLightOver(Lighting.Ambient, Lighting.LightColors[0] * FacingShare) / FacingShare;
            if (Lighting.LightDirections.Length > 1)
            {
                Vector4 FillDirection = Vector4.Normalize(Lighting.LightDirections[1]);
                DirectedLight.FillDirection = new Vector3(FillDirection.X, FillDirection.Y, FillDirection.Z);
                DirectedLight.FillColor = ScreenLight.GetLightOver(Lighting.Ambient, Lighting.LightColors[1] * FacingShare) / FacingShare;
            }

            return DirectedLight;
        }

        // The lights of the scene take the place of the light baked in the houses.
        public bool HidesHouseLight()
        {
            return IsShown && HasDirection;
        }

        // Once the effect took the lights of the world.
        public void Apply(Effect Shade)
        {
            if (HasDirection)
            {
                Shade.Parameters["CascadeCast"].SetValue(0f);
                Shade.Parameters["Cloud"].SetValue(0f);
                Shade.Parameters["SkyCast"].SetValue(0f);
                Shade.Parameters["LampCount"].SetValue(0);
            }

            if (LampCount > 0)
            {
                Shade.Parameters["LampCount"].SetValue(LampCount);
                Shade.Parameters["LampSideCells"].SetValue(0f);
                Shade.Parameters["LampTableSize"].SetValue(new Vector2(LampTable.Width, LampTable.Height));
                Shade.Parameters["LampTable"].SetValue(LampTable);
            }
        }

        // Each value of the cell holds up to three lamps, counted from 1; 0 is none.
        private void WriteLampTable(GraphicsDevice Device)
        {
            float[] ArrayNumber = new float[4];
            for (int L = 0; L < LampCount; L++)
            {
                ArrayNumber[L / 3] += (L + 1) * MathF.Pow(256f, L % 3);
            }

            ArrayLampTexel[ScenePointLight.SlotCount * 2] = new Vector4(ArrayNumber[0], ArrayNumber[1], ArrayNumber[2], ArrayNumber[3]);
            if (LampTable == null || LampTable.IsDisposed)
            {
                LampTable = new Texture2D(Device, ScenePointLight.SlotCount, 3, false, SurfaceFormat.Vector4);
            }

            LampTable.SetData(ArrayLampTexel);
        }

        public void Dispose()
        {
            if (LampTable != null)
            {
                LampTable.Dispose();
                LampTable = null;
            }
        }
    }
}
