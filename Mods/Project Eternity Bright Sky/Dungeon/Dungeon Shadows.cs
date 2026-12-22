using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Draw_MainUnitShadow: after the map and the boxes, before the characters, each caster's SHADOW_MODEL is drawn as a shadow volume
    /// (MGDrawShadowFast, Vu_shadow). Every triangle becomes a prism from the triangle down along the floor's first light, its x and z
    /// scaled by 0.2 so it falls almost straight, to its drop on the plane ShadowDrop below the caster (12.8 for a character, CCharacter::
    /// DrawShadow). The prisms' faces are counted into the stencil against the scene's depth, up for one side and down for the other, writing
    /// nothing else; a scene pixel inside a prism ends with a count, and MGEndDrawShadow(0x40) darkens those pixels to half, once however
    /// many prisms hold them. A floor whose first light has no direction casts no shadow.
    /// </summary>
    public class DungeonShadows
    {
        /// <summary>
        /// Draw_MainUnitShadow scales light 0's x and z by this before the shadows are drawn.
        /// </summary>
        public const float LightSpread = 0.2f;

        /// <summary>
        /// MGEndDrawShadow(0x40): the shadowed picture keeps Cd * (1 - 64 / 128).
        /// </summary>
        public const float Shade = 0.5f;

        /// <summary>
        /// Dark Cloud 2's mgEndDrawShadow: the shadowed picture keeps Cd * (1 - 48 / 128).
        /// </summary>
        public const float GridFloorShade = 0.625f;

        /// <summary>
        /// The steepness Dark Cloud 2 gives the first light for the shadows (its y at least 0.8, whichever way it points).
        /// </summary>
        private const float GridFloorLeastDrop = 0.8f;

        /// <summary>
        /// A light this close to level drops no shadow on the plane (ShadowMatrix's 1e-3 guard).
        /// </summary>
        public const float LevelLight = 0.001f;

        public const int CornersPerPrism = 24;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly List<Vector3> ListCasterCorner;
        private readonly List<Vector3> ListVolumeCorner;
        private VertexPosition[] ArrayVolumeVertex;
        private readonly BasicEffect ShadowEffect;
        private readonly VertexPosition[] ArrayScreenCorner;
        private readonly DepthStencilState CountState;
        private readonly DepthStencilState ShadeState;
        private readonly BlendState NoColorState;
        private readonly BlendState ShadeBlendState;

        /// <summary>
        /// What a pixel in a shadow keeps of its colour: Shade, or GridFloorShade on a Dark Cloud 2 floor.
        /// </summary>
        private readonly float KeptColor;

        public DungeonShadows(GraphicsDevice GraphicsDevice)
            : this(GraphicsDevice, Shade)
        {
        }

        public DungeonShadows(GraphicsDevice GraphicsDevice, float KeptColor)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.KeptColor = KeptColor;
            ListCasterCorner = new List<Vector3>();
            ListVolumeCorner = new List<Vector3>();
            ArrayVolumeVertex = new VertexPosition[0];
            ShadowEffect = new BasicEffect(GraphicsDevice);
            ShadowEffect.LightingEnabled = false;
            ShadowEffect.TextureEnabled = false;
            ShadowEffect.VertexColorEnabled = false;
            ArrayScreenCorner = new VertexPosition[]
            {
                new VertexPosition(new Vector3(-1f, -1f, 0f)), new VertexPosition(new Vector3(-1f, 1f, 0f)), new VertexPosition(new Vector3(1f, -1f, 0f)),
                new VertexPosition(new Vector3(1f, -1f, 0f)), new VertexPosition(new Vector3(-1f, 1f, 0f)), new VertexPosition(new Vector3(1f, 1f, 0f)),
            };

            CountState = new DepthStencilState();
            CountState.DepthBufferEnable = true;
            CountState.DepthBufferWriteEnable = false;
            CountState.DepthBufferFunction = CompareFunction.LessEqual;
            CountState.StencilEnable = true;
            CountState.TwoSidedStencilMode = true;
            CountState.StencilFunction = CompareFunction.Always;
            CountState.StencilPass = StencilOperation.Increment;
            CountState.StencilFail = StencilOperation.Keep;
            CountState.StencilDepthBufferFail = StencilOperation.Keep;
            CountState.CounterClockwiseStencilFunction = CompareFunction.Always;
            CountState.CounterClockwiseStencilPass = StencilOperation.Decrement;
            CountState.CounterClockwiseStencilFail = StencilOperation.Keep;
            CountState.CounterClockwiseStencilDepthBufferFail = StencilOperation.Keep;

            ShadeState = new DepthStencilState();
            ShadeState.DepthBufferEnable = false;
            ShadeState.DepthBufferWriteEnable = false;
            ShadeState.StencilEnable = true;
            ShadeState.StencilFunction = CompareFunction.NotEqual;
            ShadeState.ReferenceStencil = 0;
            ShadeState.StencilPass = StencilOperation.Keep;

            NoColorState = new BlendState();
            NoColorState.ColorWriteChannels = ColorWriteChannels.None;

            ShadeBlendState = new BlendState();
            ShadeBlendState.ColorSourceBlend = Blend.Zero;
            ShadeBlendState.ColorDestinationBlend = Blend.SourceColor;
            ShadeBlendState.AlphaSourceBlend = Blend.Zero;
            ShadeBlendState.AlphaDestinationBlend = Blend.One;
        }

        /// <summary>
        /// The way the shadows fall from the floor's first light: its x and z scaled by LightSpread, normalized. Zero for a light with no
        /// direction or one too level to reach the plane.
        /// </summary>
        public static Vector3 GetShadowDirection(Vector3 LightDirection)
        {
            Vector3 Direction = new Vector3(LightDirection.X * LightSpread, LightDirection.Y, LightDirection.Z * LightSpread);
            if (Direction.LengthSquared() == 0f)
            {
                return Vector3.Zero;
            }

            Direction.Normalize();
            if (Math.Abs(Direction.Y) <= LevelLight)
            {
                return Vector3.Zero;
            }

            return Direction;
        }

        /// <summary>
        /// The way the shadows of a Dark Cloud 2 floor fall from its first light (DngDraw, DrawShadowActMonster).
        /// </summary>
        public static Vector3 GetGridFloorDirection(Vector3 LightDirection)
        {
            return Vector3.Normalize(new Vector3(LightDirection.X, Math.Max(GridFloorLeastDrop, Math.Abs(LightDirection.Y)), LightDirection.Z));
        }

        /// <summary>
        /// Where a point drops along Direction onto the level plane at PlaneY.
        /// </summary>
        public static Vector3 GetDrop(Vector3 Point, Vector3 Direction, float PlaneY)
        {
            return Point + Direction * ((PlaneY - Point.Y) / Direction.Y);
        }

        /// <summary>
        /// The prism of a triangle (A, B, C) down along Direction to PlaneY: both caps and three sides, eight triangles wound so each face
        /// turns out of the prism. The winding comes from the triangle's own normal against the way to its drop, so even a prism thinned to a
        /// sheet by a triangle almost along the light keeps its two sides opposite and they cancel. A triangle along the light or lying on
        /// the plane leaves none.
        /// </summary>
        public static void AddPrism(Vector3 A, Vector3 B, Vector3 C, Vector3 Direction, float PlaneY, List<Vector3> ListVolumeCorner)
        {
            Vector3 DropA = GetDrop(A, Direction, PlaneY);
            Vector3 DropB = GetDrop(B, Direction, PlaneY);
            Vector3 DropC = GetDrop(C, Direction, PlaneY);
            Vector3 Way = (DropA + DropB + DropC - A - B - C) / 3f;
            float Facing = Vector3.Dot(Vector3.Cross(B - A, C - A), Way);
            if (Facing == 0f)
            {
                return;
            }

            if (Facing > 0f)
            {
                Vector3 Swap = B;
                B = C;
                C = Swap;
                Swap = DropB;
                DropB = DropC;
                DropC = Swap;
            }

            ListVolumeCorner.Add(A);
            ListVolumeCorner.Add(B);
            ListVolumeCorner.Add(C);
            ListVolumeCorner.Add(DropA);
            ListVolumeCorner.Add(DropC);
            ListVolumeCorner.Add(DropB);
            AddSide(A, DropA, B, DropB, ListVolumeCorner);
            AddSide(B, DropB, C, DropC, ListVolumeCorner);
            AddSide(C, DropC, A, DropA, ListVolumeCorner);
        }

        /// <summary>
        /// The side of a prism along the top cap's edge from P to Q, as two triangles turned out of the prism.
        /// </summary>
        private static void AddSide(Vector3 P, Vector3 DropP, Vector3 Q, Vector3 DropQ, List<Vector3> ListVolumeCorner)
        {
            ListVolumeCorner.Add(P);
            ListVolumeCorner.Add(DropQ);
            ListVolumeCorner.Add(Q);
            ListVolumeCorner.Add(P);
            ListVolumeCorner.Add(DropP);
            ListVolumeCorner.Add(DropQ);
        }

        /// <summary>
        /// The volumes of a frame start empty.
        /// </summary>
        public void Begin()
        {
            ListVolumeCorner.Clear();
        }

        /// <summary>
        /// The shadow of one caster: its mesh as the posed model puts it at World, dropped along Direction to PlaneY. Nothing without a
        /// direction.
        /// </summary>
        public void AddCaster(ShadowMesh Mesh, CharacterModel PosedModel, Matrix World, float PlaneY, Vector3 Direction)
        {
            if (Mesh == null || PosedModel == null || Direction == Vector3.Zero)
            {
                return;
            }

            ListCasterCorner.Clear();
            Mesh.AddTriangles(PosedModel, World, ListCasterCorner);
            AddCasterPrisms(PlaneY, Direction);
        }

        /// <summary>
        /// The shadow of a Dark Cloud 2 character as its body stands (see ActionShadow.Pose), dropped along Direction to PlaneY.
        /// </summary>
        public void AddCaster(ActionShadow Shadow, float PlaneY, Vector3 Direction)
        {
            ListCasterCorner.Clear();
            Shadow.Mesh.AddTriangles(Shadow.ArrayNodeWorld, ListCasterCorner);
            AddCasterPrisms(PlaneY, Direction);
        }

        private void AddCasterPrisms(float PlaneY, Vector3 Direction)
        {
            for (int C = 0; C + 2 < ListCasterCorner.Count; C += 3)
            {
                AddPrism(ListCasterCorner[C], ListCasterCorner[C + 1], ListCasterCorner[C + 2], Direction, PlaneY, ListVolumeCorner);
            }
        }

        /// <summary>
        /// Counts the volumes into the stencil, darkens the pixels they hold and clears the count. The device is left drawing with the
        /// default depth test, alpha blending and no culling.
        /// </summary>
        public void Draw(Matrix View, Matrix Projection)
        {
            int VolumeCornerCount = ListVolumeCorner.Count;
            if (VolumeCornerCount == 0)
            {
                return;
            }

            if (ArrayVolumeVertex.Length < VolumeCornerCount)
            {
                ArrayVolumeVertex = new VertexPosition[VolumeCornerCount];
            }

            for (int C = 0; C < VolumeCornerCount; ++C)
            {
                ArrayVolumeVertex[C].Position = ListVolumeCorner[C];
            }

            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GraphicsDevice.BlendState = NoColorState;
            GraphicsDevice.DepthStencilState = CountState;
            ShadowEffect.World = Matrix.Identity;
            ShadowEffect.View = View;
            ShadowEffect.Projection = Projection;
            ShadowEffect.DiffuseColor = Vector3.One;
            ShadowEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVolumeVertex, 0, VolumeCornerCount / 3);

            GraphicsDevice.BlendState = ShadeBlendState;
            GraphicsDevice.DepthStencilState = ShadeState;
            ShadowEffect.View = Matrix.Identity;
            ShadowEffect.Projection = Matrix.Identity;
            ShadowEffect.DiffuseColor = new Vector3(KeptColor, KeptColor, KeptColor);
            ShadowEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayScreenCorner, 0, ArrayScreenCorner.Length / 3);

            GraphicsDevice.Clear(ClearOptions.Stencil, Vector4.Zero, 1f, 0);
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.BlendState = BlendState.AlphaBlend;
        }
    }
}
