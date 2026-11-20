using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A shared, relightable crown atlas. Source geometry remains live until all
    // views are captured; the cache belongs to the model, never to a tree instance.
    public sealed class FoliageImpostor : IDisposable
    {
        public const int Directions = 8;
        public const int Elevations = 3;
        public const int TileSize = 256;
        public const int Padding = 16;
        public const int ViewCount = Directions * Elevations;
        public Vector3 Center { get; private set; }
        public float Radius { get; private set; }
        public int CapturedViews { get; private set; }
        public bool Ready { get; private set; }
        public Texture2D ColorAtlas { get; private set; }
        public Texture2D NormalAtlas { get; private set; }

        readonly GraphicsDevice Device;
        readonly VertexBuffer SourceVertices;
        readonly IndexBuffer SourceIndices;
        readonly int PrimitiveCount;
        readonly Matrix Node;
        readonly VertexBuffer Quad;
        readonly IndexBuffer QuadIndices;
        Effect CaptureEffect;
        RenderTarget2D CaptureColor;
        RenderTarget2D CaptureNormal;
        float LastCaptureTime = float.NegativeInfinity;
        Color[] ArrayColorPixels;
        Color[] ArrayNormalPixels;
        Color[] ArrayNextColor;
        Color[] ArrayNextNormal;
        int MipWidth = Directions * TileSize;
        int MipHeight = Elevations * TileSize;
        int MipLevel = 1;
        int MipTile;
        int CopiedTiles;
        Color[] ArrayTileColor;
        Color[] ArrayTileNormal;

        public FoliageImpostor(Effect Shader, VertexBuffer Vertices, IndexBuffer Indices, int Triangles, Vector3[] ArrayPositions, Matrix Node, Texture2D Texture)
        {
            Device = Shader.GraphicsDevice;
            SourceVertices = Vertices;
            SourceIndices = Indices;
            PrimitiveCount = Triangles;
            this.Node = Node;
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            Vector3 LocalMinimum = new Vector3(float.MaxValue);
            Vector3 LocalMaximum = new Vector3(float.MinValue);
            foreach (Vector3 Position in ArrayPositions)
            {
                LocalMinimum = Vector3.Min(LocalMinimum, Position);
                LocalMaximum = Vector3.Max(LocalMaximum, Position);
                Vector3 Transformed = Vector3.Transform(Position, Node);
                Minimum = Vector3.Min(Minimum, Transformed);
                Maximum = Vector3.Max(Maximum, Transformed);
            }
            Center = (Minimum + Maximum) * 0.5f;
            foreach (Vector3 Position in ArrayPositions)
            {
                Radius = Math.Max(Radius, Vector3.Distance(Vector3.Transform(Position, Node), Center));
            }
            Radius = Math.Max(0.01f, Radius * 1.02f);
            try
            {
                CaptureEffect = Shader.Clone();
                CaptureEffect.CurrentTechnique = CaptureEffect.Techniques["ImpostorCapture"];
                CaptureEffect.Parameters["World"].SetValue(Node);
                CaptureEffect.Parameters["FoliageCenter"].SetValue((LocalMinimum + LocalMaximum) * 0.5f);
                CaptureEffect.Parameters["ColorMap"].SetValue(Texture);
                CaptureEffect.Parameters["AlphaCut"].SetValue(0.4f);
                CaptureColor = new RenderTarget2D(Device, Directions * TileSize, Elevations * TileSize, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
                CaptureNormal = new RenderTarget2D(Device, Directions * TileSize, Elevations * TileSize, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
                VertexPositionTexture[] ArrayCorners =
                {
                    new VertexPositionTexture(new Vector3(-1, 1, 0), new Vector2(0, 0)),
                    new VertexPositionTexture(new Vector3(1, 1, 0), new Vector2(1, 0)),
                    new VertexPositionTexture(new Vector3(-1, -1, 0), new Vector2(0, 1)),
                    new VertexPositionTexture(new Vector3(1, -1, 0), new Vector2(1, 1))
                };
                Quad = new VertexBuffer(Device, VertexPositionTexture.VertexDeclaration, 4, BufferUsage.WriteOnly);
                Quad.SetData(ArrayCorners);
                QuadIndices = new IndexBuffer(Device, IndexElementSize.SixteenBits, 6, BufferUsage.WriteOnly);
                QuadIndices.SetData(new short[] { 0, 1, 2, 1, 3, 2 });
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void PrepareDuringLoading()
        {
            float Time = 0f;
            if (!float.IsNegativeInfinity(LastCaptureTime))
            {
                Time = LastCaptureTime;
            }
            while (!Ready)
            {
                Time += 1f;
                CaptureNextView(Time);
            }
        }

        public void CaptureNextView(float Time)
        {
            if (Ready || Time - LastCaptureTime < 1f / 30f)
            {
                return;
            }
            LastCaptureTime = Time;
            if (CapturedViews == ViewCount)
            {
                PrepareNextMipTile();
                return;
            }
            RenderTargetBinding[] ArrayOutput = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            try
            {
                Device.SetRenderTargets(CaptureColor, CaptureNormal);
                if (CapturedViews == 0)
                {
                    Device.Clear(Color.Transparent);
                }
                else
                {
                    Device.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
                }
                int Direction = CapturedViews % Directions;
                int Elevation = CapturedViews / Directions;
                float Yaw = Direction * MathHelper.TwoPi / Directions;
                float Pitch = Elevation * MathHelper.PiOver4;
                Vector3 Facing = new Vector3(Convert.ToSingle(Math.Sin(Yaw) * Math.Cos(Pitch)), Convert.ToSingle(Math.Sin(Pitch)), Convert.ToSingle(Math.Cos(Yaw) * Math.Cos(Pitch)));
                Vector3 Right = new Vector3(Convert.ToSingle(Math.Cos(Yaw)), 0, -Convert.ToSingle(Math.Sin(Yaw)));
                Matrix View = Matrix.CreateLookAt(Center + Facing * Radius * 3f, Center, Vector3.Cross(Facing, Right));
                Matrix Projection = Matrix.CreateOrthographic(Radius * 2f, Radius * 2f, Radius, Radius * 5f);
                Device.Viewport = new Viewport(Direction * TileSize + Padding, Elevation * TileSize + Padding, TileSize - Padding * 2, TileSize - Padding * 2);
                CaptureEffect.Parameters["ViewProj"].SetValue(View * Projection);
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.RasterizerState = RasterizerState.CullNone;
                Device.SetVertexBuffer(SourceVertices);
                Device.Indices = SourceIndices;
                CaptureEffect.CurrentTechnique.Passes[0].Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, PrimitiveCount);
                CapturedViews++;
                Device.SetRenderTargets(ArrayOutput);
            }
            finally
            {
                Device.SetRenderTargets(ArrayOutput);
                Device.Viewport = PreviousViewport;
                Device.BlendState = PreviousBlend;
                Device.DepthStencilState = PreviousDepth;
                Device.RasterizerState = PreviousRasterizer;
            }
        }

        void PrepareNextMipTile()
        {
            if (ColorAtlas == null)
            {
                ArrayColorPixels = new Color[MipWidth * MipHeight];
                ArrayNormalPixels = new Color[MipWidth * MipHeight];
                ArrayTileColor = new Color[TileSize * TileSize];
                ArrayTileNormal = new Color[TileSize * TileSize];
                ColorAtlas = new Texture2D(Device, MipWidth, MipHeight, true, SurfaceFormat.Color);
                NormalAtlas = new Texture2D(Device, MipWidth, MipHeight, true, SurfaceFormat.Color);
                return;
            }
            if (CopiedTiles < ViewCount)
            {
                Rectangle Tile = new Rectangle((CopiedTiles % Directions) * TileSize, (CopiedTiles / Directions) * TileSize, TileSize, TileSize);
                CaptureColor.GetData(0, Tile, ArrayTileColor, 0, ArrayTileColor.Length);
                CaptureNormal.GetData(0, Tile, ArrayTileNormal, 0, ArrayTileNormal.Length);
                ColorAtlas.SetData(0, Tile, ArrayTileColor, 0, ArrayTileColor.Length);
                NormalAtlas.SetData(0, Tile, ArrayTileNormal, 0, ArrayTileNormal.Length);
                for (int R = 0; R < TileSize; R++)
                {
                    Array.Copy(ArrayTileColor, R * TileSize, ArrayColorPixels, (Tile.Y + R) * MipWidth + Tile.X, TileSize);
                    Array.Copy(ArrayTileNormal, R * TileSize, ArrayNormalPixels, (Tile.Y + R) * MipWidth + Tile.X, TileSize);
                }
                CopiedTiles++;
                if (CopiedTiles == ViewCount)
                {
                    CaptureColor.Dispose();
                    CaptureNormal.Dispose();
                    CaptureEffect.Dispose();
                    CaptureColor = null;
                    CaptureNormal = null;
                    CaptureEffect = null;
                    ArrayTileColor = null;
                    ArrayTileNormal = null;
                }
                return;
            }

            int NextWidth = Math.Max(1, MipWidth / 2);
            int NextHeight = Math.Max(1, MipHeight / 2);
            if (ArrayNextColor == null)
            {
                ArrayNextColor = new Color[NextWidth * NextHeight];
                ArrayNextNormal = new Color[NextWidth * NextHeight];
            }
            Rectangle Region = new Rectangle(0, 0, NextWidth, NextHeight);
            if (MipLevel <= 3)
            {
                int CellSize = TileSize >> MipLevel;
                Region = new Rectangle((MipTile % Directions) * CellSize, (MipTile / Directions) * CellSize, CellSize, CellSize);
            }
            Downsample(ArrayColorPixels, ArrayNextColor, NextWidth, Region);
            Downsample(ArrayNormalPixels, ArrayNextNormal, NextWidth, Region);
            if (MipLevel <= 3)
            {
                MipTile++;
                if (MipTile < ViewCount)
                {
                    return;
                }
            }
            ColorAtlas.SetData(MipLevel, null, ArrayNextColor, 0, ArrayNextColor.Length);
            NormalAtlas.SetData(MipLevel, null, ArrayNextNormal, 0, ArrayNextNormal.Length);
            ArrayColorPixels = ArrayNextColor;
            ArrayNormalPixels = ArrayNextNormal;
            ArrayNextColor = null;
            ArrayNextNormal = null;
            MipWidth = NextWidth;
            MipHeight = NextHeight;
            MipLevel++;
            MipTile = 0;
            if (MipLevel == ColorAtlas.LevelCount)
            {
                ArrayColorPixels = null;
                ArrayNormalPixels = null;
                Ready = true;
            }
        }

        void Downsample(Color[] ArrayPixels, Color[] ArrayNext, int Width, Rectangle Region)
        {
            for (int Y = Region.Top; Y < Region.Bottom; Y++)
            {
                for (int X = Region.Left; X < Region.Right; X++)
                {
                    int Left = Math.Min(MipWidth - 1, X * 2);
                    int Right = Math.Min(MipWidth - 1, Left + 1);
                    int Top = Math.Min(MipHeight - 1, Y * 2);
                    int Bottom = Math.Min(MipHeight - 1, Top + 1);
                    ArrayNext[Y * Width + X] = new Color((ArrayPixels[Top * MipWidth + Left].ToVector4() + ArrayPixels[Top * MipWidth + Right].ToVector4() + ArrayPixels[Bottom * MipWidth + Left].ToVector4() + ArrayPixels[Bottom * MipWidth + Right].ToVector4()) * 0.25f);
                }
            }
        }

        public void Draw(Effect Shader, Matrix View, Matrix Projection, VertexBuffer Instances, ComputeBuffer Arguments, int Offset)
        {
            Shader.Parameters["ViewProj"].SetValue(View * Projection);
            Shader.Parameters["SceneEye"].SetValue(Matrix.Invert(View).Translation);
            Shader.Parameters["ImpostorCenter"].SetValue(Center);
            Shader.Parameters["ImpostorRadius"].SetValue(Radius);
            Shader.Parameters["ImpostorColor"].SetValue(ColorAtlas);
            Shader.Parameters["ImpostorNormal"].SetValue(NormalAtlas);
            Shader.CurrentTechnique = Shader.Techniques["ImpostorInst"];
            Device.SetVertexBuffers(new VertexBufferBinding(Quad, 0, 0), new VertexBufferBinding(Instances, 0, 1));
            Device.Indices = QuadIndices;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Shader.CurrentTechnique.Passes[0].Apply();
            Device.DrawIndexedInstancedIndirect(PrimitiveType.TriangleList, Arguments, Offset);
        }

        public void Dispose()
        {
            if (Quad != null)
            {
                Quad.Dispose();
            }
            if (QuadIndices != null)
            {
                QuadIndices.Dispose();
            }
            if (CaptureColor != null)
            {
                CaptureColor.Dispose();
            }
            if (CaptureNormal != null)
            {
                CaptureNormal.Dispose();
            }
            if (CaptureEffect != null)
            {
                CaptureEffect.Dispose();
            }
            if (ColorAtlas != null)
            {
                ColorAtlas.Dispose();
            }
            if (NormalAtlas != null)
            {
                NormalAtlas.Dispose();
            }
            Ready = false;
            ArrayColorPixels = null;
            ArrayNormalPixels = null;
            ArrayNextColor = null;
            ArrayNextNormal = null;
            ArrayTileColor = null;
            ArrayTileNormal = null;
        }
    }
}
