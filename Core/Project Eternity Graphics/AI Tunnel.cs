using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// A stretch of the path the AI follows: a box along its Forward, linked to the tunnels it leads into.
    /// A jump tunnel crosses a gap the ships fly over instead of a stretch of ground.
    /// </summary>
    public class AITunnel : Object3D
    {
        public List<AITunnel> ListNextAITunnel;
        private VertexPositionNormalTexture[] ArrayVertexBound;
        private Lines3D VisibleDirection;
        private bool _IsJump = false;

        public AITunnel()
        {
        }

        public AITunnel(GraphicsDevice g, Matrix Projection)
            : base(g, Projection)
        {
            Init(g, Projection);
        }

        public AITunnel(BinaryReader BR, GraphicsDevice g, Matrix Projection)
            : base(BR, g, Projection)
        {
            _IsJump = BR.ReadBoolean();
            Init(g, Projection);
        }

        public void SaveTunnel(BinaryWriter BW)
        {
            Save(BW);
            BW.Write(_IsJump);
        }

        public void Select()
        {
            ObjectEffect.DirectionalLight0.DiffuseColor = new Vector3(0.2f, 0.1f, 0.8f);
        }

        private void Init(GraphicsDevice g, Matrix Projection)
        {
            ListNextAITunnel = new List<AITunnel>();

            ObjectEffect.AmbientLightColor = Vector3.Zero;
            ObjectEffect.DirectionalLight0.Enabled = true;
            ObjectEffect.DirectionalLight0.DiffuseColor = Vector3.One;
            ObjectEffect.DirectionalLight0.Direction = Vector3.Normalize(Vector3.One);
            ObjectEffect.LightingEnabled = true;

            ArrayVertexBound = CreateTunnel();
            CreateVisibleDirection(g, Projection);
        }

        public static VertexPositionNormalTexture[] CreateTunnel()
        {
            Vector2 Texcoords = new Vector2(0f, 0f);
            Vector3[] ArrayFace = new Vector3[4];

            //FrontTopLeft
            ArrayFace[0] = new Vector3(1f, 1f, 0.0f);
            //FrontBottomLeft
            ArrayFace[1] = new Vector3(-1f, -1f, 0.0f);
            //FrontTopRight
            ArrayFace[2] = new Vector3(-1f, 1f, 0.0f);
            //FrontBottomRight
            ArrayFace[3] = new Vector3(-1f, -1f, 0.0f);

            Matrix RotZ180 = Matrix.CreateRotationZ(-(float)Math.PI);

            VertexPositionNormalTexture[] ArrayVertexes = new VertexPositionNormalTexture[24];
            VertexPositionNormalTexture[] ArrayFrontFace = new VertexPositionNormalTexture[6];

            //front face
            for (int F = 0; F <= 2; F++)
            {
                ArrayFrontFace[F] = new VertexPositionNormalTexture(ArrayFace[F] + Vector3.UnitZ, Vector3.UnitZ, Texcoords);

                ArrayFrontFace[F + 3] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFace[F], RotZ180) + Vector3.UnitZ, Vector3.UnitZ, Texcoords);
            }

            //left face
            Matrix RotY90 = Matrix.CreateRotationY(-(float)Math.PI / 2f);

            Matrix RotY270 = Matrix.CreateRotationY((float)Math.PI / 2f);

            for (int F = 0; F <= 2; F++)
            {
                ArrayVertexes[F + 0] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F].Position, RotY90), -Vector3.UnitX, Texcoords);

                ArrayVertexes[F + 0 + 3] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F + 3].Position, RotY90), -Vector3.UnitX, Texcoords);
            }

            //Right face
            for (int F = 0; F <= 2; F++)
            {
                ArrayVertexes[F + 6] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F].Position, RotY270), Vector3.UnitX, Texcoords);

                ArrayVertexes[F + 6 + 3] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F + 3].Position, RotY270), Vector3.UnitX, Texcoords);
            }

            //Top face
            Matrix RotX90 = Matrix.CreateRotationX(-(float)Math.PI / 2f);
            Matrix RotX270 = Matrix.CreateRotationX((float)Math.PI / 2f);

            for (int F = 0; F <= 2; F++)
            {
                ArrayVertexes[F + 12] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F].Position, RotX90), -Vector3.UnitY, Texcoords);

                ArrayVertexes[F + 12 + 3] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F + 3].Position, RotX90), -Vector3.UnitY, Texcoords);
            }

            //Bottom face
            for (int F = 0; F <= 2; F++)
            {
                ArrayVertexes[F + 18] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F].Position, RotX270), Vector3.UnitY, Texcoords);

                ArrayVertexes[F + 18 + 3] = new VertexPositionNormalTexture(Vector3.Transform(ArrayFrontFace[F + 3].Position, RotX270), Vector3.UnitY, Texcoords);
            }

            return ArrayVertexes;
        }

        private void CreateVisibleDirection(GraphicsDevice g, Matrix Projection)
        {
            VertexPositionColor[] ArrayVertex = new VertexPositionColor[14];
            // Initialize an array of indices of type short.
            short[] ArrayIndices = new short[(ArrayVertex.Length * 2) - 2];

            int Index = 0;
            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(0.5f, 0, 1), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(0.5f, 0, -0.5f), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(0.5f, 0, -0.5f), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(1f, 0, -0.5f), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            //Top of arrow
            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(1f, 0, -0.5f), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(0, 0, -1f), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(0, 0, -1f), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(-1f, 0, -0.5f), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(-1f, 0, -0.5f), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(-0.5f, 0, -0.5f), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(-0.5f, 0, -0.5f), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(-0.5f, 0, 1), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            ArrayVertex[Index * 2] = new VertexPositionColor(new Vector3(-0.5f, 0, 1), Color.White);
            ArrayVertex[Index * 2 + 1] = new VertexPositionColor(new Vector3(0.5f, 0, 1), Color.White);

            ArrayIndices[Index * 2] = (short)(Index * 2);
            ArrayIndices[Index * 2 + 1] = (short)(Index * 2 + 1);

            ++Index;

            VisibleDirection = new Lines3D(g, Projection, ArrayVertex, ArrayIndices);
        }

        public static AITunnel Load(BinaryReader BR, GraphicsDevice g, Matrix Projection)
        {
            AITunnel NewAITunnel = new AITunnel(BR, g, Projection);

            return NewAITunnel;
        }

        public void GetEntryPoints(Vector3 Axis, out float Min, out float Max)
        {
            Min = Vector3.Dot(Axis, CollisionBox.ArrayVertex[1]);
            Max = Min;
            float DotProduct = Vector3.Dot(Axis, CollisionBox.ArrayVertex[3]);
            if (DotProduct < Min)
            {
                Min = DotProduct;
            }
            else if (DotProduct > Max)
            {
                Max = DotProduct;
            }
        }

        public void GetExitPoints(Vector3 Axis, out float Min, out float Max)
        {
            Min = Vector3.Dot(Axis, CollisionBox.ArrayVertex[0]);
            Max = Min;
            float DotProduct = Vector3.Dot(Axis, CollisionBox.ArrayVertex[2]);
            if (DotProduct < Min)
            {
                Min = DotProduct;
            }
            else if (DotProduct > Max)
            {
                Max = DotProduct;
            }
        }

        public float GetDistanceEntryPoint()
        {
            return Vector3.Dot(Forward, CollisionBox.ArrayVertex[1]);
        }

        public float GetDistanceExitPoint()
        {
            return Vector3.Dot(Forward, CollisionBox.ArrayVertex[2]);
        }

        public override void Draw(CustomSpriteBatch g, Matrix View)
        {
            ObjectEffect.View = View;

            VisibleDirection.LinesEffect.World = ObjectEffect.World;

            ObjectEffect.CurrentTechnique.Passes[0].Apply();
            g.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertexBound, 0, 8);

            VisibleDirection.Draw(g, View);
        }

        #region Properties

        [Category("AI"),
        Description("Whether the tunnel crosses a gap the AI must jump or fly over instead of a stretch of ground."),
        DefaultValue(false)]
        public bool IsJump
        {
            get
            {
                return _IsJump;
            }
            set
            {
                _IsJump = value;
            }
        }

        #endregion
    }
}
