using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A building grid's ground (CEditArea's grid frame, Muska Racka's e04g01_0.mds): a quad a cell, which the town draws in every mode right
    /// after its sky (CEditGround::DrawBaseGround); the scene's own ground leaves a hole for it. RemakeGrid folds the quad of a flat cell (a road
    /// or the oasis) onto its first corner, so that the part's own ground shows. Its mesh is read from the model and drawn here, since the
    /// engine's models cannot move their vertices.
    /// </summary>
    public class GeoramaBaseGround
    {
        private const int QuadVertexCount = 4;

        private readonly GeoramaArea Area;
        private readonly Vector3[] ArrayFullPosition;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly short[] ArrayIndex;
        private readonly int[] ArrayQuadColumn;
        private readonly int[] ArrayQuadRow;
        private readonly Texture2D GroundTexture;
        private readonly AlphaTestEffect GroundEffect;
        private readonly RasterizerState BothSides;

        public GeoramaBaseGround(GraphicsDevice g, string ModelPath, GeoramaArea Area)
        {
            this.Area = Area;
            List<VertexPositionColorTexture> ListVertex = new List<VertexPositionColorTexture>();
            List<short> ListIndex = new List<short>();
            ModelRoot Root = ModelRoot.Load(ModelPath);
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Mesh == null)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 NodeWorld = ActiveNode.WorldMatrix;
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    Accessor PositionAccessor = ActivePrimitive.GetVertexAccessor("POSITION");
                    Accessor UvAccessor = ActivePrimitive.GetVertexAccessor("TEXCOORD_0");
                    Accessor ColorAccessor = ActivePrimitive.GetVertexAccessor("COLOR_0");
                    if (PositionAccessor == null || UvAccessor == null)
                    {
                        continue;
                    }

                    IList<System.Numerics.Vector3> ListPosition = PositionAccessor.AsVector3Array();
                    IList<System.Numerics.Vector2> ListUv = UvAccessor.AsVector2Array();
                    IList<System.Numerics.Vector4> ListColor = null;
                    if (ColorAccessor != null)
                    {
                        ListColor = ColorAccessor.AsColorArray();
                    }

                    int FirstVertex = ListVertex.Count;
                    for (int V = 0; V < ListPosition.Count; ++V)
                    {
                        System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(ListPosition[V], NodeWorld);
                        Color VertexColor = Color.White;
                        if (ListColor != null)
                        {
                            VertexColor = new Color(ListColor[V].X, ListColor[V].Y, ListColor[V].Z, ListColor[V].W);
                        }

                        ListVertex.Add(new VertexPositionColorTexture(new Vector3(Placed.X, Placed.Y, Placed.Z), VertexColor,
                            new Vector2(ListUv[V].X, ListUv[V].Y)));
                    }

                    IList<uint> ListPrimitiveIndex = ActivePrimitive.GetIndices();
                    for (int I = 0; I < ListPrimitiveIndex.Count - ListPrimitiveIndex.Count % 3; ++I)
                    {
                        ListIndex.Add((short)(FirstVertex + ListPrimitiveIndex[I]));
                    }
                }
            }

            ArrayVertex = ListVertex.ToArray();
            ArrayIndex = ListIndex.ToArray();
            ArrayFullPosition = new Vector3[ArrayVertex.Length];
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                ArrayFullPosition[V] = ArrayVertex[V].Position;
            }

            // Each cell owns four vertices in a row; its cell is the one under the quad's lowest corner.
            int QuadCount = ArrayVertex.Length / QuadVertexCount;
            ArrayQuadColumn = new int[QuadCount];
            ArrayQuadRow = new int[QuadCount];
            for (int Q = 0; Q < QuadCount; ++Q)
            {
                Vector3 Lowest = ArrayFullPosition[Q * QuadVertexCount];
                for (int V = 1; V < QuadVertexCount; ++V)
                {
                    Lowest = Vector3.Min(Lowest, ArrayFullPosition[Q * QuadVertexCount + V]);
                }

                Vector3 CellPoint = Area.Origin + Lowest + new Vector3(Area.UnitSize / 2f, 0f, Area.UnitSize / 2f);
                ArrayQuadColumn[Q] = Area.GetColumn(CellPoint);
                ArrayQuadRow[Q] = Area.GetRow(CellPoint);
            }

            GroundTexture = null;
            if (Root.LogicalTextures.Count > 0 && Root.LogicalTextures[0].PrimaryImage != null)
            {
                Stream PictureStream = Root.LogicalTextures[0].PrimaryImage.Content.Open();
                GroundTexture = Texture2D.FromStream(g, PictureStream);
                PictureStream.Close();
            }

            GroundEffect = new AlphaTestEffect(g);
            GroundEffect.VertexColorEnabled = true;
            GroundEffect.Texture = GroundTexture;
            BothSides = new RasterizerState();
            BothSides.CullMode = CullMode.None;
        }

        /// <summary>
        /// CEditArea::RemakeGrid: a flat cell's quad folds onto its first corner, any other is whole again.
        /// </summary>
        public void Remake()
        {
            for (int Q = 0; Q < ArrayQuadColumn.Length; ++Q)
            {
                bool IsFolded = Area.GetCode(ArrayQuadColumn[Q], ArrayQuadRow[Q]) == GeoramaShape.FlatCell;
                for (int V = 0; V < QuadVertexCount; ++V)
                {
                    int Index = Q * QuadVertexCount + V;
                    if (IsFolded)
                    {
                        ArrayVertex[Index].Position = ArrayFullPosition[Q * QuadVertexCount];
                    }
                    else
                    {
                        ArrayVertex[Index].Position = ArrayFullPosition[Index];
                    }
                }
            }
        }

        /// <summary>
        /// The ground at the grid's origin, both faces, with the scene models' fog and colour.
        /// </summary>
        public void Draw(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (ArrayIndex.Length == 0 || GroundTexture == null)
            {
                return;
            }

            GroundEffect.World = Matrix.CreateTranslation(Area.Origin);
            GroundEffect.View = View;
            GroundEffect.Projection = Projection;
            GroundEffect.DiffuseColor = ModelEffect.DiffuseColor;
            GroundEffect.Alpha = ModelEffect.Alpha;
            GroundEffect.FogEnabled = ModelEffect.FogEnabled;
            GroundEffect.FogColor = ModelEffect.FogColor;
            GroundEffect.FogStart = ModelEffect.FogStart;
            GroundEffect.FogEnd = ModelEffect.FogEnd;
            RasterizerState PreviousRaster = g.RasterizerState;
            g.RasterizerState = BothSides;
            foreach (EffectPass ActivePass in GroundEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length, ArrayIndex, 0, ArrayIndex.Length / 3);
            }

            g.RasterizerState = PreviousRaster;
        }

        public void Dispose()
        {
            GroundEffect.Dispose();
            BothSides.Dispose();
            if (GroundTexture != null)
            {
                GroundTexture.Dispose();
            }
        }
    }
}
