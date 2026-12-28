using System;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A part of the map whose chunks have a finer ground than the rest, such as the terraces of a village. It keeps samples of its own, as close
    /// together as that ground's, which the far ground draws there instead of the horizon sheet's. The ground then keeps its shape where the
    /// loaded chunks end.
    /// </summary>
    public class FinerGround
    {
        // How far its levels reach, in their own patch sides: twice the usual, as its cliffs and banks show from afar when they lose their shape.
        private const float RangeSides = 8f;

        // The chunks it covers.
        public readonly Rectangle Chunks;
        public readonly float Spacing;
        public readonly FarGround Ground;
        private readonly float ChunkSize;
        // How many samples lie along a chunk, without the one it shares with the next chunk.
        private readonly int ChunkCells;
        private readonly int CountX;
        private readonly int CountZ;
        private readonly float[] ArrayHeight;
        private readonly Color[] ArrayPaint;
        private readonly float[] ArrayWaterLevel;
        private readonly byte[] ArrayWaterLook;

        public FinerGround(Rectangle Chunks, float Spacing, float ChunkSize)
        {
            this.Chunks = Chunks;
            this.Spacing = Spacing;
            this.ChunkSize = ChunkSize;
            Ground = new FarGround(RangeSides);
            ChunkCells = Convert.ToInt32(ChunkSize / Spacing);
            CountX = Chunks.Width * ChunkCells + 1;
            CountZ = Chunks.Height * ChunkCells + 1;
            ArrayHeight = new float[CountX * CountZ];
            ArrayPaint = new Color[CountX * CountZ];
            ArrayWaterLevel = new float[CountX * CountZ];
            ArrayWaterLook = new byte[CountX * CountZ];
        }

        public FinerGround(BinaryReader BR, float ChunkSize)
            : this(new Rectangle(BR.ReadInt32(), BR.ReadInt32(), BR.ReadInt32(), BR.ReadInt32()), BR.ReadSingle(), ChunkSize)
        {
            for (int H = 0; H < ArrayHeight.Length; H++)
            {
                ArrayHeight[H] = BR.ReadSingle();
            }

            for (int P = 0; P < ArrayPaint.Length; P++)
            {
                ArrayPaint[P].PackedValue = BR.ReadUInt32();
            }

            for (int W = 0; W < ArrayWaterLevel.Length; W++)
            {
                ArrayWaterLevel[W] = BR.ReadSingle();
            }

            BR.ReadBytes(ArrayWaterLook.Length).CopyTo(ArrayWaterLook, 0);
            HoldSamples();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Chunks.X);
            BW.Write(Chunks.Y);
            BW.Write(Chunks.Width);
            BW.Write(Chunks.Height);
            BW.Write(Spacing);
            foreach (float Height in ArrayHeight)
            {
                BW.Write(Height);
            }

            foreach (Color GroundPaint in ArrayPaint)
            {
                BW.Write(GroundPaint.PackedValue);
            }

            foreach (float WaterLevel in ArrayWaterLevel)
            {
                BW.Write(WaterLevel);
            }

            BW.Write(ArrayWaterLook);
        }

        /// <summary>
        /// Takes the samples of a chunk it covers, with those on its edges. Returns whether one of them changed.
        /// </summary>
        public bool SampleChunk(MapInfo Chunk)
        {
            Rectangle Region = new Rectangle((Chunk.ChunkX - Chunks.X) * ChunkCells, (Chunk.ChunkZ - Chunks.Y) * ChunkCells, ChunkCells + 1, ChunkCells + 1);
            float OffsetX = -Region.X * Spacing;
            float OffsetZ = -Region.Y * Spacing;
            return HorizonSheet.SampleGround(Chunk, Region, OffsetX, OffsetZ, Spacing, Spacing, CountX, ArrayHeight, ArrayPaint, ArrayWaterLevel, ArrayWaterLook);
        }

        /// <summary>
        /// Gives its samples to the far ground that draws them.
        /// </summary>
        public void HoldSamples()
        {
            Vector2 Corner = GetCorner();
            Ground.HoldWaterLooks(ArrayWaterLook);
            Ground.Hold(CountX, CountZ, Corner.X, Corner.Y, Spacing, Spacing, ArrayHeight, ArrayPaint, ArrayWaterLevel);
        }

        public Vector2 GetCorner()
        {
            return new Vector2(Chunks.X * ChunkSize, Chunks.Y * ChunkSize);
        }

        public Vector2 GetOppositeCorner()
        {
            return new Vector2(Chunks.Right * ChunkSize, Chunks.Bottom * ChunkSize);
        }

        /// <summary>
        /// Gets how far a place of the world lies from it, across the ground.
        /// </summary>
        public float GetDistance(Vector2 Place)
        {
            return Vector2.Distance(Place, Vector2.Clamp(Place, GetCorner(), GetOppositeCorner()));
        }
    }
}
