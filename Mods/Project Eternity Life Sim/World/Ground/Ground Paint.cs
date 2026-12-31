using System;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the ground brush painted over a chunk, one cell to a metre. It lies over the look the zones give the place.
    public sealed class GroundPaint
    {
        public const float CellSize = PracticeMath.UnitsPerMeter;
        // The tint a full byte stands for. It leaves the common grass exactly as it is.
        public const float FullTint = 255f / 128f;
        public const float FullBlades = 2f;

        // The bytes of a cell: its tint, its share of earth, the height of its blades, how much of it is painted, then the shares of its layers.
        private const int EarthByte = 3;
        private const int BladeByte = 4;
        private const int CoverByte = 5;
        private const int FirstLayerByte = 6;
        private const int BytesPerCell = FirstLayerByte + WorldGrounds.MostLayers;

        public readonly int CellsAcross;
        private readonly byte[] ArrayCell;

        public GroundPaint(float ChunkSize)
        {
            CellsAcross = Convert.ToInt32(ChunkSize / CellSize);
            ArrayCell = new byte[CellsAcross * CellsAcross * BytesPerCell];
        }

        public GroundPaint(GroundPaint Source)
        {
            CellsAcross = Source.CellsAcross;
            ArrayCell = (byte[])Source.ArrayCell.Clone();
        }

        public GroundPaint(BinaryReader BR, float ChunkSize)
            : this(ChunkSize)
        {
            byte[] ArrayPacked = BR.ReadBytes(BR.ReadInt32());
            using (DeflateStream Unpacking = new DeflateStream(new MemoryStream(ArrayPacked), CompressionMode.Decompress))
            {
                int Filled = 0;
                while (Filled < ArrayCell.Length)
                {
                    Filled += Unpacking.Read(ArrayCell, Filled, ArrayCell.Length - Filled);
                }
            }
        }

        public void Write(BinaryWriter BW)
        {
            MemoryStream Packed = new MemoryStream();
            using (DeflateStream Packing = new DeflateStream(Packed, CompressionLevel.Optimal, true))
            {
                Packing.Write(ArrayCell, 0, ArrayCell.Length);
            }

            BW.Write(Convert.ToInt32(Packed.Length));
            BW.Write(Packed.GetBuffer(), 0, Convert.ToInt32(Packed.Length));
        }

        // Passes over the paint of a chunk without reading it.
        public static void Skip(BinaryReader BR)
        {
            int PackedLength = BR.ReadInt32();
            BR.BaseStream.Position += PackedLength;
        }

        // How much of a cell is painted, from 0 to 1.
        public float GetCover(int Column, int Row)
        {
            return ArrayCell[(Row * CellsAcross + Column) * BytesPerCell + CoverByte] / 255f;
        }

        public MeadowLook GetLook(int Column, int Row)
        {
            int First = (Row * CellsAcross + Column) * BytesPerCell;
            Vector3 Tint = new Vector3(ArrayCell[First], ArrayCell[First + 1], ArrayCell[First + 2]) * (FullTint / 255f);
            MeadowLook Look = new MeadowLook(Tint, ArrayCell[First + BladeByte] * (FullBlades / 255f), ArrayCell[First + EarthByte] / 255f);
            for (int L = 0; L < WorldGrounds.MostLayers; L++)
            {
                Look.SetLayerShare(L, ArrayCell[First + FirstLayerByte + L] / 255f);
            }

            return Look;
        }

        public void SetCell(int Column, int Row, MeadowLook Look, float Cover)
        {
            int First = (Row * CellsAcross + Column) * BytesPerCell;
            ArrayCell[First] = GetByte(Look.Tint.X / FullTint);
            ArrayCell[First + 1] = GetByte(Look.Tint.Y / FullTint);
            ArrayCell[First + 2] = GetByte(Look.Tint.Z / FullTint);
            ArrayCell[First + EarthByte] = GetByte(Look.BareShare);
            ArrayCell[First + BladeByte] = GetByte(Look.BladeHeight / FullBlades);
            ArrayCell[First + CoverByte] = GetByte(Cover);
            for (int L = 0; L < WorldGrounds.MostLayers; L++)
            {
                ArrayCell[First + FirstLayerByte + L] = GetByte(Look.GetLayerShare(L));
            }
        }

        private static byte GetByte(float Share)
        {
            return Convert.ToByte(MathHelper.Clamp(Share, 0f, 1f) * 255f);
        }

        // The look of a place of the chunk, in units from its corner, over the look under the paint.
        public MeadowLook GetLookOver(MeadowLook Under, Vector2 Place)
        {
            int Column = Math.Clamp(Convert.ToInt32(MathF.Floor(Place.X / CellSize)), 0, CellsAcross - 1);
            int Row = Math.Clamp(Convert.ToInt32(MathF.Floor(Place.Y / CellSize)), 0, CellsAcross - 1);
            float Cover = GetCover(Column, Row);
            if (Cover <= 0f)
            {
                return Under;
            }

            MeadowLook Painted = GetLook(Column, Row);
            Painted.MissingSnow = Under.MissingSnow;
            return MeadowLook.Blend(Under, Painted, Cover);
        }

        // Takes a layer out of the paint, once it left the list of the world: those after it move one place down.
        public void RemoveLayer(int Layer)
        {
            for (int First = 0; First < ArrayCell.Length; First += BytesPerCell)
            {
                for (int L = Layer; L < WorldGrounds.MostLayers - 1; L++)
                {
                    ArrayCell[First + FirstLayerByte + L] = ArrayCell[First + FirstLayerByte + L + 1];
                }

                ArrayCell[First + FirstLayerByte + WorldGrounds.MostLayers - 1] = 0;
            }
        }

        // Whether some painted cell has each of the layers.
        public bool[] GetUsedLayers()
        {
            bool[] ArrayUsedLayer = new bool[WorldGrounds.MostLayers];
            for (int First = 0; First < ArrayCell.Length; First += BytesPerCell)
            {
                for (int L = 0; ArrayCell[First + CoverByte] > 0 && L < WorldGrounds.MostLayers; L++)
                {
                    ArrayUsedLayer[L] |= ArrayCell[First + FirstLayerByte + L] > 0;
                }
            }

            return ArrayUsedLayer;
        }

        public bool IsBlank()
        {
            for (int First = CoverByte; First < ArrayCell.Length; First += BytesPerCell)
            {
                if (ArrayCell[First] > 0)
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsSame(GroundPaint Other)
        {
            return ArrayCell.AsSpan().SequenceEqual(Other.ArrayCell);
        }
    }
}
