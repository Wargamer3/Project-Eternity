using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The maps of a model part's metal material, the original's Generic_Mat: its normal texture and the specular texture of KHR_materials_specular,
    /// whose alpha masks the highlight. They are read from the part's glTF without the loader's color processing, which would blacken
    /// the pixels with no alpha. The material's UVs are already multiplied by its DiffuseScale, kept in its extras, which the dirt does not take.
    /// </summary>
    public class ShipPartSurface : IDisposable
    {
        public const string NormalChannel = "Normal";
        public const string SpecularChannel = "SpecularFactor";
        public const string DiffuseScaleExtrasKey = "DiffuseScale";

        public readonly Texture2D NormalTexture;
        public readonly Texture2D SpecularTexture;
        public readonly float DiffuseScale;

        private ShipPartSurface(Texture2D NormalTexture, Texture2D SpecularTexture, float DiffuseScale)
        {
            this.NormalTexture = NormalTexture;
            this.SpecularTexture = SpecularTexture;
            this.DiffuseScale = DiffuseScale;
        }

        /// <summary>
        /// The maps of the material, or null when it lacks a normal or a specular texture.
        /// </summary>
        public static ShipPartSurface Read(GraphicsDevice g, Material PartMaterial)
        {
            byte[] NormalImage = GetImage(PartMaterial, NormalChannel);
            byte[] SpecularImage = GetImage(PartMaterial, SpecularChannel);
            if (NormalImage == null || SpecularImage == null)
            {
                return null;
            }

            return new ShipPartSurface(LoadTexture(g, NormalImage), LoadTexture(g, SpecularImage), GetDiffuseScale(PartMaterial));
        }

        public void Dispose()
        {
            NormalTexture.Dispose();
            SpecularTexture.Dispose();
        }

        private static float GetDiffuseScale(Material PartMaterial)
        {
            JsonObject Extras = PartMaterial.Extras as JsonObject;
            if (Extras == null || !Extras.ContainsKey(DiffuseScaleExtrasKey))
            {
                return 1f;
            }

            return (float)Extras[DiffuseScaleExtrasKey];
        }

        private static byte[] GetImage(Material PartMaterial, string ChannelName)
        {
            MaterialChannel? FoundChannel = PartMaterial.FindChannel(ChannelName);
            if (FoundChannel == null || FoundChannel.Value.Texture == null)
            {
                return null;
            }

            return FoundChannel.Value.Texture.PrimaryImage.Content.Content.ToArray();
        }

        private static Texture2D LoadTexture(GraphicsDevice g, byte[] Image)
        {
            using (MemoryStream ImageStream = new MemoryStream(Image))
            {
                return Texture2D.FromStream(g, ImageStream, null);
            }
        }
    }

    /// <summary>
    /// Draws a model part's metal material as the original's Generic_Mat, in place of the part's basic effect: its texture, normal map
    /// and masked highlight of power 100, lit by the basic effect's lights. The effect is shared by the parts, so each draw sets everything again.
    /// With the wear layers, the dirt replaces the texture and dims the highlight as the wear color's blue goes down, read at UV * 2 as the original does.
    /// </summary>
    public class ShipPartGenericEffect
    {
        /// <summary>
        /// Times the dirt repeats over the part's original UVs.
        /// </summary>
        private const float DirtScale = 2f;

        private readonly Effect GenericEffect;
        private readonly EffectParameter WorldParameter;
        private readonly EffectParameter WorldViewProjectionParameter;
        private readonly EffectParameter WorldInverseTransposeParameter;
        private readonly EffectParameter CameraPositionParameter;
        private readonly EffectParameter TintParameter;
        private readonly EffectParameter EmissiveColorParameter;
        private readonly EffectParameter PartTextureParameter;
        private readonly EffectParameter NormalTextureParameter;
        private readonly EffectParameter SpecularTextureParameter;
        private readonly EffectParameter AmbientLightColorParameter;
        private readonly EffectParameter Light0DirectionParameter;
        private readonly EffectParameter Light0DiffuseColorParameter;
        private readonly EffectParameter Light1DirectionParameter;
        private readonly EffectParameter Light1DiffuseColorParameter;
        private readonly EffectParameter Light2DirectionParameter;
        private readonly EffectParameter Light2DiffuseColorParameter;
        private readonly EffectParameter WearColorParameter;
        private readonly EffectParameter DirtTextureParameter;
        private readonly EffectParameter DirtScaleParameter;
        /// <summary>
        /// The last view the parts were drawn from and the camera's position in it.
        /// </summary>
        private Matrix CameraView;
        private Vector3 CameraPosition;

        public ShipPartGenericEffect(Effect GenericEffect)
        {
            this.GenericEffect = GenericEffect;
            WorldParameter = GenericEffect.Parameters["World"];
            WorldViewProjectionParameter = GenericEffect.Parameters["WorldViewProjection"];
            WorldInverseTransposeParameter = GenericEffect.Parameters["WorldInverseTranspose"];
            CameraPositionParameter = GenericEffect.Parameters["CameraPosition"];
            TintParameter = GenericEffect.Parameters["Tint"];
            EmissiveColorParameter = GenericEffect.Parameters["EmissiveColor"];
            PartTextureParameter = GenericEffect.Parameters["PartTexture"];
            NormalTextureParameter = GenericEffect.Parameters["NormalTexture"];
            SpecularTextureParameter = GenericEffect.Parameters["SpecularTexture"];
            AmbientLightColorParameter = GenericEffect.Parameters["AmbientLightColor"];
            Light0DirectionParameter = GenericEffect.Parameters["Light0Direction"];
            Light0DiffuseColorParameter = GenericEffect.Parameters["Light0DiffuseColor"];
            Light1DirectionParameter = GenericEffect.Parameters["Light1Direction"];
            Light1DiffuseColorParameter = GenericEffect.Parameters["Light1DiffuseColor"];
            Light2DirectionParameter = GenericEffect.Parameters["Light2Direction"];
            Light2DiffuseColorParameter = GenericEffect.Parameters["Light2DiffuseColor"];
            WearColorParameter = GenericEffect.Parameters["WearColor"];
            DirtTextureParameter = GenericEffect.Parameters["DirtTexture"];
            DirtScaleParameter = GenericEffect.Parameters["DirtScale"];
            CameraView = new Matrix();
        }

        /// <param name="Tint">Darkens the part with the hull's burn.</param>
        /// <param name="Wear">Null leaves the part clean.</param>
        /// <param name="WearColor">The ship's vertex colours, as ShipPartWear tells them.</param>
        public EffectPassCollection GetPasses(BasicEffect PartEffect, Matrix World, Matrix View, Matrix Projection, Vector3 Tint, ShipPartSurface Surface,
            ShipPartWear Wear, Vector3 WearColor)
        {
            WorldParameter.SetValue(World);
            WorldViewProjectionParameter.SetValue(World * View * Projection);
            WorldInverseTransposeParameter.SetValue(Matrix.Transpose(Matrix.Invert(World)));
            CameraPositionParameter.SetValue(GetCameraPosition(View));
            TintParameter.SetValue(Tint);
            EmissiveColorParameter.SetValue(PartEffect.EmissiveColor);
            PartTextureParameter.SetValue(PartEffect.Texture);
            NormalTextureParameter.SetValue(Surface.NormalTexture);
            SpecularTextureParameter.SetValue(Surface.SpecularTexture);
            AmbientLightColorParameter.SetValue(PartEffect.AmbientLightColor);
            Light0DirectionParameter.SetValue(PartEffect.DirectionalLight0.Direction);
            Light0DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight0));
            Light1DirectionParameter.SetValue(PartEffect.DirectionalLight1.Direction);
            Light1DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight1));
            Light2DirectionParameter.SetValue(PartEffect.DirectionalLight2.Direction);
            Light2DiffuseColorParameter.SetValue(GetLightColor(PartEffect.DirectionalLight2));
            if (Wear == null)
            {
                WearColorParameter.SetValue(Vector3.One);
            }
            else
            {
                WearColorParameter.SetValue(WearColor);
                DirtTextureParameter.SetValue(Wear.DirtTexture);
            }

            DirtScaleParameter.SetValue(DirtScale / Surface.DiffuseScale);

            return GenericEffect.CurrentTechnique.Passes;
        }

        /// <summary>
        /// The camera's position in the world, worked out again only when the view changes, as the parts of a ship are drawn from the same view.
        /// </summary>
        private Vector3 GetCameraPosition(Matrix View)
        {
            if (View != CameraView)
            {
                CameraView = View;
                CameraPosition = Matrix.Invert(View).Translation;
            }

            return CameraPosition;
        }

        private static Vector3 GetLightColor(DirectionalLight PartLight)
        {
            if (!PartLight.Enabled)
            {
                return Vector3.Zero;
            }

            return PartLight.DiffuseColor;
        }
    }
}
