using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the original's thrusters: the thruster meshes of a Thrusters folder beside the ship types (Racing/Ships/Thrusters/Thruster_square.glb),
    /// with the thruster shader and the two textures of the original's material, ThrusterGradient_Tex.png and RandomCloud_Tex.png.
    /// A thruster glows in additive light, unlit, on both sides, and reads the depth without writing it, so the ship stays seen through it.
    /// The meshes are loaded on first use and kept.
    /// </summary>
    public class ShipThrusterDrawer : IDisposable
    {
        public const string GradientTextureName = "ThrusterGradient_Tex";
        public const string CloudTextureName = "RandomCloud_Tex";

        private readonly GraphicsDevice ThrusterGraphicsDevice;
        private readonly Effect ThrusterEffect;
        private readonly string ThrusterFolderPath;
        private readonly Texture2D GradientTexture;
        private readonly Texture2D CloudTexture;
        private readonly Dictionary<string, ShipThrusterMesh> DicMeshByName;
        private Matrix View;
        private Matrix Projection;
        private BlendState PreviousBlendState;
        private DepthStencilState PreviousDepthStencilState;
        private RasterizerState PreviousRasterizerState;

        /// <param name="ThrusterFolderPath">The content folder of the thruster files, such as Racing/Ships/Thrusters.
        /// Content.mgcb builds the textures, which the content manager owns.</param>
        public ShipThrusterDrawer(GraphicsDevice ThrusterGraphicsDevice, Effect ThrusterEffect, ContentManager Content, string ThrusterFolderPath)
        {
            this.ThrusterGraphicsDevice = ThrusterGraphicsDevice;
            this.ThrusterEffect = ThrusterEffect;
            this.ThrusterFolderPath = ThrusterFolderPath;
            GradientTexture = Content.Load<Texture2D>(ThrusterFolderPath + "/" + GradientTextureName);
            CloudTexture = Content.Load<Texture2D>(ThrusterFolderPath + "/" + CloudTextureName);
            DicMeshByName = new Dictionary<string, ShipThrusterMesh>();
        }

        /// <summary>
        /// The thruster mesh of the name, such as Thruster_square, or null when the folder does not have it.
        /// </summary>
        public ShipThrusterMesh GetMesh(string MeshName)
        {
            ShipThrusterMesh FoundMesh;
            if (!DicMeshByName.TryGetValue(MeshName, out FoundMesh))
            {
                string FilePath = "Content/" + ThrusterFolderPath + "/" + MeshName + ".glb";
                if (File.Exists(FilePath))
                {
                    FoundMesh = new ShipThrusterMesh(ThrusterGraphicsDevice, ModelRoot.Load(FilePath));
                }

                DicMeshByName.Add(MeshName, FoundMesh);
            }

            return FoundMesh;
        }

        /// <param name="Time">Seconds the thrusters have run, which scrolls the cloud down them.</param>
        public void Begin(Matrix View, Matrix Projection, float Time)
        {
            this.View = View;
            this.Projection = Projection;
            PreviousBlendState = ThrusterGraphicsDevice.BlendState;
            PreviousDepthStencilState = ThrusterGraphicsDevice.DepthStencilState;
            PreviousRasterizerState = ThrusterGraphicsDevice.RasterizerState;
            ThrusterGraphicsDevice.BlendState = BlendState.Additive;
            ThrusterGraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            ThrusterGraphicsDevice.RasterizerState = RasterizerState.CullNone;

            ThrusterEffect.Parameters["CameraPosition"].SetValue(Matrix.Invert(View).Translation);
            ThrusterEffect.Parameters["Time"].SetValue(Time);
            ThrusterEffect.Parameters["GradientTexture"].SetValue(GradientTexture);
            ThrusterEffect.Parameters["CloudTexture"].SetValue(CloudTexture);
        }

        /// <param name="GlowColor">The thruster's glow, as the original's GlowColour: its color times its strength.</param>
        public void Draw(ShipThrusterMesh Mesh, Matrix World, Vector3 GlowColor)
        {
            ThrusterEffect.Parameters["World"].SetValue(World);
            ThrusterEffect.Parameters["WorldInverseTranspose"].SetValue(Matrix.Transpose(Matrix.Invert(World)));
            ThrusterEffect.Parameters["WorldViewProjection"].SetValue(World * View * Projection);
            ThrusterEffect.Parameters["GlowColor"].SetValue(GlowColor);
            ThrusterGraphicsDevice.SetVertexBuffer(Mesh.Vertices);
            ThrusterGraphicsDevice.Indices = Mesh.Indices;
            foreach (EffectPass ActivePass in ThrusterEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                ThrusterGraphicsDevice.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Mesh.TriangleCount);
            }
        }

        public void End()
        {
            ThrusterGraphicsDevice.BlendState = PreviousBlendState;
            ThrusterGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            ThrusterGraphicsDevice.RasterizerState = PreviousRasterizerState;
        }

        public void Dispose()
        {
            foreach (ShipThrusterMesh ActiveMesh in DicMeshByName.Values)
            {
                if (ActiveMesh != null)
                {
                    ActiveMesh.Dispose();
                }
            }

            DicMeshByName.Clear();
        }
    }

    /// <summary>
    /// A thruster mesh's triangles, from the first primitive of its glTF: positions, normals and the UV the thruster's material reads.
    /// </summary>
    public class ShipThrusterMesh : IDisposable
    {
        public readonly VertexBuffer Vertices;
        public readonly IndexBuffer Indices;
        public readonly int TriangleCount;

        public ShipThrusterMesh(GraphicsDevice g, ModelRoot ThrusterRoot)
        {
            MeshPrimitive Primitive = ThrusterRoot.LogicalMeshes[0].Primitives[0];
            IList<System.Numerics.Vector3> ListPosition = Primitive.GetVertexAccessor("POSITION").AsVector3Array();
            IList<System.Numerics.Vector3> ListNormal = Primitive.GetVertexAccessor("NORMAL").AsVector3Array();
            IList<System.Numerics.Vector2> ListUV = Primitive.GetVertexAccessor("TEXCOORD_0").AsVector2Array();
            IList<uint> ListIndex = Primitive.GetIndices();

            VertexPositionNormalTexture[] ArrayVertex = new VertexPositionNormalTexture[ListPosition.Count];
            for (int V = 0; V < ArrayVertex.Length; ++V)
            {
                ArrayVertex[V] = new VertexPositionNormalTexture(new Vector3(ListPosition[V].X, ListPosition[V].Y, ListPosition[V].Z),
                    new Vector3(ListNormal[V].X, ListNormal[V].Y, ListNormal[V].Z), new Vector2(ListUV[V].X, ListUV[V].Y));
            }

            uint[] ArrayIndex = new uint[ListIndex.Count];
            ListIndex.CopyTo(ArrayIndex, 0);

            Vertices = new VertexBuffer(g, VertexPositionNormalTexture.VertexDeclaration, ArrayVertex.Length, BufferUsage.WriteOnly);
            Vertices.SetData(ArrayVertex);
            Indices = new IndexBuffer(g, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
            Indices.SetData(ArrayIndex);
            TriangleCount = ArrayIndex.Length / 3;
        }

        public void Dispose()
        {
            Vertices.Dispose();
            Indices.Dispose();
        }
    }
}
