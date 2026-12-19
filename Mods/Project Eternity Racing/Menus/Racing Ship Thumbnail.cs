using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a craft's tile shows through ShipThumb_Mat. A stock craft's tile is its class's thumbnail tinted with the craft's paint, whose settings
    /// are copied as the original copies the paint material's into the tile's (0x82C5FE00): its colours made linear again, as the paints keep the original's linear colours raised to 1 / 2.2, its metallic, two-tone
    /// and custom texture switches, and the custom texture. Other tiles leave the paint out: a player's craft's is the render of the craft in
    /// ship_thumb_render, which brightens it, times 1.35 plus 0.3, and the garage's new craft tile is its picture in ship_new, times 1 plus 0.
    /// </summary>
    public class RacingShipThumbnail
    {
        public const float RenderMultiply = 1.35f;
        public const float RenderAdd = 0.3f;
        public const float PlainMultiply = 1f;
        public const float PlainAdd = 0f;

        public readonly Texture2D sprPicture;
        public readonly Vector3 PaintColour1;
        public readonly Vector3 PaintColour2;
        public readonly float MetallicShare;
        public readonly float TwoToneShare;
        public readonly float CustomPaintShare;
        /// <summary>
        /// The picture when the paint has no custom texture, or when its texture is missing, as the ship then shows its colour.
        /// </summary>
        public readonly Texture2D sprCustomPaint;
        public readonly float Multiply;
        public readonly float Add;

        /// <summary>
        /// A stock craft's class thumbnail in the craft's paint.
        /// </summary>
        public RacingShipThumbnail(ContentManager Content, Texture2D sprClassThumbnail, ShipPaint Paint)
        {
            sprPicture = sprClassThumbnail;
            PaintColour1 = LinearColor.FromDisplay(Paint.GetBaseColor().ToVector3());
            PaintColour2 = LinearColor.FromDisplay(Paint.GetBaseColor2().ToVector3());
            MetallicShare = 0f;
            if (Paint.IsMetallic)
            {
                MetallicShare = 1f;
            }

            TwoToneShare = 0f;
            if (Paint.IsTwoTone)
            {
                TwoToneShare = 1f;
            }

            CustomPaintShare = 0f;
            sprCustomPaint = sprClassThumbnail;
            if (Paint.HasCustomTexture() && File.Exists("Content/" + Paint.CustomTexturePath + ".xnb"))
            {
                CustomPaintShare = 1f;
                sprCustomPaint = Content.Load<Texture2D>(Paint.CustomTexturePath);
            }

            Multiply = PlainMultiply;
            Add = PlainAdd;
        }

        /// <summary>
        /// A picture without paint, brightened as its material instance does.
        /// </summary>
        public RacingShipThumbnail(Texture2D sprPicture, float Multiply, float Add)
        {
            this.sprPicture = sprPicture;
            PaintColour1 = Vector3.Zero;
            PaintColour2 = Vector3.Zero;
            MetallicShare = 0f;
            TwoToneShare = 0f;
            CustomPaintShare = 0f;
            sprCustomPaint = sprPicture;
            this.Multiply = Multiply;
            this.Add = Add;
        }
    }
}
