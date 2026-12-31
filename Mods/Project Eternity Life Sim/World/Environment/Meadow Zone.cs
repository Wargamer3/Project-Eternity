using System;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A region of the world with its own ground, snow and sea: the pale meadow of a plain, a burnt mountain, a warm bay.
    public sealed class MeadowZone
    {
        // The layer of a zone that has none.
        public const int NoLayer = -1;
        public const float MostSnow = 3f;

        public string Name;
        // In world coordinates. A full shape covers the whole world.
        public ZoneShape Shape;
        // How far inside its outline the zone takes to reach its full look.
        public float EdgeWidth;
        // Whether the zone has its own grass and bare earth, or leaves those around it as they are.
        public readonly bool HasOwnGrass;
        // The ground of the zone. Its layers and its missing snow follow from the settings below.
        public MeadowLook Look;
        // The place in WorldGrounds.ListLayer of the ground laid over the grass, or NoLayer, and how much of it there is.
        public readonly int Layer;
        public readonly float LayerShare;
        // How thick the snow lies, next to the rest of the world. 0 for a region where none stays.
        public readonly float SnowThickness;
        // The colors of the sea in the region. Null for those of the world.
        public readonly SeaColors Sea;

        public MeadowZone(string Name, ZoneShape Shape, float EdgeWidth, bool HasOwnGrass, MeadowLook Look, int Layer, float LayerShare, float SnowThickness, SeaColors Sea)
        {
            this.Name = Name;
            this.Shape = Shape;
            this.EdgeWidth = EdgeWidth;
            this.HasOwnGrass = HasOwnGrass;
            this.Layer = Layer;
            this.LayerShare = LayerShare;
            this.SnowThickness = SnowThickness;
            this.Sea = Sea;
            SetLook(Look);
        }

        public MeadowZone(BinaryReader BR)
        {
            Name = BR.ReadString();
            Shape = new ZoneShape(BR);
            EdgeWidth = BR.ReadSingle();
            HasOwnGrass = BR.ReadBoolean();
            Vector3 Tint = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            float BladeHeight = BR.ReadSingle();
            float BareShare = BR.ReadSingle();
            Layer = BR.ReadInt32();
            LayerShare = BR.ReadSingle();
            SnowThickness = BR.ReadSingle();
            if (BR.ReadBoolean())
            {
                Sea = new SeaColors(SeaLooks.Northern);
                Sea.Read(BR);
            }

            SetLook(new MeadowLook(Tint, BladeHeight, BareShare));
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            Shape.Save(BW);
            BW.Write(EdgeWidth);
            BW.Write(HasOwnGrass);
            BW.Write(Look.Tint.X);
            BW.Write(Look.Tint.Y);
            BW.Write(Look.Tint.Z);
            BW.Write(Look.BladeHeight);
            BW.Write(Look.BareShare);
            BW.Write(Layer);
            BW.Write(LayerShare);
            BW.Write(SnowThickness);
            BW.Write(Sea != null);
            if (Sea != null)
            {
                Sea.Write(BW);
            }
        }

        private void SetLook(MeadowLook GroundLook)
        {
            Look = new MeadowLook(GroundLook.Tint, GroundLook.BladeHeight, GroundLook.BareShare);
            if (Layer != NoLayer)
            {
                Look.SetLayerShare(Layer, LayerShare);
            }

            Look.MissingSnow = MathHelper.Clamp(1f - SnowThickness, 0f, 1f);
        }

        public bool ChangesGround()
        {
            return (HasOwnGrass && (Look.Tint != Vector3.One || Look.BareShare > 0f)) || Layer != NoLayer || SnowThickness < 1f;
        }

        // The look of a place with the zone over it. Share is what GetShare gives there.
        public MeadowLook GetLookOver(MeadowLook Under, float Share)
        {
            MeadowLook Covering = Look;
            if (!HasOwnGrass)
            {
                Covering.Tint = Under.Tint;
                Covering.BladeHeight = Under.BladeHeight;
                Covering.BareShare = Under.BareShare;
            }

            return MeadowLook.Blend(Under, Covering, Share);
        }

        public bool Overlaps(Vector2 Low, Vector2 High)
        {
            Vector2 ZoneLow;
            Vector2 ZoneHigh;
            if (!GetBounds(out ZoneLow, out ZoneHigh))
            {
                return true;
            }

            return ZoneLow.X <= High.X && ZoneLow.Y <= High.Y && ZoneHigh.X >= Low.X && ZoneHigh.Y >= Low.Y;
        }

        // False for a zone that covers the whole world.
        public bool GetBounds(out Vector2 Low, out Vector2 High)
        {
            Low = Shape.Position;
            High = Shape.Position + Shape.Size;
            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
            {
                Low = Shape.Position - new Vector2(Shape.Radius);
                High = Shape.Position + new Vector2(Shape.Radius);
            }

            return Shape.ZoneShapeType != ZoneShape.ZoneShapeTypes.Full;
        }

        // From 0 outside the zone to 1 past its edge.
        public float GetShare(Vector2 Place)
        {
            float Inside = float.MaxValue;
            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
            {
                Inside = Shape.Radius - Vector2.Distance(Place, Shape.Position);
            }
            else if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Rectangle)
            {
                Vector2 FromLow = Place - Shape.Position;
                Vector2 FromHigh = Shape.Position + Shape.Size - Place;
                Inside = Math.Min(Math.Min(FromLow.X, FromLow.Y), Math.Min(FromHigh.X, FromHigh.Y));
            }

            if (Inside <= 0f)
            {
                return 0f;
            }

            if (Inside >= EdgeWidth)
            {
                return 1f;
            }

            return MathHelper.SmoothStep(0f, 1f, Inside / EdgeWidth);
        }
    }
}
