using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One kind of river or lake of a world: the colors of its water, its froth and its current, then the ground it lies on and the gravel of its banks.
    public sealed class WaterLook
    {
        public string Name;
        public Vector3 Shallow;
        public Vector3 Deep;
        // How white the water froths along its banks and where it falls, and how much the light breaks over it, from 0 to 1.
        public float BankFroth;
        public float FallFroth;
        public float BrokenLight;
        public float Shine;
        // How much of it is the thin layers of a clear stream, from 0 to 1, then their picture, under WaterDraw.CurrentFolder, how fast they run, 1 for a brook,
        // and their color.
        public float CurrentShare;
        public string CurrentPicture;
        public float CurrentSpeed;
        public Vector3 CurrentTint;
        // What lies under the water, and how much of it shows, from 0 for the ground that is there anyway to 1.
        public readonly GroundMaterial Bed;
        public float BedShare;
        // Along the banks, as wide as each river says.
        public readonly GroundMaterial Gravel;

        public WaterLook(string Name, Vector3 Shallow, Vector3 Deep, float Shine)
        {
            this.Name = Name;
            this.Shallow = Shallow;
            this.Deep = Deep;
            this.Shine = Shine;
            CurrentPicture = "Brook";
            CurrentSpeed = 1f;
            CurrentTint = new Vector3(0.64f, 0.68f, 0.66f);
            Bed = new GroundMaterial("Stream Stones", new Vector2(176f));
            Gravel = new GroundMaterial("Gravel", new Vector2(64f));
        }

        public WaterLook(WaterLook Source)
        {
            Name = Source.Name;
            Shallow = Source.Shallow;
            Deep = Source.Deep;
            BankFroth = Source.BankFroth;
            FallFroth = Source.FallFroth;
            BrokenLight = Source.BrokenLight;
            Shine = Source.Shine;
            CurrentShare = Source.CurrentShare;
            CurrentPicture = Source.CurrentPicture;
            CurrentSpeed = Source.CurrentSpeed;
            CurrentTint = Source.CurrentTint;
            Bed = new GroundMaterial(Source.Bed);
            BedShare = Source.BedShare;
            Gravel = new GroundMaterial(Source.Gravel);
        }

        public WaterLook(BinaryReader BR)
        {
            Name = BR.ReadString();
            Shallow = ReadColor(BR);
            Deep = ReadColor(BR);
            BankFroth = BR.ReadSingle();
            FallFroth = BR.ReadSingle();
            BrokenLight = BR.ReadSingle();
            Shine = BR.ReadSingle();
            CurrentShare = BR.ReadSingle();
            CurrentPicture = BR.ReadString();
            CurrentSpeed = BR.ReadSingle();
            CurrentTint = ReadColor(BR);
            Bed = new GroundMaterial(BR);
            BedShare = BR.ReadSingle();
            Gravel = new GroundMaterial(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            WriteColor(BW, Shallow);
            WriteColor(BW, Deep);
            BW.Write(BankFroth);
            BW.Write(FallFroth);
            BW.Write(BrokenLight);
            BW.Write(Shine);
            BW.Write(CurrentShare);
            BW.Write(CurrentPicture);
            BW.Write(CurrentSpeed);
            WriteColor(BW, CurrentTint);
            Bed.Write(BW);
            BW.Write(BedShare);
            Gravel.Write(BW);
        }

        private static Vector3 ReadColor(BinaryReader BR)
        {
            float Red = BR.ReadSingle();
            float Green = BR.ReadSingle();
            float Blue = BR.ReadSingle();
            return new Vector3(Red, Green, Blue);
        }

        private static void WriteColor(BinaryWriter BW, Vector3 Color)
        {
            BW.Write(Color.X);
            BW.Write(Color.Y);
            BW.Write(Color.Z);
        }

        // What the vertices of this water carry.
        public WaterLookStyle GetStyle()
        {
            WaterLookStyle Style = new WaterLookStyle();
            Style.Shallow = new Vector4(Shallow, 1f);
            Style.Deep = new Vector4(Deep, 1f);
            Style.Strengths = new Vector4(BankFroth, BrokenLight, FallFroth, 0f);
            Style.Specular = Shine;
            Style.StreamShare = CurrentShare;
            return Style;
        }
    }
}
