using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The river of a village as it is drawn: the holes it makes in the ground (DrawRiverMask, by which the ground leaves the river's bed out), the water
    /// of each cell (DrawRiver) and the ripples over it, which follow the camera (CMap::DrawWater).
    /// </summary>
    public class VillageRiverView
    {
        /// <summary>
        /// How far ahead of the camera the ripples lie.
        /// </summary>
        private const float RippleDistance = 400f;

        private readonly BasicEffect HoleEffect;
        private readonly DepthStencilState HoleDepth;
        private readonly BlendState HoleBlend;
        private readonly DungeonWaterSurface Ripples;
        private readonly SpriteBatch PictureBatch;
        public readonly List<Vector3> ListWaterPosition;
        private readonly float WaterHeight;
        private RenderTarget2D PictureTarget;
        private VertexPositionColor[] ArrayHoleVertex;
        private Animated3DModel WaterModel;

        public VillageRiverView(GraphicsDevice g, VillageLayout Layout)
        {
            HoleEffect = new BasicEffect(g);
            HoleEffect.VertexColorEnabled = true;
            HoleDepth = new DepthStencilState();
            HoleDepth.DepthBufferFunction = CompareFunction.Always;
            HoleBlend = new BlendState();
            HoleBlend.ColorWriteChannels = ColorWriteChannels.None;
            Ripples = new DungeonWaterSurface(g, Layout.CreateRipples());
            Ripples.HasOwner = true;
            Ripples.IsOwnerShown = true;
            PictureBatch = new SpriteBatch(g);
            ListWaterPosition = new List<Vector3>();
            WaterHeight = Layout.WaterHeight;
            PictureTarget = null;
            ArrayHoleVertex = Array.Empty<VertexPositionColor>();
            WaterModel = null;
        }

        /// <summary>
        /// The ground has holes, by the river or by a pond.
        /// </summary>
        public bool HasRiver
        {
            get
            {
                return ArrayHoleVertex.Length > 0;
            }
        }

        /// <summary>
        /// The river or the pond changed.
        /// </summary>
        public void SetRiver(VillageRiver River, Dictionary<int, VillageArea> DicRiverBed, Animated3DModel NewWaterModel, VillageArea PondMask, List<Matrix> ListPondWorld)
        {
            WaterModel = NewWaterModel;
            ListWaterPosition.Clear();
            List<VertexPositionColor> ListVertex = new List<VertexPositionColor>();
            for (int R = 0; R < River.RowCount; ++R)
            {
                for (int C = 0; C < River.ColumnCount; ++C)
                {
                    if (!River.IsRiver(C, R))
                    {
                        continue;
                    }

                    ListWaterPosition.Add(River.GetCellCenter(C, R));
                    foreach (VillageRiverPiece ActivePiece in River.GetPieces(C, R))
                    {
                        Matrix World = ActivePiece.GetWorld();
                        foreach (Vector3 ActiveCorner in DicRiverBed[ActivePiece.Shape].ListCorner)
                        {
                            ListVertex.Add(new VertexPositionColor(Vector3.Transform(ActiveCorner, World), Color.Black));
                        }
                    }
                }
            }

            foreach (Matrix ActiveWorld in ListPondWorld)
            {
                foreach (Vector3 ActiveCorner in PondMask.ListCorner)
                {
                    ListVertex.Add(new VertexPositionColor(Vector3.Transform(ActiveCorner, ActiveWorld), Color.Black));
                }
            }

            ArrayHoleVertex = ListVertex.ToArray();
        }

        public void Step(Random GameRandom)
        {
            if (HasRiver)
            {
                Ripples.Step(GameRandom);
            }
        }

        /// <summary>
        /// Once the ground is drawn and before anything else: what comes next shows through the river's shape, as nothing is nearer there.
        /// </summary>
        public void DrawHoles(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            Viewport OldView = g.Viewport;
            Viewport FarView = OldView;
            FarView.MinDepth = 1f;
            FarView.MaxDepth = 1f;
            g.Viewport = FarView;
            g.BlendState = HoleBlend;
            g.DepthStencilState = HoleDepth;
            g.RasterizerState = RasterizerState.CullNone;
            HoleEffect.World = Matrix.Identity;
            HoleEffect.View = View;
            HoleEffect.Projection = Projection;
            foreach (EffectPass ActivePass in HoleEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayHoleVertex, 0, ArrayHoleVertex.Length / 3);
            }

            g.Viewport = OldView;
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        /// <summary>
        /// The water of the cells, then its ripples when the picture drawn so far is in a target that can be read.
        /// </summary>
        public void DrawWater(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, RenderTarget2D ScreenPicture)
        {
            if (WaterModel != null)
            {
                foreach (Vector3 ActivePosition in ListWaterPosition)
                {
                    WaterModel.Draw(g, gameTime, ModelEffect, View, Projection, Matrix.CreateTranslation(ActivePosition));
                }
            }

            if (ScreenPicture == null)
            {
                return;
            }

            CopyPicture(g, ScreenPicture);
            Matrix Eye = Matrix.Invert(View);
            Vector3 Place = Eye.Translation + Eye.Forward * RippleDistance;
            Place.Y = WaterHeight;
            Ripples.OwnerWorld = Matrix.CreateRotationY((float)Math.Atan2(Eye.Forward.X, Eye.Forward.Z)) * Matrix.CreateTranslation(Place);
            Ripples.Draw(g, View, Projection, Eye.Translation, Eye.Forward, PictureTarget);
        }

        /// <summary>
        /// mgSetPkMoveImage: the ripples bend a copy of what is drawn; the drawing goes on into ScreenPicture, which keeps its picture and its depth.
        /// </summary>
        private void CopyPicture(GraphicsDevice g, RenderTarget2D ScreenPicture)
        {
            if (PictureTarget == null || PictureTarget.Width != ScreenPicture.Width || PictureTarget.Height != ScreenPicture.Height)
            {
                if (PictureTarget != null)
                {
                    PictureTarget.Dispose();
                }

                PictureTarget = new RenderTarget2D(g, ScreenPicture.Width, ScreenPicture.Height, false, SurfaceFormat.Color, DepthFormat.None);
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.SetRenderTarget(PictureTarget);
            PictureBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            PictureBatch.Draw(ScreenPicture, Vector2.Zero, Color.White);
            PictureBatch.End();
            g.SetRenderTarget(ScreenPicture);
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        public void Dispose()
        {
            HoleEffect.Dispose();
            HoleDepth.Dispose();
            HoleBlend.Dispose();
            Ripples.Dispose();
            PictureBatch.Dispose();
            if (PictureTarget != null)
            {
                PictureTarget.Dispose();
            }
        }
    }
}
