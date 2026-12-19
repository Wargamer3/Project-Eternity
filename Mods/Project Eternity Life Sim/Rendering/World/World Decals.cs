using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The marks projected on the scene. They are drawn after the opaque scene and before the water, from a copy of the depth
    // drawn so far, so they land on the ground, the pieces and the trees alike.
    public static class WorldDecals
    {
        public const int MaximumDecals = 512;
        // Marks farther than this from the eye are not drawn.
        const float DrawReach = 250f;

        static readonly List<WorldDecal> ListDecals = new List<WorldDecal>();
        static readonly Dictionary<string, Texture2D> DicTextureByName = new Dictionary<string, Texture2D>();
        static readonly BlendState MultiplyBlend = new BlendState();
        static Effect DecalEffect;
        static VertexBuffer BoxVertices;
        static IndexBuffer BoxIndices;

        public static int Count
        {
            get
            {
                return ListDecals.Count;
            }
        }

        // Adds a mark born now. The oldest mark leaves when the list is full.
        public static void Add(WorldDecal Decal)
        {
            Decal.Born = SkyDraw.CloudClock;
            RemoveFaded(Decal.Born);
            if (ListDecals.Count == MaximumDecals)
            {
                ListDecals.RemoveAt(0);
            }

            ListDecals.Add(Decal);
        }

        public static void Clear()
        {
            ListDecals.Clear();
        }

        static void RemoveFaded(float Now)
        {
            for (int D = ListDecals.Count - 1; D >= 0; D--)
            {
                WorldDecal ActiveDecal = ListDecals[D];
                if (ActiveDecal.Lifetime > 0f && Now - ActiveDecal.Born >= ActiveDecal.Lifetime)
                {
                    ListDecals.RemoveAt(D);
                }
            }
        }

        // Draws the marks near the eye into the scene target. Projection must be the one the scene was drawn with.
        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (ListDecals.Count == 0)
            {
                return;
            }

            float Now = SkyDraw.CloudClock;
            RemoveFaded(Now);
            Vector3 Eye = Matrix.Invert(View).Translation;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            List<WorldDecal> ListVisible = new List<WorldDecal>();
            foreach (WorldDecal ActiveDecal in ListDecals)
            {
                Vector3 Center = RenderCenter(ActiveDecal);
                float Radius = ActiveDecal.Size.Length() * 0.5f;
                if (Vector3.Distance(Center, Eye) - Radius > DrawReach)
                {
                    continue;
                }

                if (Sight.Contains(new BoundingSphere(Center, Radius)) == ContainmentType.Disjoint)
                {
                    continue;
                }

                ListVisible.Add(ActiveDecal);
            }

            if (ListVisible.Count == 0)
            {
                return;
            }

            Ensure(Device);
            Texture2D SurfaceDepth = SceneShade.CopySurfaceDepth(Device);
            if (SurfaceDepth == null)
            {
                return;
            }

            Viewport Pane = Device.Viewport;
            Matrix ViewProjection = View * Projection;
            DecalEffect.Parameters["ViewProjection"].SetValue(ViewProjection);
            DecalEffect.Parameters["InverseViewProjection"].SetValue(Matrix.Invert(ViewProjection));
            DecalEffect.Parameters["ScreenSize"].SetValue(new Vector2(Pane.Width, Pane.Height));
            DecalEffect.Parameters["Eye"].SetValue(Eye);
            DecalEffect.Parameters["FogStart"].SetValue(SkyDraw.FogStart);
            DecalEffect.Parameters["FogSpan"].SetValue(SkyDraw.FogSpan);
            DecalEffect.Parameters["DepthMap"].SetValue(SurfaceDepth);
            // The near ground can come from the horizon, whose depth the scene clears; its copy is read with the horizon's projection.
            Texture2D SheetDepth = SceneShade.SheetDepth;
            if (SheetDepth == null)
            {
                DecalEffect.Parameters["SheetDepthMap"].SetValue(SurfaceDepth);
                DecalEffect.Parameters["UseSheet"].SetValue(0f);
            }
            else
            {
                DecalEffect.Parameters["SheetDepthMap"].SetValue(SheetDepth);
                DecalEffect.Parameters["InverseSheetViewProjection"].SetValue(Matrix.Invert(View * SceneShade.SheetProjection));
                DecalEffect.Parameters["UseSheet"].SetValue(1f);
            }
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            // The box's inner faces cover its whole outline, from outside it and from inside it alike.
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            Device.SetVertexBuffer(BoxVertices);
            Device.Indices = BoxIndices;
            foreach (WorldDecal VisibleDecal in ListVisible)
            {
                Texture2D DecalTexture = GetTexture(Device, VisibleDecal.TextureName);
                if (DecalTexture == null)
                {
                    continue;
                }

                float Fade = 1f;
                if (VisibleDecal.Lifetime > 0f)
                {
                    float Age = (Now - VisibleDecal.Born) / VisibleDecal.Lifetime;
                    Fade = MathHelper.Clamp((1f - Age) * 4f, 0f, 1f);
                }

                Vector3 Up;
                Matrix World = GetBoxWorld(VisibleDecal, out Up);
                if (VisibleDecal.Blend == WorldDecal.Blends.Glow)
                {
                    DecalEffect.CurrentTechnique = DecalEffect.Techniques["Glow"];
                    Device.BlendState = BlendState.Additive;
                }
                else
                {
                    DecalEffect.CurrentTechnique = DecalEffect.Techniques["Multiply"];
                    Device.BlendState = MultiplyBlend;
                }

                DecalEffect.Parameters["World"].SetValue(World);
                DecalEffect.Parameters["InverseWorld"].SetValue(Matrix.Invert(World));
                DecalEffect.Parameters["DecalUp"].SetValue(Up);
                DecalEffect.Parameters["Tint"].SetValue(new Vector4(VisibleDecal.Tint, VisibleDecal.Strength * Fade));
                DecalEffect.Parameters["DecalMap"].SetValue(DecalTexture);
                foreach (EffectPass ActivePass in DecalEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 12);
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
        }

        static Vector3 RenderCenter(WorldDecal Decal)
        {
            return ChunkOrigin.Near(Decal.WorldX, Decal.WorldZ) + new Vector3(0f, Decal.Height, 0f);
        }

        // The box in scene space: local X across, Y along the projection, Z along the length, each scaled to the decal's size.
        static Matrix GetBoxWorld(WorldDecal Decal, out Vector3 Up)
        {
            Up = Vector3.Normalize(Decal.Projection);
            Vector3 Reference = Vector3.Up;
            if (Math.Abs(Up.Y) > 0.9f)
            {
                Reference = Vector3.Backward;
            }

            Vector3 Right = Vector3.Normalize(Vector3.Cross(Reference, Up));
            Vector3 Length = Vector3.Cross(Right, Up);
            Matrix Turn = Matrix.CreateFromAxisAngle(Up, Decal.Yaw);
            Right = Vector3.TransformNormal(Right, Turn);
            Length = Vector3.TransformNormal(Length, Turn);
            Matrix Basis = Matrix.Identity;
            Basis.Right = Right;
            Basis.Up = Up;
            Basis.Backward = Length;
            return Matrix.CreateScale(Decal.Size) * Basis * Matrix.CreateTranslation(RenderCenter(Decal));
        }

        static Texture2D GetTexture(GraphicsDevice Device, string Name)
        {
            Texture2D DecalTexture;
            if (DicTextureByName.TryGetValue(Name, out DecalTexture))
            {
                return DecalTexture;
            }

            string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Decals", Name + ".png");
            DecalTexture = null;
            if (File.Exists(PathName))
            {
                using (FileStream Stream = File.OpenRead(PathName))
                {
                    DecalTexture = Texture2D.FromStream(Device, Stream);
                }
            }

            DicTextureByName.Add(Name, DecalTexture);
            return DecalTexture;
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (DecalEffect != null && DecalEffect.GraphicsDevice == Device)
            {
                return;
            }

            MultiplyBlend.ColorSourceBlend = Blend.DestinationColor;
            MultiplyBlend.ColorDestinationBlend = Blend.Zero;
            MultiplyBlend.AlphaSourceBlend = Blend.Zero;
            MultiplyBlend.AlphaDestinationBlend = Blend.One;
            string ShaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "WorldDecal.mgfx");
            DecalEffect = new Effect(Device, File.ReadAllBytes(ShaderPath));
            Vector3[] ArrayCorners = new Vector3[8];
            for (int C = 0; C < 8; C++)
            {
                ArrayCorners[C] = new Vector3((C & 1) - 0.5f, ((C >> 1) & 1) - 0.5f, ((C >> 2) & 1) - 0.5f);
            }

            VertexPosition[] ArrayVertices = new VertexPosition[8];
            for (int C = 0; C < 8; C++)
            {
                ArrayVertices[C] = new VertexPosition(ArrayCorners[C]);
            }

            // Each face is wound so that its outward side is the one the default cull mode removes.
            short[] ArrayIndices = new short[]
            {
                0, 2, 1, 1, 2, 3,
                4, 5, 6, 5, 7, 6,
                0, 1, 4, 1, 5, 4,
                2, 6, 3, 3, 6, 7,
                0, 4, 2, 2, 4, 6,
                1, 3, 5, 3, 7, 5,
            };
            BoxVertices = new VertexBuffer(Device, VertexPosition.VertexDeclaration, 8, BufferUsage.WriteOnly);
            BoxVertices.SetData(ArrayVertices);
            BoxIndices = new IndexBuffer(Device, IndexElementSize.SixteenBits, ArrayIndices.Length, BufferUsage.WriteOnly);
            BoxIndices.SetData(ArrayIndices);
        }
    }
}
