using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One ground as a world shows it: which picture, how large, and the color and the glow it takes. The editor changes all of it.
    public sealed class GroundMaterial
    {
        // The folder of the picture, under GroundPictures.Folder.
        public string Picture;
        // How far the picture goes before it repeats, across it and down it, in units.
        public Vector2 Repeat;
        // Multiplies the color of the picture.
        public Vector3 Tint;
        // How bright the parts of the picture that glow are. 0 for a ground that doesn't.
        public float Glow;

        public GroundMaterial(string Picture, Vector2 Repeat)
        {
            this.Picture = Picture;
            this.Repeat = Repeat;
            Tint = Vector3.One;
        }

        public GroundMaterial(GroundMaterial Source)
        {
            Picture = Source.Picture;
            Repeat = Source.Repeat;
            Tint = Source.Tint;
            Glow = Source.Glow;
        }

        public GroundMaterial(BinaryReader BR)
        {
            Picture = BR.ReadString();
            Repeat = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            Tint = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            Glow = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Picture);
            BW.Write(Repeat.X);
            BW.Write(Repeat.Y);
            BW.Write(Tint.X);
            BW.Write(Tint.Y);
            BW.Write(Tint.Z);
            BW.Write(Glow);
        }
    }
}
