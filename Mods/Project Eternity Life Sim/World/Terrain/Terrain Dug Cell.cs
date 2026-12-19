using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The walls a cut leaves in one cell of the field, with the corners they were meshed from. Its walls depend only on those corners'
    // heights and paint, so a rebuild that finds them unchanged reuses the walls.
    internal sealed class TerrainDugCell
    {
        readonly float[] ArrayCornerHeight;
        readonly Vector4[] ArrayCornerBlend;
        internal readonly bool KeepsSurface;
        // Shaded once the rebuild that meshed them has built every cell.
        internal readonly HeightVertex[] ArrayVertices;
        // Where the walls start in the field's vertices during the current rebuild.
        internal int VertexStart;

        internal TerrainDugCell(HeightField Field, int CellX, int CellZ, bool KeepsSurface, int VertexStart, int VertexCount)
        {
            ArrayCornerHeight = new float[4];
            ArrayCornerBlend = new Vector4[4];
            for (int C = 0; C < 4; C++)
            {
                int Index = GetCornerIndex(Field, CellX, CellZ, C);
                ArrayCornerHeight[C] = Field.Heights[Index];
                ArrayCornerBlend[C] = Field.Blends[Index];
            }
            this.KeepsSurface = KeepsSurface;
            ArrayVertices = new HeightVertex[VertexCount];
            this.VertexStart = VertexStart;
        }

        internal bool HasCorners(HeightField Field, int CellX, int CellZ)
        {
            for (int C = 0; C < 4; C++)
            {
                int Index = GetCornerIndex(Field, CellX, CellZ, C);
                if (Field.Heights[Index] != ArrayCornerHeight[C] || Field.Blends[Index] != ArrayCornerBlend[C])
                {
                    return false;
                }
            }

            return true;
        }

        static int GetCornerIndex(HeightField Field, int CellX, int CellZ, int Corner)
        {
            return Field.Index(CellX + Corner % 2, CellZ + Corner / 2);
        }
    }
}
