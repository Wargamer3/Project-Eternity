using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    public sealed class ModelTexture
    {
        public int Index { get; }
        public string Name { get; }
        /// <summary>The decoded image. Its model chooses the alpha convention when uploading textures.</summary>
        public Texture2D Texture { get; }
        /// <summary>True when any texel has an alpha below 255.</summary>
        public bool HasTransparency { get; }

        internal ModelTexture(int Index, string Name, Texture2D Texture, bool HasTransparency)
        {
            this.Index = Index;
            this.Name = Name;
            this.Texture = Texture;
            this.HasTransparency = HasTransparency;
        }
    }
}
