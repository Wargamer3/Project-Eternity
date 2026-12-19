using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The wear layers the original's ship paint and metal blend in by the ship's vertex colours, the same for every ship:
    /// dirt (blue), damage (red) and crumpling (green), plus the glass's own damage. The Fatal Inertia Explorer writes them in a Wear folder
    /// beside the ship types. Their alpha is kept, as it says where the dirt and the damage show, so Content.mgcb builds them without premultiplied alpha.
    /// The wear color stands for the vertex colours: 1 is clean, a lower blue is dirtier, a lower red more damaged, a lower green more crumpled.
    /// The original lowers them around each hit; here one color wears the whole ship. The content manager owns the textures.
    /// </summary>
    public class ShipPartWear
    {
        public const string WearFolder = "Wear";
        private const string DirtName = "Dirt";
        private const string DamageName = "Damage";
        private const string DamageNormalName = "DamageNormal";
        private const string CrumpleName = "Crumple";
        private const string GlassDamageName = "GlassDamage";
        private const string GlassDamageNormalName = "GlassDamageNormal";

        public readonly Texture2D DirtTexture;
        public readonly Texture2D DamageTexture;
        /// <summary>
        /// Its alpha also dims the reflection where the paint is damaged.
        /// </summary>
        public readonly Texture2D DamageNormalTexture;
        public readonly Texture2D CrumpleTexture;
        public readonly Texture2D GlassDamageTexture;
        public readonly Texture2D GlassDamageNormalTexture;

        private ShipPartWear(ContentManager Content, string FolderPath)
        {
            DirtTexture = Content.Load<Texture2D>(FolderPath + "/" + DirtName);
            DamageTexture = Content.Load<Texture2D>(FolderPath + "/" + DamageName);
            DamageNormalTexture = Content.Load<Texture2D>(FolderPath + "/" + DamageNormalName);
            CrumpleTexture = Content.Load<Texture2D>(FolderPath + "/" + CrumpleName);
            GlassDamageTexture = Content.Load<Texture2D>(FolderPath + "/" + GlassDamageName);
            GlassDamageNormalTexture = Content.Load<Texture2D>(FolderPath + "/" + GlassDamageNormalName);
        }

        /// <summary>
        /// The layers of the content folder, such as Racing/Ships/Wear, or null when one is missing.
        /// </summary>
        public static ShipPartWear Load(ContentManager Content, string FolderPath)
        {
            string[] ArrayName = { DirtName, DamageName, DamageNormalName, CrumpleName, GlassDamageName, GlassDamageNormalName };
            foreach (string ActiveName in ArrayName)
            {
                if (!File.Exists("Content/" + FolderPath + "/" + ActiveName + ".xnb"))
                {
                    return null;
                }
            }

            return new ShipPartWear(Content, FolderPath);
        }

        /// <summary>
        /// The vertex colours of a ship with the damage share of its hull and the dirt share, both from 0 for clean to 1:
        /// the damage lowers the red and the green together, the dirt the blue.
        /// </summary>
        public static Vector3 GetWearColor(float DamageShare, float DirtShare)
        {
            return new Vector3(1f - DamageShare, 1f - DamageShare, 1f - DirtShare);
        }
    }

    /// <summary>
    /// A model part's material that keeps its own MasterPaint_Mat paint rather than the ship's, such as a canopy's glass,
    /// as the Fatal Inertia Explorer writes it in the material's extras. Its color is the material's base color.
    /// Glass reflects more, with a Fresnel bias of 0.98, and takes the glass's damage.
    /// </summary>
    public class ShipPartFixedPaint
    {
        public const string ExtrasKey = "FixedPaint";

        public readonly Vector3 Color;
        public readonly bool IsGlass;
        public readonly bool IsMetallic;
        public readonly float MetallicMultiplier;
        public readonly float MetallicExponent;
        public readonly bool HasEnvironment;

        private ShipPartFixedPaint(Vector3 Color, JsonNode FixedPaint)
        {
            this.Color = Color;
            IsGlass = (bool)FixedPaint["IsGlass"];
            IsMetallic = (bool)FixedPaint["IsMetallic"];
            MetallicMultiplier = (float)FixedPaint["MetallicMultiplier"];
            MetallicExponent = (float)FixedPaint["MetallicExponent"];
            HasEnvironment = (bool)FixedPaint["HasEnvironment"];
        }

        /// <summary>
        /// The material's paint, or null when it has none.
        /// </summary>
        public static ShipPartFixedPaint Read(Material PartMaterial)
        {
            JsonObject Extras = PartMaterial.Extras as JsonObject;
            if (Extras == null || !Extras.ContainsKey(ExtrasKey))
            {
                return null;
            }

            System.Numerics.Vector4 BaseColor = System.Numerics.Vector4.One;
            MaterialChannel? BaseColorChannel = PartMaterial.FindChannel("BaseColor");
            if (BaseColorChannel != null)
            {
                BaseColor = BaseColorChannel.Value.Color;
            }

            return new ShipPartFixedPaint(new Vector3(BaseColor.X, BaseColor.Y, BaseColor.Z), Extras[ExtrasKey]);
        }
    }
}
