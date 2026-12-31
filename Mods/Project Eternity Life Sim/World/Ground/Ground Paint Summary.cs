using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The paint of a chunk in cells of eight metres. The world keeps it for all its painted chunks, so the ground shows its paint before it is read and far away.
    public sealed class GroundPaintSummary
    {
        // How many cells of the paint, across and down, make one of the summary.
        public const int PaintCells = 8;

        public readonly GroundPaint Cells;
        // Whether some place of the chunk has each layer.
        private readonly bool[] ArrayUsedLayer;

        public GroundPaintSummary(GroundPaint Paint, float ChunkSize)
        {
            Cells = new GroundPaint(ChunkSize / PaintCells);
            for (int R = 0; R < Cells.CellsAcross; R++)
            {
                for (int C = 0; C < Cells.CellsAcross; C++)
                {
                    SummarizeCell(Paint, C, R);
                }
            }

            ArrayUsedLayer = Cells.GetUsedLayers();
        }

        public GroundPaintSummary(BinaryReader BR, float ChunkSize)
        {
            Cells = new GroundPaint(BR, ChunkSize / PaintCells);
            ArrayUsedLayer = Cells.GetUsedLayers();
        }

        public bool UsesLayer(int Layer)
        {
            return ArrayUsedLayer[Layer];
        }

        public void Write(BinaryWriter BW)
        {
            Cells.Write(BW);
        }

        // The mean of the painted cells, each as much as it is painted.
        private void SummarizeCell(GroundPaint Paint, int Column, int Row)
        {
            MeadowLook Mean = new MeadowLook();
            float CoverSum = 0f;
            for (int R = 0; R < PaintCells; R++)
            {
                for (int C = 0; C < PaintCells; C++)
                {
                    float Cover = Paint.GetCover(Column * PaintCells + C, Row * PaintCells + R);
                    if (Cover > 0f)
                    {
                        CoverSum += Cover;
                        Mean = MeadowLook.Blend(Mean, Paint.GetLook(Column * PaintCells + C, Row * PaintCells + R), Cover / CoverSum);
                    }
                }
            }

            Cells.SetCell(Column, Row, Mean, CoverSum / (PaintCells * PaintCells));
        }
    }
}
