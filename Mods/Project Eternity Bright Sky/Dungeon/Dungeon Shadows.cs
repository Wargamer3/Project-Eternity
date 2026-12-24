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
        /// EdDrawCharacter's MGEndDrawShadow(0x34) in a town: the shadowed picture keeps Cd * (1 - 52 / 128).
        /// </summary>
        public const float TownShade = 0.59375f;

        /// <summary>
        /// EdLimitShadowLight(light, 3) before a town's shadows: the first light's y takes this many times its size, and at least TownLeastDrop.
        /// </summary>
        private const float TownDropScale = 3f;
        private const float TownLeastDrop = 1f;

        /// <summary>
        /// What brings a shade mesh, often laid on the very faces it darkens, just before them.
        /// </summary>
        private const float ShadeDepthBias = -0.000002f;
        private const float ShadeSlopeBias = -1f;

        /// <summary>
        /// A light this close to level drops no shadow on the plane (ShadowMatrix's 1e-3 guard).
        /// </summary>
        public const float LevelLight = 0.001f;

        public const int CornersPerPrism = 24;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly List<Vector3> ListCasterCorner;
        private readonly List<Vector3> ListVolumeCorner;
        private readonly List<Vector3> ListShadeCorner;
        private VertexPosition[] ArrayVolumeVertex;
        private VertexPosition[] ArrayShadeVertex;
        private readonly BasicEffect ShadowEffect;
        private readonly VertexPosition[] ArrayScreenCorner;
        private readonly DepthStencilState CountState;
        private readonly DepthStencilState CountBehindState;
        private readonly DepthStencilState CountShadeState;
        private readonly RasterizerState ShadeMeshState;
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
            ListShadeCorner = new List<Vector3>();
            ArrayVolumeVertex = new VertexPosition[0];
            ArrayShadeVertex = new VertexPosition[0];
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

            CountBehindState = new DepthStencilState();
            CountBehindState.DepthBufferEnable = true;
            CountBehindState.DepthBufferWriteEnable = false;
            CountBehindState.DepthBufferFunction = CompareFunction.LessEqual;
            CountBehindState.StencilEnable = true;
            CountBehindState.TwoSidedStencilMode = true;
            CountBehindState.StencilFunction = CompareFunction.Always;
            CountBehindState.StencilPass = StencilOperation.Keep;
            CountBehindState.StencilFail = StencilOperation.Keep;
            CountBehindState.StencilDepthBufferFail = StencilOperation.Decrement;
            CountBehindState.CounterClockwiseStencilFunction = CompareFunction.Always;
            CountBehindState.CounterClockwiseStencilPass = StencilOperation.Keep;
            CountBehindState.CounterClockwiseStencilFail = StencilOperation.Keep;
            CountBehindState.CounterClockwiseStencilDepthBufferFail = StencilOperation.Increment;

            CountShadeState = new DepthStencilState();
            CountShadeState.DepthBufferEnable = true;
            CountShadeState.DepthBufferWriteEnable = false;
            CountShadeState.DepthBufferFunction = CompareFunction.LessEqual;
            CountShadeState.StencilEnable = true;
            CountShadeState.StencilFunction = CompareFunction.Always;
            CountShadeState.StencilPass = StencilOperation.Increment;
            CountShadeState.StencilFail = StencilOperation.Keep;
            CountShadeState.StencilDepthBufferFail = StencilOperation.Keep;

            ShadeMeshState = new RasterizerState();
            ShadeMeshState.CullMode = CullMode.None;
            ShadeMeshState.DepthBias = ShadeDepthBias;
            ShadeMeshState.SlopeScaleDepthBias = ShadeSlopeBias;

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
        /// The way a town's shadows fall from its first light (EdLimitShadowLight), steep whatever the hour.
        /// </summary>
        public static Vector3 GetTownDirection(Vector3 LightDirection)
        {
            return Vector3.Normalize(new Vector3(LightDirection.X, Math.Max(TownLeastDrop, LightDirection.Y * TownDropScale), LightDirection.Z));
        }

        /// <summary>
        /// What is left of the picture in a shadow that takes that many 128ths of it away (MGEndDrawShadow's alpha).
        /// </summary>
        public static float GetKeptColor(int TakenShade)
        {
            return 1f - TakenShade / 128f;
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
        /// The prisms of the triangles, three corners each, that face away from the light alone (MGDrawShadowFast2, MGDrawShadow), so that what
        /// casts the shadow stays bright on its lit side. Direction points to the light.
        /// </summary>
        public static void AddFarSidePrisms(List<Vector3> ListCorner, Vector3 Direction, float PlaneY, List<Vector3> ListVolumeCorner)
        {
            for (int C = 0; C + 2 < ListCorner.Count; C += 3)
            {
                Vector3 Normal = Vector3.Cross(ListCorner[C + 1] - ListCorner[C], ListCorner[C + 2] - ListCorner[C]);
                if (Vector3.Dot(Normal, Direction) <= 0f)
                {
                    AddPrism(ListCorner[C], ListCorner[C + 1], ListCorner[C + 2], Direction, PlaneY, ListVolumeCorner);
                }
            }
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
            ListShadeCorner.Clear();
        }

        /// <summary>
        /// Prisms already built, wound as AddPrism winds them.
        /// </summary>
        public void AddVolume(List<Vector3> ListCorner)
        {
            ListVolumeCorner.AddRange(ListCorner);
        }

        /// <summary>
        /// Triangles that darken the map wherever they are seen (MGDrawShade).
        /// </summary>
        public void AddShade(List<Vector3> ListCorner)
        {
            ListShadeCorner.AddRange(ListCorner);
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
        /// The shadow of a caster whose posed body carries its shadow mesh (see ShadowMesh.AddTrianglesOnBody).
        /// </summary>
        public void AddBodyCaster(ShadowMesh Mesh, CharacterModel PosedBody, Matrix World, float PlaneY, Vector3 Direction)
        {
            if (Direction == Vector3.Zero)
            {
                return;
            }

            ListCasterCorner.Clear();
            Mesh.AddTrianglesOnBody(PosedBody, World, ListCasterCorner);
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
            Draw(View, Projection, KeptColor, CountState);
        }

        /// <summary>
        /// The characters' shadows of a town, which keep more of the picture than a dungeon's.
        /// </summary>
        public void DrawTown(Matrix View, Matrix Projection)
        {
            Draw(View, Projection, TownShade, CountState);
        }

        /// <summary>
        /// The shadows of a map's parts, which keep MapKeptColor of the picture. The camera often stands in one of them, under a roof or behind a
        /// house: the volumes are counted by their faces behind the scene (the game closes them in front of the camera, Vu_shadow2).
        /// </summary>
        public void DrawMap(Matrix View, Matrix Projection, float MapKeptColor)
        {
            Draw(View, Projection, MapKeptColor, CountBehindState);
        }

        private static void FillVertices(List<Vector3> ListCorner, ref VertexPosition[] ArrayVertex)
        {
            if (ArrayVertex.Length < ListCorner.Count)
            {
                ArrayVertex = new VertexPosition[ListCorner.Count];
            }

            for (int C = 0; C < ListCorner.Count; ++C)
            {
                ArrayVertex[C].Position = ListCorner[C];
            }
        }

        private void Draw(Matrix View, Matrix Projection, float ShownColor, DepthStencilState VolumeState)
        {
            if (ListVolumeCorner.Count == 0 && ListShadeCorner.Count == 0)
            {
                return;
            }

            GraphicsDevice.BlendState = NoColorState;
            ShadowEffect.World = Matrix.Identity;
            ShadowEffect.View = View;
            ShadowEffect.Projection = Projection;
            ShadowEffect.DiffuseColor = Vector3.One;
            ShadowEffect.CurrentTechnique.Passes[0].Apply();
            if (ListShadeCorner.Count > 0)
            {
                FillVertices(ListShadeCorner, ref ArrayShadeVertex);
                GraphicsDevice.RasterizerState = ShadeMeshState;
                GraphicsDevice.DepthStencilState = CountShadeState;
                GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayShadeVertex, 0, ListShadeCorner.Count / 3);
            }

            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            if (ListVolumeCorner.Count > 0)
            {
                FillVertices(ListVolumeCorner, ref ArrayVolumeVertex);
                GraphicsDevice.DepthStencilState = VolumeState;
                GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVolumeVertex, 0, ListVolumeCorner.Count / 3);
            }

            GraphicsDevice.BlendState = ShadeBlendState;
            GraphicsDevice.DepthStencilState = ShadeState;
            ShadowEffect.View = Matrix.Identity;
            ShadowEffect.Projection = Matrix.Identity;
            ShadowEffect.DiffuseColor = new Vector3(ShownColor, ShownColor, ShownColor);
            ShadowEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayScreenCorner, 0, ArrayScreenCorner.Length / 3);

            GraphicsDevice.Clear(ClearOptions.Stencil, Vector4.Zero, 1f, 0);
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.BlendState = BlendState.AlphaBlend;
        }
    }
}
