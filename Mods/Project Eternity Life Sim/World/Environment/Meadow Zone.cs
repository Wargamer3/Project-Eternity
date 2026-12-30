using System;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A part of the world whose grass has its own look: the pale meadow of a plain, the short grass of a village green, a trodden yard.
    public sealed class MeadowZone
    {
        // What the zone is made of, under its tint and its patches of earth.
        public enum Grounds { Meadow, Moss, Sand }

        public string Name;
        // In world coordinates. A full shape covers the whole world.
        public ZoneShape Shape;
        // How far inside its outline the zone takes to reach its full look.
        public float EdgeWidth;
        public MeadowLook Look;
        public Grounds Ground;

        public MeadowZone(string Name, ZoneShape Shape, float EdgeWidth, MeadowLook Look, Grounds Ground)
        {
            this.Name = Name;
            this.Shape = Shape;
            this.EdgeWidth = EdgeWidth;
            this.Look = Look;
            this.Ground = Ground;
            this.Look.GroundShares = GetGroundShares(Ground);
        }

        public MeadowZone(BinaryReader BR)
        {
            Name = BR.ReadString();
            Shape = new ZoneShape(BR);
            EdgeWidth = BR.ReadSingle();
            Vector3 Tint = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            float BladeHeight = BR.ReadSingle();
            float BareShare = BR.ReadSingle();
            Look = new MeadowLook(Tint, BladeHeight, BareShare);
            Ground = (Grounds)BR.ReadByte();
            Look.GroundShares = GetGroundShares(Ground);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            Shape.Save(BW);
            BW.Write(EdgeWidth);
            BW.Write(Look.Tint.X);
            BW.Write(Look.Tint.Y);
            BW.Write(Look.Tint.Z);
            BW.Write(Look.BladeHeight);
            BW.Write(Look.BareShare);
            BW.Write((byte)Ground);
        }

        private static Vector2 GetGroundShares(Grounds Ground)
        {
            switch (Ground)
            {
                case Grounds.Moss:
                    return Vector2.UnitX;

                case Grounds.Sand:
                    return Vector2.UnitY;

                default:
                    return Vector2.Zero;
            }
        }

        public bool ChangesGroundColor()
        {
            return Look.Tint != Vector3.One || Look.BareShare > 0f || Ground != Grounds.Meadow;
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
