using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A building grid's ground (CEditArea's grid frame, Muska Racka's e04g01_0.mds): a quad a cell, which the town draws in every mode right
    /// after its sky (CEditGround::DrawBaseGround); the scene's own ground leaves a hole for it. RemakeGrid folds the quad of a flat cell (a river
    /// or the oasis) onto its first corner, so that the part's own ground shows. Its mesh is read from the model and drawn here, since the
    /// engine's models cannot move their vertices. The game's file has four points a cell; the import joins those that neighbours have alike
    /// (every town but Muska Racka), so each triangle takes its own three points here and folds alone.
    /// </summary>
    public class GeoramaBaseGround
    {
        private const int TriangleVertexCount = 3;

        private readonly GeoramaArea Area;
        private readonly Vector3[] ArrayFullPosition;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly Color[] ArrayOwnColor;
        private readonly Vector3[] ArrayNormal;

        /// <summary>
        /// The colours that light gives the points, and what it gives over full, which a second draw adds.
        /// </summary>
        private readonly Color[] ArrayLitColor;
        private readonly Color[] ArrayExcessColor;
        private bool HasExcess;
        private readonly int[] ArrayTriangleColumn;
        private readonly int[] ArrayTriangleRow;

        /// <summary>
        /// The grid's pictures (grass and earth, three or four in Norune and Matataki), each with the points it covers.
        /// </summary>
        private readonly List<Texture2D> ListTexture;
        private readonly List<int> ListTextureFirstVertex;
        private readonly List<int> ListTextureVertexCount;
        private readonly AlphaTestEffect GroundEffect;
        private readonly RasterizerState BothSides;
        private readonly BlendState AddedLight;

        public GeoramaBaseGround(GraphicsDevice g, string ModelPath, GeoramaArea Area)
        {
            this.Area = Area;
            ListTexture = new List<Texture2D>();
            ListTextureFirstVertex = new List<int>();
            ListTextureVertexCount = new List<int>();
            List<VertexPositionColorTexture> ListVertex = new List<VertexPositionColorTexture>();
            List<Vector3> ListNormal = new List<Vector3>();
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
                    Accessor NormalAccessor = ActivePrimitive.GetVertexAccessor("NORMAL");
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

                    IList<System.Numerics.Vector3> ListOwnNormal = null;
                    if (NormalAccessor != null)
                    {
                        ListOwnNormal = NormalAccessor.AsVector3Array();
                    }

                    Texture2D PrimitiveTexture = LoadTexture(g, ActivePrimitive.Material);
                    if (PrimitiveTexture == null)
                    {
                        continue;
                    }

                    int FirstVertex = ListVertex.Count;
                    IList<uint> ListPrimitiveIndex = ActivePrimitive.GetIndices();
                    for (int I = 0; I < ListPrimitiveIndex.Count - ListPrimitiveIndex.Count % TriangleVertexCount; ++I)
                    {
                        int V = (int)ListPrimitiveIndex[I];
                        System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(ListPosition[V], NodeWorld);
                        Color VertexColor = Color.White;
                        if (ListColor != null)
                        {
                            VertexColor = new Color(ListColor[V].X, ListColor[V].Y, ListColor[V].Z, ListColor[V].W);
                        }

                        ListVertex.Add(new VertexPositionColorTexture(new Vector3(Placed.X, Placed.Y, Placed.Z), VertexColor,
                            new Vector2(ListUv[V].X, ListUv[V].Y)));

                        Vector3 VertexNormal = Vector3.Up;
                        if (ListOwnNormal != null)
                        {
                            System.Numerics.Vector3 Turned = System.Numerics.Vector3.TransformNormal(ListOwnNormal[V], NodeWorld);
                            VertexNormal = Vector3.Normalize(new Vector3(Turned.X, Turned.Y, Turned.Z));
                        }

                        ListNormal.Add(VertexNormal);
                    }

                    ListTexture.Add(PrimitiveTexture);
                    ListTextureFirstVertex.Add(FirstVertex);
                    ListTextureVertexCount.Add(ListVertex.Count - FirstVertex);
                }
            }

            ArrayVertex = ListVertex.ToArray();
            ArrayNormal = ListNormal.ToArray();
            ArrayFullPosition = new Vector3[ArrayVertex.Length];
            ArrayOwnColor = new Color[ArrayVertex.Length];
            ArrayLitColor = new Color[ArrayVertex.Length];
            ArrayExcessColor = new Color[ArrayVertex.Length];
            HasExcess = false;
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                ArrayFullPosition[V] = ArrayVertex[V].Position;
                ArrayOwnColor[V] = ArrayVertex[V].Color;
                ArrayLitColor[V] = ArrayVertex[V].Color;
            }

            // A triangle's cell is the one under its middle.
            int TriangleCount = ArrayVertex.Length / TriangleVertexCount;
            ArrayTriangleColumn = new int[TriangleCount];
            ArrayTriangleRow = new int[TriangleCount];
            for (int T = 0; T < TriangleCount; ++T)
            {
                Vector3 Middle = Vector3.Zero;
                for (int V = 0; V < TriangleVertexCount; ++V)
                {
                    Middle += ArrayFullPosition[T * TriangleVertexCount + V] / TriangleVertexCount;
                }

                ArrayTriangleColumn[T] = Area.GetColumn(Area.Origin + Middle);
                ArrayTriangleRow[T] = Area.GetRow(Area.Origin + Middle);
            }

            GroundEffect = new AlphaTestEffect(g);
            GroundEffect.VertexColorEnabled = true;
            BothSides = new RasterizerState();
            BothSides.CullMode = CullMode.None;
            AddedLight = new BlendState();
            AddedLight.ColorSourceBlend = Blend.SourceAlpha;
            AddedLight.ColorDestinationBlend = Blend.One;
            AddedLight.AlphaSourceBlend = Blend.Zero;
            AddedLight.AlphaDestinationBlend = Blend.One;
        }

        /// <summary>
        /// The picture of one of the model's materials, null without one.
        /// </summary>
        private static Texture2D LoadTexture(GraphicsDevice g, SharpGLTF.Schema2.Material GroundMaterial)
        {
            if (GroundMaterial == null)
            {
                return null;
            }

            MaterialChannel? ColorChannel = GroundMaterial.FindChannel("BaseColor");
            if (!ColorChannel.HasValue || ColorChannel.Value.Texture == null || ColorChannel.Value.Texture.PrimaryImage == null)
            {
                return null;
            }

            string DetailedPath = DetailedTextures.GetFilePath(ColorChannel.Value.Texture.PrimaryImage);
            if (DetailedPath.Length > 0)
            {
                return new GltfImage(g, File.ReadAllBytes(DetailedPath), DetailedPath, GltfImage.ColorProcessings.Straight, 0f).Texture;
            }

            Stream PictureStream = ColorChannel.Value.Texture.PrimaryImage.Content.Open();
            Texture2D NewTexture = Texture2D.FromStream(g, PictureStream);
            PictureStream.Close();
            return NewTexture;
        }

        /// <summary>
        /// CEditArea::RemakeGrid: a flat cell's triangles fold onto their first corner, any other's are whole again.
        /// </summary>
        public void Remake()
        {
            for (int T = 0; T < ArrayTriangleColumn.Length; ++T)
            {
                bool IsFolded = Area.GetCode(ArrayTriangleColumn[T], ArrayTriangleRow[T]) == GeoramaShape.FlatCell;
                for (int V = 0; V < TriangleVertexCount; ++V)
                {
                    int Index = T * TriangleVertexCount + V;
                    if (IsFolded)
                    {
                        ArrayVertex[Index].Position = ArrayFullPosition[T * TriangleVertexCount];
                    }
                    else
                    {
                        ArrayVertex[Index].Position = ArrayFullPosition[Index];
                    }
                }
            }
        }

        /// <summary>
        /// The light the next draws take, as the town's parts take it.
        /// </summary>
        public void SetLighting(DungeonLighting Lighting)
        {
            HasExcess = Lighting.CanPassFull(Lighting.Ambient);
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                Vector3 Light = Lighting.GetLight(ArrayNormal[V]);
                Vector3 OwnColor = ArrayOwnColor[V].ToVector3();
                ArrayLitColor[V] = new Color(OwnColor * Vector3.Min(Light, Vector3.One));
                ArrayLitColor[V].A = ArrayOwnColor[V].A;
                ArrayExcessColor[V] = new Color(OwnColor * Vector3.Max(Light - Vector3.One, Vector3.Zero));
                ArrayExcessColor[V].A = ArrayOwnColor[V].A;
            }
        }

        /// <summary>
        /// The ground at the grid's origin, both faces, with the scene models' fog. It is always whole: the effect still holds the opacity of the last
        /// model drawn, such as the moon that rises.
        /// </summary>
        public void Draw(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (ArrayVertex.Length == 0)
            {
                return;
            }

            GroundEffect.World = Matrix.CreateTranslation(Area.Origin);
            GroundEffect.View = View;
            GroundEffect.Projection = Projection;
            GroundEffect.FogEnabled = ModelEffect.FogEnabled;
            GroundEffect.FogColor = ModelEffect.FogColor;
            GroundEffect.FogStart = ModelEffect.FogStart;
            GroundEffect.FogEnd = ModelEffect.FogEnd;
            RasterizerState PreviousRaster = g.RasterizerState;
            g.RasterizerState = BothSides;
            DrawPoints(g, ArrayLitColor);
            if (HasExcess)
            {
                BlendState PreviousBlend = g.BlendState;
                g.BlendState = AddedLight;
                GroundEffect.FogColor = Vector3.Zero;
                DrawPoints(g, ArrayExcessColor);
                g.BlendState = PreviousBlend;
            }

            g.RasterizerState = PreviousRaster;
        }

        private void DrawPoints(GraphicsDevice g, Color[] ArrayColor)
        {
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                ArrayVertex[V].Color = ArrayColor[V];
            }

            for (int T = 0; T < ListTexture.Count; ++T)
            {
                GroundEffect.Texture = ListTexture[T];
                foreach (EffectPass ActivePass in GroundEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    g.DrawUserPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, ArrayVertex, ListTextureFirstVertex[T],
                        ListTextureVertexCount[T] / TriangleVertexCount);
                }
            }
        }

        public void Dispose()
        {
            GroundEffect.Dispose();
            BothSides.Dispose();
            AddedLight.Dispose();
            foreach (Texture2D ActiveTexture in ListTexture)
            {
                ActiveTexture.Dispose();
            }
        }
    }
}
