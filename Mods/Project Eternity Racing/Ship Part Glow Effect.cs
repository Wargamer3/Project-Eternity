using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An unlit material of a model part, as the Fatal Inertia Explorer writes it in the material's extras under ExtrasKey: its kind and its glow,
    /// the original's LightColour or GlowColour times its alpha. A thruster glow's cloud is the material's base color texture, read from the glTF
    /// without the loader's color processing, which would blacken the pixels with no alpha.
    /// </summary>
    public class ShipPartGlow : IDisposable
    {
        /// <summary>
        /// Light: Light_Mat, a lamp in its own glow. ThrusterGlow: ThrusterGlow_Mat, a nozzle in the engine's thruster glow times its cloud.
        /// AntiGravityPad: AntiGravityPad_Mat, a hover pad in the engine's thruster glow. Hidden: a masked material that clips every pixel.
        /// Black: an unlit material without emissive color.
        /// </summary>
        public enum Kinds { Light, ThrusterGlow, AntiGravityPad, Hidden, Black }

        public const string ExtrasKey = "ShipGlow";
        public const string GlowTextureChannel = "BaseColor";

        public readonly Kinds Kind;
        /// <summary>
        /// The material's own glow, linear; the thruster glow and hover pads take the engine's instead, as the original sets it on them.
        /// </summary>
        public readonly Vector3 Glow;
        /// <summary>
        /// Null when the material has no texture.
        /// </summary>
        public readonly Texture2D GlowTexture;

        private ShipPartGlow(Kinds Kind, Vector3 Glow, Texture2D GlowTexture)
        {
            this.Kind = Kind;
            this.Glow = Glow;
            this.GlowTexture = GlowTexture;
        }

        /// <summary>
        /// The material's glow, or null when it is not unlit.
        /// </summary>
        public static ShipPartGlow Read(GraphicsDevice g, Material PartMaterial)
        {
            JsonObject Extras = PartMaterial.Extras as JsonObject;
            if (Extras == null || !Extras.ContainsKey(ExtrasKey))
            {
                return null;
            }

            JsonNode ShipGlow = Extras[ExtrasKey];
            JsonArray GlowColour = ShipGlow["GlowColour"].AsArray();
            Vector3 Glow = new Vector3((float)GlowColour[0], (float)GlowColour[1], (float)GlowColour[2]) * (float)GlowColour[3];
            return new ShipPartGlow(GetKind((string)ShipGlow["Kind"]), Glow, LoadGlowTexture(g, PartMaterial));
        }

        public void Dispose()
        {
            if (GlowTexture != null)
            {
                GlowTexture.Dispose();
            }
        }

        private static Kinds GetKind(string KindName)
        {
            switch (KindName)
            {
                case "Light":
                    return Kinds.Light;

                case "ThrusterGlow":
                    return Kinds.ThrusterGlow;

                case "AntiGravityPad":
                    return Kinds.AntiGravityPad;

                case "Hidden":
                    return Kinds.Hidden;

                default:
                    return Kinds.Black;
            }
        }

        private static Texture2D LoadGlowTexture(GraphicsDevice g, Material PartMaterial)
        {
            MaterialChannel? FoundChannel = PartMaterial.FindChannel(GlowTextureChannel);
            if (FoundChannel == null || FoundChannel.Value.Texture == null)
            {
                return null;
            }

            using (MemoryStream ImageStream = new MemoryStream(FoundChannel.Value.Texture.PrimaryImage.Content.Content.ToArray()))
            {
                return Texture2D.FromStream(g, ImageStream, null);
            }
        }
    }

    /// <summary>
    /// Draws a model part's unlit materials in place of the part's basic effect, as the original's Light_Mat, ThrusterGlow_Mat
    /// and AntiGravityPad_Mat: the glow times the texture, made linear as the original reads it as sRGB. ThrusterGlow_Mat pans its cloud
    /// at ThrusterGlowPanSpeed a second. A hidden material clips every pixel. The effect is shared by the parts, so each draw sets everything again.
    /// </summary>
    public class ShipPartGlowEffect
    {
        private static readonly Vector2 ThrusterGlowPanSpeed = new Vector2(2f, 2f);

        private readonly Effect GlowEffect;
        private readonly EffectParameter WorldViewProjectionParameter;
        private readonly EffectParameter GlowColorParameter;
        private readonly EffectParameter TextureOffsetParameter;
        private readonly EffectParameter TextureShareParameter;
        private readonly EffectParameter GlowTextureParameter;
        private readonly EffectTechnique HiddenTechnique;
        private readonly EffectTechnique GlowTechnique;
        /// <summary>
        /// The engine's thruster glow, which the original sets as the GlowColour of the nozzles and hover pads.
        /// </summary>
        public Vector3 EngineGlow;
        /// <summary>
        /// Seconds the ship has run, which pans the nozzles' cloud.
        /// </summary>
        public float Time;

        public ShipPartGlowEffect(Effect GlowEffect)
        {
            this.GlowEffect = GlowEffect;
            WorldViewProjectionParameter = GlowEffect.Parameters["WorldViewProjection"];
            GlowColorParameter = GlowEffect.Parameters["GlowColor"];
            TextureOffsetParameter = GlowEffect.Parameters["TextureOffset"];
            TextureShareParameter = GlowEffect.Parameters["TextureShare"];
            GlowTextureParameter = GlowEffect.Parameters["GlowTexture"];
            HiddenTechnique = GlowEffect.Techniques["Hidden"];
            GlowTechnique = GlowEffect.Techniques["Glow"];
        }

        public EffectPassCollection GetPasses(Matrix World, Matrix View, Matrix Projection, ShipPartGlow Glow)
        {
            WorldViewProjectionParameter.SetValue(World * View * Projection);
            if (Glow.Kind == ShipPartGlow.Kinds.Hidden)
            {
                GlowEffect.CurrentTechnique = HiddenTechnique;
                return GlowEffect.CurrentTechnique.Passes;
            }

            GlowEffect.CurrentTechnique = GlowTechnique;
            GlowColorParameter.SetValue(GetGlowColor(Glow));
            TextureOffsetParameter.SetValue(Vector2.Zero);
            if (Glow.Kind == ShipPartGlow.Kinds.ThrusterGlow)
            {
                TextureOffsetParameter.SetValue(ThrusterGlowPanSpeed * Time);
            }

            if (Glow.GlowTexture == null)
            {
                TextureShareParameter.SetValue(0f);
            }
            else
            {
                TextureShareParameter.SetValue(1f);
                GlowTextureParameter.SetValue(Glow.GlowTexture);
            }

            return GlowEffect.CurrentTechnique.Passes;
        }

        private Vector3 GetGlowColor(ShipPartGlow Glow)
        {
            switch (Glow.Kind)
            {
                case ShipPartGlow.Kinds.ThrusterGlow:
                case ShipPartGlow.Kinds.AntiGravityPad:
                    return EngineGlow;

                case ShipPartGlow.Kinds.Black:
                    return Vector3.Zero;

                default:
                    return Glow.Glow;
            }
        }
    }
}
