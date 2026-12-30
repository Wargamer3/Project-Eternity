using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A part of the map whose chunks have a finer ground than the rest, such as the terraces of a village. It keeps samples of its own, as close
    /// together as that ground's, which the far ground draws there instead of the horizon sheet's. The ground then keeps its shape where the
    /// loaded chunks end.
    /// </summary>
    public class FinerGround
    {
        // How far its levels reach, in their own patch sides: three times the usual, as its cliffs and banks show from afar when they lose their shape.
        private const float RangeSides = 12f;

        // The chunks it covers.
        public readonly Rectangle Chunks;
        public readonly float Spacing;
        public readonly FarGround Ground;
        private readonly FarStrips Strips;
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
            Strips = new FarStrips(ChunkSize);
            ChunkCells = Convert.ToInt32(ChunkSize / Spacing);
            CountX = Chunks.Width * ChunkCells + 1;
            CountZ = Chunks.Height * ChunkCells + 1;
            ArrayHeight = new float[CountX * CountZ];
            ArrayPaint = new Color[CountX * CountZ];
            ArrayWaterLevel = new float[CountX * CountZ];
            ArrayWaterLook = new byte[CountX * CountZ];
        }

        public FinerGround(BinaryReader BR, float ChunkSize, bool HasStrips)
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
            if (HasStrips)
            {
                Strips.Read(BR);
            }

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
            Strips.Write(BW);
        }

        /// <summary>
        /// Takes the samples of a chunk it covers, with those on its edges. Returns whether one of them changed.
        /// </summary>
        public bool SampleChunk(MapInfo Chunk)
        {
            Rectangle Region = new Rectangle((Chunk.ChunkX - Chunks.X) * ChunkCells, (Chunk.ChunkZ - Chunks.Y) * ChunkCells, ChunkCells + 1, ChunkCells + 1);
            float OffsetX = -Region.X * Spacing;
            float OffsetZ = -Region.Y * Spacing;
            bool GroundChanged = HorizonSheet.SampleGround(Chunk, Region, OffsetX, OffsetZ, Spacing, Spacing, CountX, ArrayHeight, ArrayPaint, ArrayWaterLevel, ArrayWaterLook);
            bool StripsChanged = Strips.SampleChunk(Chunk);
            return GroundChanged || StripsChanged;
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

        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            Ground.Draw(Device, View, Projection, Origin, FogStart, FogSpan, FogTint);
            Strips.Draw(Device, View, Projection, Origin, FogStart, FogSpan, FogTint);
        }

        // Puts the ground of some of its chunks in the depth, with the strips on it.
        public void DrawDepth(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, List<Point> ListChunk)
        {
            Ground.ClearDepthParts();
            foreach (Point Chunk in ListChunk)
            {
                Vector2 Corner = new Vector2(Chunk.X * ChunkSize, Chunk.Y * ChunkSize);
                Ground.AddDepthPart(Corner, Corner + new Vector2(ChunkSize));
            }

            Ground.DrawDepth(Device, View, Projection, Origin);
            Strips.DrawDepth(Device, View, Projection, Origin, ListChunk);
        }

        public void Release()
        {
            Ground.Release();
            Strips.Release();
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
        /// Whether it covers a place of the world, and the height of its ground there.
        /// </summary>
        public bool HeightAt(float WorldX, float WorldZ, out float Height)
        {
            Height = 0f;
            Vector2 Corner = GetCorner();
            float SampleX = (WorldX - Corner.X) / Spacing;
            float SampleZ = (WorldZ - Corner.Y) / Spacing;
            if (SampleX < 0f || SampleZ < 0f || SampleX > CountX - 1 || SampleZ > CountZ - 1)
            {
                return false;
            }

            int Column = Math.Min(Convert.ToInt32(MathF.Floor(SampleX)), CountX - 2);
            int Row = Math.Min(Convert.ToInt32(MathF.Floor(SampleZ)), CountZ - 2);
            int Sample = Row * CountX + Column;
            float North = MathHelper.Lerp(ArrayHeight[Sample], ArrayHeight[Sample + 1], SampleX - Column);
            float South = MathHelper.Lerp(ArrayHeight[Sample + CountX], ArrayHeight[Sample + CountX + 1], SampleX - Column);
            Height = MathHelper.Lerp(North, South, SampleZ - Row);
            return true;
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
