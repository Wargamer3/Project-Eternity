using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen.Rendering
{
    public class BoardDirectionalLight
    {
        public float Pitch;
        public float Yaw;
        public Vector3 Color;

        public BoardDirectionalLight(float Pitch, float Yaw, Vector3 Color)
        {
            this.Pitch = Pitch;
            this.Yaw = Yaw;
            this.Color = Color;
        }

        public BoardDirectionalLight(BinaryReader BR)
        {
            Pitch = BR.ReadSingle();
            Yaw = BR.ReadSingle();
            Color = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        public BoardDirectionalLight(BoardDirectionalLight Clone)
        {
            Pitch = Clone.Pitch;
            Yaw = Clone.Yaw;
            Color = Clone.Color;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Pitch);
            BW.Write(Yaw);
            BW.Write(Color.X);
            BW.Write(Color.Y);
            BW.Write(Color.Z);
        }
    }
}
