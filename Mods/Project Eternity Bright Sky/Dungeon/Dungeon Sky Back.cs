using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's sky back (its fifth SKY layer, East Harbor's e03s05_0.mds): a ring of clouds around the camera whose vertex colours
    /// EdSetLightParam replaces with the clock's BG_COL at the top and BG_COL2 at the foot, over 128 as the PS2 takes them. EdDrawSky draws it
    /// unlit before anything else, 50 below the camera, then again turned upside down under it. Its mesh is read from the model and drawn
    /// here, since the engine's models keep their own vertex colours. Its picture shares its place with the sky layers' first one, which
    /// EdDrawSky loads again for the layer of the hour: the back shows the clouds of that layer (see SetTexture). Norune's names a picture the town
    /// does not load: it shows its colours alone, as they are.
    /// </summary>
    public class DungeonSkyBack
    {
        /// <summary>
        /// The PS2's full colour: a colour of 128 leaves the picture as it is, 255 nearly doubles it.
        /// </summary>
        private const float FullColor = 128f;
        private const float ByteColor = 255f;
        private const float CloudDrop = 50f;

        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly bool[] ArrayIsTop;
        private readonly short[] ArrayIndex;
        private readonly Texture2D CloudTexture;
        private readonly BasicEffect SkyEffect;

        /// <summary>
        /// The clouds' picture is not multiplied by its alpha: what it hides keeps a colour, which must not be added to the sky.
        /// </summary>
        private readonly BlendState CloudBlend;

        public DungeonSkyBack(GraphicsDevice g, string ModelPath)
        {
            List<VertexPositionColorTexture> ListVertex = new List<VertexPositionColorTexture>();
            List<short> ListIndex = new List<short>();
            ModelRoot Root = ModelRoot.Load(ModelPath);
            float Bottom = float.MaxValue;
            float Top = float.MinValue;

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
                    if (PositionAccessor == null || UvAccessor == null)
                    {
                        continue;
                    }

                    IList<System.Numerics.Vector3> ListPosition = PositionAccessor.AsVector3Array();
                    IList<System.Numerics.Vector2> ListUv = UvAccessor.AsVector2Array();
                    int FirstVertex = ListVertex.Count;
                    for (int V = 0; V < ListPosition.Count; ++V)
                    {
                        System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(ListPosition[V], NodeWorld);
                        Vector3 Position = new Vector3(Placed.X, Placed.Y, Placed.Z);
                        Bottom = MathHelper.Min(Bottom, Position.Y);
                        Top = MathHelper.Max(Top, Position.Y);
                        ListVertex.Add(new VertexPositionColorTexture(Position, Color.White, new Vector2(ListUv[V].X, ListUv[V].Y)));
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
            ArrayIsTop = new bool[ArrayVertex.Length];
            float Middle = (Bottom + Top) / 2f;
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                ArrayIsTop[V] = ArrayVertex[V].Position.Y > Middle;
            }

            CloudTexture = null;
            if (Root.LogicalTextures.Count > 0 && Root.LogicalTextures[0].PrimaryImage != null)
            {
                Stream PictureStream = Root.LogicalTextures[0].PrimaryImage.Content.Open();
                CloudTexture = Texture2D.FromStream(g, PictureStream);
                PictureStream.Close();
            }

            CloudBlend = new BlendState();
            CloudBlend.ColorSourceBlend = Blend.SourceAlpha;
            CloudBlend.ColorDestinationBlend = Blend.InverseSourceAlpha;
            CloudBlend.AlphaSourceBlend = Blend.One;
            CloudBlend.AlphaDestinationBlend = Blend.InverseSourceAlpha;
            SkyEffect = new BasicEffect(g);
            SkyEffect.LightingEnabled = false;
            SkyEffect.FogEnabled = false;
            SkyEffect.VertexColorEnabled = true;
            SkyEffect.TextureEnabled = CloudTexture != null;
            SkyEffect.Texture = CloudTexture;
            if (CloudTexture != null)
            {
                SkyEffect.DiffuseColor = new Vector3(ByteColor / FullColor);
            }
        }

        /// <summary>
        /// How many triangles the ring holds (none when the model had no textured mesh).
        /// </summary>
        public int TriangleCount
        {
            get
            {
                return ArrayIndex.Length / 3;
            }
        }

        /// <summary>
        /// The top's and the foot's colours, on the 0 to 1 scale of 255.
        /// </summary>
        public void SetColors(Color TopColor, Color FootColor)
        {
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                if (ArrayIsTop[V])
                {
                    ArrayVertex[V].Color = TopColor;
                }
                else
                {
                    ArrayVertex[V].Color = FootColor;
                }
            }
        }

        /// <summary>
        /// The picture of the sky layer of the hour on the ring, its own without one. A ring with no picture of its own takes none.
        /// </summary>
        public void SetTexture(Texture2D LayerTexture)
        {
            if (CloudTexture == null)
            {
                return;
            }

            if (LayerTexture == null)
            {
                SkyEffect.Texture = CloudTexture;
            }
            else
            {
                SkyEffect.Texture = LayerTexture;
            }
        }

        public Color GetVertexColor(int VertexIndex)
        {
            return ArrayVertex[VertexIndex].Color;
        }

        public bool IsTopVertex(int VertexIndex)
        {
            return ArrayIsTop[VertexIndex];
        }

        /// <summary>
        /// The ring 50 under the camera's place, then turned upside down under it.
        /// </summary>
        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 CameraPlace)
        {
            if (ArrayIndex.Length == 0)
            {
                return;
            }

            Vector3 CloudPlace = CameraPlace - new Vector3(0f, CloudDrop, 0f);
            SkyEffect.View = View;
            SkyEffect.Projection = Projection;
            DrawRing(g, Matrix.CreateTranslation(CloudPlace));
            DrawRing(g, Matrix.CreateScale(1f, -1f, 1f) * Matrix.CreateTranslation(CloudPlace));
        }

        /// <summary>
        /// The ring turned upside down under the camera's place once more: EdDrawSky draws it again after the suns, so that a sun under the
        /// horizon is covered.
        /// </summary>
        public void DrawMirrored(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 CameraPlace)
        {
            if (ArrayIndex.Length == 0)
            {
                return;
            }

            Vector3 CloudPlace = CameraPlace - new Vector3(0f, CloudDrop, 0f);
            SkyEffect.View = View;
            SkyEffect.Projection = Projection;
            DrawRing(g, Matrix.CreateScale(1f, -1f, 1f) * Matrix.CreateTranslation(CloudPlace));
        }

        private void DrawRing(GraphicsDevice g, Matrix World)
        {
            BlendState OldBlend = g.BlendState;
            g.BlendState = CloudBlend;
            SkyEffect.World = World;
            foreach (EffectPass ActivePass in SkyEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length, ArrayIndex, 0, ArrayIndex.Length / 3);
            }

            g.BlendState = OldBlend;
        }

        public void Dispose()
        {
            SkyEffect.Dispose();
            CloudBlend.Dispose();
            if (CloudTexture != null)
            {
                CloudTexture.Dispose();
            }
        }
    }
}
