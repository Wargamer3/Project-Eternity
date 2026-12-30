using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Cached piece silhouettes serve distant towns and structure depth passes.
    // Vertices remain local to a structure so moving the world anchor is cheap.
    public static class TownMass
    {
        sealed class Proxy : IDisposable
        {
            public int Revision;
            public GraphicsDevice Device;
            public int ModelRevision;
            // The ribbon routes the proxy left its dirt road tiles out for.
            public Vector2[][] Routes;
            public IList<BuildingItem> Buildings;
            public List<FurnitureItem> ListStreetLamp;
            public readonly List<string> Awaiting;
            public readonly List<ModelDraw> Models;
            public VertexBuffer Vertices;
            public BoundingBox Bounds;
            // The opaque surfaces of the models without detail levels, merged into one mesh in the structure's space, with each
            // vertex's texture as a slice of the towns' texture array.
            public VertexBuffer MergedVertices;
            public IndexBuffer MergedIndices;
            public int MergedTriangles;
            // The opaque surfaces of the models' detail levels, merged the same way: the levels the structure can show from where the player
            // stands. DetailIndices holds the level each group shows, one group after another, copied from ArrayDetailIndices when a group
            // changes level.
            public VertexBuffer DetailVertices;
            public DynamicIndexBuffer DetailIndices;
            public int[] ArrayDetailIndices;
            public int DetailTriangles;
            public readonly List<DetailPiece> ListDetailPieces;
            // The simplest level of every group, which casts the shadows of a city seen whole. It never changes, unlike what DetailIndices holds.
            public IndexBuffer SimplestIndices;
            public int SimplestTriangles;
            // Set once the proxy's models have all loaded, or when it must show a level its merge left out, until the merge of its detail surfaces
            // starts.
            public bool DetailPending;
            // How many of the finest levels the merge left out.
            public int LevelsLeftOut;
            // Set once a newer proxy replaces this one, so a merge that finishes later is dropped.
            public bool Disposed;

            public Proxy()
            {
                Awaiting = new List<string>();
                Models = new List<ModelDraw>();
                ListDetailPieces = new List<DetailPiece>();
            }

            public void Dispose()
            {
                Disposed = true;
                if (Vertices != null)
                {
                    Vertices.Dispose();
                }

                if (MergedVertices != null)
                {
                    MergedVertices.Dispose();
                    MergedIndices.Dispose();
                }

                DisposeDetail();
            }

            public void DisposeDetail()
            {
                if (DetailVertices != null)
                {
                    DetailVertices.Dispose();
                    DetailIndices.Dispose();
                    SimplestIndices.Dispose();
                    DetailVertices = null;
                }
            }
        }

        // The opaque surfaces of a proxy's models with detail levels, merged off the render thread for PublishDetailSurface.
        sealed class DetailSurface
        {
            public readonly int LevelsLeftOut;
            public TownMergedVertex[] ArrayVertices;
            public int[] ArrayIndices;
            public readonly List<DetailPiece> ListPieces;
            // The models whose opaque detail surfaces the merge holds.
            public readonly List<ModelDraw> ListMergedParts;

            public DetailSurface(int LevelsLeftOut)
            {
                this.LevelsLeftOut = LevelsLeftOut;
                ListPieces = new List<DetailPiece>();
                ListMergedParts = new List<ModelDraw>();
            }
        }

        // One group of detail levels in a proxy's merged detail mesh: where each of its levels' indices lie in ArrayDetailIndices, and
        // the level the proxy's DetailIndices holds for it.
        // Where a view looks from, and how much its projection enlarges what it shows.
        readonly struct DetailView
        {
            public readonly Vector3 Eye;
            public readonly float Zoom;

            public DetailView(Vector3 Eye, float Zoom)
            {
                this.Eye = Eye;
                this.Zoom = Zoom;
            }
        }

        sealed class DetailPiece
        {
            public readonly SurfaceGroup Group;
            // The group's largest side and its centre in the structure's space, which the level shown depends on.
            public readonly float WorldSize;
            public readonly Vector3 Center;
            public readonly int[] ArrayLevelStart;
            public readonly int[] ArrayLevelCount;
            // The finest level the merge holds. A group always keeps its last one.
            public readonly int FirstHeldLevel;
            // -1 when the group is hidden, -2 before the proxy first shows it.
            public int ShownLevel;

            public DetailPiece(SurfaceGroup Group, float WorldSize, Vector3 Center, int LevelsLeftOut)
            {
                FirstHeldLevel = Math.Min(LevelsLeftOut, Group.ArrayLevels.Length - 1);
                this.Group = Group;
                this.WorldSize = WorldSize;
                this.Center = Center;
                ArrayLevelStart = new int[Group.ArrayLevels.Length];
                ArrayLevelCount = new int[Group.ArrayLevels.Length];
                ShownLevel = -2;
            }
        }

        static readonly Dictionary<Structure, Proxy> Cache;
        static readonly HashSet<Structure> Broken;
        static readonly List<Structure> Nearby;
        // What the water reflects at most. The cliffs of one chunk alone can take fifty thousand triangles.
        const int MostMirroredTriangles = 131072;
        const int MostMirroredStructures = 32;
        // The structures Draw drew in the latest frame, for DrawFarDepth.
        static readonly List<Structure> ListHorizonStructure;
        // Writes depth without color.
        static readonly BlendState DepthOnly;
        static Effect Effect;
        static Texture2D WhiteTexture;
        static Dictionary<string, TownTexture> DicTextures;
        static int DiskBuilds;
        // The merge of one proxy's detail surfaces, which takes a few milliseconds per structure, running off the render thread, and the
        // proxy it is for.
        static Task<DetailSurface> DetailJob;
        static Proxy DetailJobProxy;
        // The finished merge being sent to the graphics card, a part each frame, and how much of it is there.
        static DetailSurface SentSurface;
        static VertexBuffer SentVertices;
        static int SentVertexCount;
        const int VerticesSentPerFrame = 100000;
        // What ShowDetailLevels gathers before it goes to a proxy's DetailIndices.
        static int[] ArrayShownIndices;
        // The structures in the order CheckDetailLevels goes through them, a few each frame.
        static readonly List<Structure> ListCheckedStructure;
        static int CheckedStructure;
        const int StructuresCheckedPerFrame = 8;
        // The views that chose the levels in the last frame, one for each player on the screen.
        static readonly List<DetailView> ListDetailView;
        // A group off the middle of the screen counts as closer than it is. A merge holds the levels its structure would show this much closer, so the
        // player can turn around and walk up to it, and gives up those it would not show even at the second share.
        const float HeldDistanceShare = 0.5f;
        const float DroppedDistanceShare = 0.35f;
        const int EveryLevelLeftOut = 8;
        // The town textures by their slice of the towns' texture array, gathered as each model is published. Slice 0 stays null, for white.
        static readonly List<TownTexture> ListSliceTexture = new List<TownTexture>();
        static readonly TownTextureArray AlbedoArray = new TownTextureArray();
        sealed class ModelMesh
        {
            public Vector3[] Points;
            public int[] Indices;
            public VertexBuffer Vertices;
            public BoundingBox Bounds;
            public VertexPositionColorNormalTexture[] ArraySurface;
            public IndexBuffer SurfaceIndices;
            public List<MaterialRange> ListMaterials;
            // The surfaces with a moving texture, such as a waterfall. They are drawn after everything solid, and neither hide nor shade anything.
            public List<MaterialRange> ListFlowingMaterials;
            public List<SurfaceGroup> ListGroups;
        }
        sealed class SurfaceGroup
        {
            public readonly GltfAuthoredLod Detail;
            public readonly Matrix NodePose;
            public readonly SurfaceLevel[] ArrayLevels;
            // How the group turns. Null for a group that stays still, which is nearly all of them.
            public readonly TurningSurface Turning;

            public SurfaceGroup(GltfAuthoredLod Detail, Matrix NodePose, TurningSurface Turning)
            {
                this.Detail = Detail;
                this.NodePose = NodePose;
                this.Turning = Turning;
                int Count = 1;
                if (Detail != null)
                {
                    Count = Detail.Nodes.Count;
                }
                ArrayLevels = new SurfaceLevel[Count];
            }

            public SurfaceLevel GetLevel(Matrix World, Matrix View, Matrix Projection)
            {
                if (Detail == null)
                {
                    return ArrayLevels[0];
                }
                int Level = Detail.Level(NodePose * World, View, Projection);
                if (Level < 0)
                {
                    return null;
                }
                return ArrayLevels[Level];
            }
        }
        sealed class SurfaceLevel
        {
            public int FirstMaterial;
            public int MaterialCount;
            public int FirstIndex;
            public int Triangles;
        }
        // A distant model being read in the background.
        sealed class ModelRead
        {
            public readonly string ModelPath;
            public readonly Task<ModelMesh> Reading;

            public ModelRead(string ModelPath, Task<ModelMesh> Reading)
            {
                this.ModelPath = ModelPath;
                this.Reading = Reading;
            }
        }
        sealed class MaterialRange
        {
            public int Start;
            public int Count;
            public TownTexture Texture;
            public int AlphaCut;
            public bool Blend;
            // A picture laid on the ground, such as a path. Its shadow would only show as dark bits beside it.
            public bool LiesOnGround;
            // The glass of closed rooms, whose windows shine at night. The alpha of its vertices holds their numbers.
            public bool IsWindow;
            // How its texture moves. Null for a surface that stays still.
            public GltfUvAnimation Flow;
        }
        sealed class ModelDraw
        {
            public ModelMesh Mesh;
            public Matrix Pose;
            // What tells its windows from those of another copy of the model.
            public int HouseNumber;
            public BuildingItem Road;
            public Vector3 Tint;
            // The proxy's merged mesh holds this model's opaque surfaces without detail levels, which its own draws then leave out.
            public bool Merged;
            // The proxy's merged detail mesh holds this model's opaque surfaces with detail levels, which its own draws then leave out.
            public bool DetailMerged;
            // The groups its own draws go through: those with a surface neither merged mesh holds.
            public readonly List<SurfaceGroup> ListDrawnGroups;

            public ModelDraw()
            {
                ListDrawnGroups = new List<SurfaceGroup>();
            }
        }
        static readonly Dictionary<string, ModelMesh> Models;
        static readonly Dictionary<string, float> DicModelDistances;
        static readonly HashSet<string> RequestedModels;
        // How many distant models are read at once while a world opens. In play, one at a time leaves the processor to the game.
        // A material whose name ends this way is a picture laid on the ground.
        const string GroundPictureName = " Ground Picture";
        const int OpeningReads = 8;
        // How many structures are read from the disk each frame, in play and while a world opens.
        const int PlayingDiskBuilds = 2;
        const int OpeningDiskBuilds = int.MaxValue;
        static readonly TaskScheduler OpeningScheduler;
        static readonly List<ModelRead> ListModelRead;
        static int LargestDiskBuilds = PlayingDiskBuilds;
        static int ModelRevision;
        // What Draw drew in the latest frame. Only Draw counts: the proxies drawn near the eye are left out.
        public static readonly TownDrawCounts FarCounts;
        static bool CountingFar;
        // Whether the view being drawn is the one the player sees, which chooses the detail levels. The shadows, the depths, and the reflections keep them.
        static bool ChoosingLevels;

        static TownMass()
        {
            FarCounts = new TownDrawCounts();
            DicTextures = new Dictionary<string, TownTexture>();
            Cache = new Dictionary<Structure, Proxy>();
            Broken = new HashSet<Structure>();
            Nearby = new List<Structure>();
            ListHorizonStructure = new List<Structure>();
            DepthOnly = new BlendState();
            DepthOnly.ColorWriteChannels = ColorWriteChannels.None;
            Models = new Dictionary<string, ModelMesh>(StringComparer.OrdinalIgnoreCase);
            DicModelDistances = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            RequestedModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ListModelRead = new List<ModelRead>();
            ListCheckedStructure = new List<Structure>();
            ListDetailView = new List<DetailView>();
            ArrayShownIndices = Array.Empty<int>();
            OpeningScheduler = new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, OpeningReads).ConcurrentScheduler;
        }


        public static bool Belongs(int Town)
        {
            return Town >= 0;
        }
        public static float Rise(BuildingItem Piece)
        {
            if (Piece == null)
            {
                return 0f;
            }
            else
            {
                return Piece.Reach().Height;
            }
        }

        public static void Reset()
        {
            foreach (Proxy ProxyToDispose in Cache.Values)
            {
                ProxyToDispose.Dispose();
            }
        
            Cache.Clear();
            Broken.Clear();
            Nearby.Clear();
            // In-flight imports only return CPU arrays; discarding the task here
            // cannot leave GPU resources attached to the previous world.
            ListModelRead.Clear();
            DetailJob = null;
            DetailJobProxy = null;
            DropSentSurface();
            ListCheckedStructure.Clear();
            ListDetailView.Clear();
            if (Effect != null)
            {
                Effect.Dispose();
                WhiteTexture.Dispose();
                Effect = null;
            }
            DicTextures = new Dictionary<string, TownTexture>();
            ListSliceTexture.Clear();
            AlbedoArray.Dispose();
            foreach (ModelMesh Mesh in Models.Values)
            {
                if (Mesh != null)
                {
                    if (Mesh.SurfaceIndices != null)
                    {
                        Mesh.SurfaceIndices.Dispose();
                    }
                    if (Mesh.ListMaterials != null)
                    {
                        foreach (MaterialRange SurfaceMaterial in Mesh.ListMaterials)
                        {
                            if (SurfaceMaterial.Texture != null)
                            {
                                SurfaceMaterial.Texture.Dispose();
                            }
                        }
                    }
                    VertexBuffer Vertices2 = Mesh.Vertices;

                    if (Vertices2 != null)
                    {
                        Vertices2.Dispose();
                    }
                }
            }
        
            Models.Clear();
            DicModelDistances.Clear();
            RequestedModels.Clear();
            ModelRevision++;
        }

        public static void Prepare(NavMapGameManager World)
        {
            LargestDiskBuilds = PlayingDiskBuilds;
            PrepareFrame(World);
            StartNearestRead();
            UpdateDetailSurfaces();
            ListDetailView.Clear();
        }

        static void PrepareFrame(NavMapGameManager World)
        {
            DiskBuilds = 0;
            PublishModels();
            Nearby.Clear();
            if (World != null && World.UpdatedMaps != null)
            {
                World.Structures.Overlapping(World.UpdatedMaps, 0f, Nearby);
            }
        }

        // Reads in the background the models of every structure, so the far towns don't fill in before the player's eyes. Called each frame until it says they are all there.
        public static bool PrepareWorld(GraphicsDevice Device, NavMapGameManager World)
        {
            LargestDiskBuilds = OpeningDiskBuilds;
            PrepareFrame(World);
            bool IsReady = true;
            foreach (Structure TownStructure in WorldStream.Structures.Structures)
            {
                if (!TownStructure.Alive || Broken.Contains(TownStructure))
                {
                    continue;
                }

                Proxy Mesh = Get(Device, TownStructure);
                if (Mesh == null || Mesh.Awaiting.Count > 0)
                {
                    IsReady = false;
                }
            }

            StartEveryRead();
            return IsReady;
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            Draw(Device, View, Projection, Origin, FogStart, FogSpan, FogTint, null, null);
        }

        internal static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint,
            HashSet<Structure> Detailed, SceneVisibility Visibility)
        {
            if (Device == null || WorldStream.Structures == null)
            {
                return;
            }
        
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            RenderCostFrame Costs = LifeSimRenderResources.Get(Device).Costs;
            FarCounts.Clear();
            ListHorizonStructure.Clear();
            CountingFar = true;
            ChoosingLevels = true;
            ListDetailView.Add(new DetailView(Matrix.Invert(View).Translation, Math.Abs(Projection.M22)));
            foreach (Structure TownStructure in WorldStream.Structures.Structures)
            {
                if (!TownStructure.Alive || (Visibility != null && !Visibility.ShowsProxy(TownStructure)))
                {
                    continue;
                }
        
                if (!Sight.Intersects(GetSightBounds(TownStructure, Origin)))
                {
                    continue;
                }
        
                if (Detailed != null && Detailed.Contains(TownStructure))
                {
                    continue;
                }

                ListHorizonStructure.Add(TownStructure);
                Costs.BeginStructureGroup(Device, TownStructure, RenderCostFrame.Categories.Horizon, "Horizon mass");
                DrawSolidSurfaces(Device, TownStructure, View, Projection, FogStart, FogSpan, FogTint);
                Costs.EndGroup(Device, 0, false);
            }

            CountingFar = false;
            ChoosingLevels = false;
        }

        // The structure's box in the view. The structure itself only knows its place across the ground until its pieces are read, so its height
        // comes from its proxy. A view from high above would otherwise look for it under its feet, and leave it out.
        static BoundingBox GetSightBounds(Structure TownStructure, Vector3 Origin)
        {
            if (Cache.TryGetValue(TownStructure, out Proxy Held) && Held != null && Held.Models.Count > 0)
            {
                Vector3 Shift = ChunkOrigin.Near(TownStructure.OriginX, TownStructure.OriginY);
                return new BoundingBox(Held.Bounds.Min + Shift, Held.Bounds.Max + Shift);
            }

            BoundingBox Foot = TownStructure.Bounds;
            return new BoundingBox(new Vector3(Foot.Min.X + Origin.X, Foot.Min.Z - 32f, Foot.Min.Y + Origin.Z), new Vector3(Foot.Max.X + Origin.X, Foot.Max.Z + 32f, Foot.Max.Y + Origin.Z));
        }

        // Draws the moving water of the structures Draw drew. Called once the sea is there, or it would cover the foam that floats on it.
        public static void DrawMovingWater(GraphicsDevice Device, Matrix View, Matrix Projection, float FogStart, float FogSpan, Vector3 FogTint)
        {
            CountingFar = true;
            foreach (Structure HorizonStructure in ListHorizonStructure)
            {
                DrawFlowingSurfaces(Device, HorizonStructure, View, Projection, FogStart, FogSpan, FogTint);
            }

            CountingFar = false;
        }

        // Draws the waterfalls among the structures near the eye, which the scene leaves out of its own pieces.
        public static void DrawNearWaterfalls(GraphicsDevice Device, List<Structure> ListDrawnStructure, Matrix View, Matrix Projection)
        {
            foreach (Structure DrawnStructure in ListDrawnStructure)
            {
                if (IsWaterfall(Device, DrawnStructure))
                {
                    DrawFlowingSurfaces(Device, DrawnStructure, View, Projection, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
                }
            }
        }

        // Whether a structure is made of moving water only. False while its models are not all read.
        public static bool IsWaterfall(GraphicsDevice Device, Structure House)
        {
            Proxy Mesh = Get(Device, House);
            if (Mesh == null || Mesh.Awaiting.Count > 0 || Mesh.Vertices != null || Mesh.Models.Count == 0)
            {
                return false;
            }

            foreach (ModelDraw Part in Mesh.Models)
            {
                if (Part.Mesh.ListFlowingMaterials == null || Part.Mesh.ListFlowingMaterials.Count == 0 || Part.Mesh.ListMaterials.Count > 0)
                {
                    return false;
                }
            }

            return true;
        }

        public static void DrawProxy(GraphicsDevice Device, Structure House, Matrix View, Matrix Projection)
        {
            ChoosingLevels = true;
            DrawSolidSurfaces(Device, House, View, Projection, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
            ChoosingLevels = false;
            DrawFlowingSurfaces(Device, House, View, Projection, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
        }

        static void DrawSolidSurfaces(GraphicsDevice Device, Structure House, Matrix View, Matrix Projection, float FogStart, float FogSpan, Vector3 FogTint)
        {
            Proxy Mesh = Get(Device, House);
            if (Mesh != null && Mesh.Awaiting.Count > 0)
            {
                Vector3 Eye = Matrix.Invert(View).Translation;
                Vector3 Center = ChunkOrigin.Near(House.OriginX, House.OriginY);
                float Distance = Vector3.DistanceSquared(Eye, Center);
                foreach (string PendingPath in Mesh.Awaiting)
                {
                    if (DicModelDistances.TryGetValue(PendingPath, out float Previous) && Distance < Previous)
                    {
                        DicModelDistances[PendingPath] = Distance;
                    }
                }
            }
            if (Mesh == null || (Mesh.Vertices == null && Mesh.Models.Count == 0))
            {
                return;
            }
        
            Vector3 Shift = ChunkOrigin.Near(House.OriginX, House.OriginY);
            if (!new BoundingFrustum(View * Projection).Intersects(new BoundingBox(Mesh.Bounds.Min + Shift, Mesh.Bounds.Max + Shift)))
            {
                return;
            }
        
            BindView(Device, View, Projection, FogStart, FogSpan, FogTint);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            if (CliffEdit.IsWall(House))
            {
                // The back of a wall is against the ground. The grass over its edge is only drawn nearby, so from behind the rock would show.
                Device.RasterizerState = RasterizerState.CullClockwise;
                if (WaterReflection.Rendering)
                {
                    // The mirror of the water turns every face over.
                    Device.RasterizerState = RasterizerState.CullCounterClockwise;
                }
            }

            Matrix World = Matrix.CreateTranslation(Shift);
            if (CountingFar)
            {
                FarCounts.Buildings++;
            }

            if (Mesh.MergedVertices != null)
            {
                DrawMergedSurface(Device, Mesh.MergedVertices, Mesh.MergedIndices, Mesh.MergedTriangles, World);
                CountFullDetail(Mesh.MergedTriangles);
            }

            if (Mesh.DetailVertices != null && ShowDetailLevels(Mesh, World, View, Projection))
            {
                if (Mesh.DetailTriangles > 0)
                {
                    DrawMergedSurface(Device, Mesh.DetailVertices, Mesh.DetailIndices, Mesh.DetailTriangles, World);
                    if (CountingFar)
                    {
                        FarCounts.Draws++;
                        FarCounts.Triangles += Mesh.DetailTriangles;
                    }
                }

                if (CountingFar)
                {
                    foreach (DetailPiece Piece in Mesh.ListDetailPieces)
                    {
                        if (Piece.ShownLevel < 0)
                        {
                            FarCounts.HiddenSurfaces++;
                        }
                    }
                }
            }

            Effect.CurrentTechnique = Effect.Techniques["TownSurface"];
            if (Mesh.Vertices != null)
            {
                SetSurfacePose(World);
                SetSurfaceMaterial(Vector3.One, WhiteTexture, 0);
                DrawBuffer(Device, Effect, Mesh.Vertices);
                CountFullDetail(Mesh.Vertices.VertexCount / 3);
            }
            foreach (ModelDraw Part in Mesh.Models)
            {
                Matrix SurfaceWorld = Part.Pose * World;
                if (Part.Road != null && CountingFar)
                {
                    FarCounts.Roads++;
                }

                if (Part.Road != null && !RoadTile.GetGroundPose(Part.Road, Shift, null, House, out SurfaceWorld))
                {
                    continue;
                }
                if (Part.Mesh.ListMaterials != null && Part.ListDrawnGroups.Count == 0)
                {
                    continue;
                }
                SetSurfacePose(SurfaceWorld);
                if (Part.Mesh.ListMaterials == null)
                {
                    Device.BlendState = BlendState.Opaque;
                    SetSurfaceMaterial(Part.Tint, WhiteTexture, 0);
                    DrawBuffer(Device, Effect, Part.Mesh.Vertices);
                    if (Part.Mesh.Vertices != null)
                    {
                        CountFullDetail(Part.Mesh.Vertices.VertexCount / 3);
                    }

                    continue;
                }
                Device.SetVertexBuffer(Part.Mesh.Vertices);
                Device.Indices = Part.Mesh.SurfaceIndices;
                foreach (SurfaceGroup Group in Part.ListDrawnGroups)
                {
                    SurfaceLevel Level = Group.GetLevel(SurfaceWorld, View, Projection);
                    if (Level == null)
                    {
                        // The merged detail mesh counts the groups it holds.
                        if (CountingFar && Mesh.DetailVertices == null)
                        {
                            FarCounts.HiddenSurfaces++;
                        }

                        continue;
                    }

                    if (Group.Turning != null)
                    {
                        SetSurfacePose(Group.Turning.GetTurn(GetMotionSeconds(Device)) * SurfaceWorld);
                    }

                    for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
                    {
                        MaterialRange SurfaceMaterial = Part.Mesh.ListMaterials[M];
                        if (IsMergedPart(Part, Group) && IsMergedMaterial(SurfaceMaterial))
                        {
                            continue;
                        }

                        Texture2D Albedo = WhiteTexture;
                        if (SurfaceMaterial.Texture != null)
                        {
                            Albedo = SurfaceMaterial.Texture.Upload(Device);
                        }
                        if (SurfaceMaterial.Blend)
                        {
                            Device.BlendState = BlendState.NonPremultiplied;
                        }
                        else
                        {
                            Device.BlendState = BlendState.Opaque;
                        }
                        SetSurfaceMaterial(Vector3.One, Albedo, SurfaceMaterial.AlphaCut);
                        if (SurfaceMaterial.IsWindow)
                        {
                            Effect.Parameters["HouseNumber"].SetValue(Convert.ToSingle(Part.HouseNumber));
                        }
                        Effect.CurrentTechnique.Passes[0].Apply();
                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, SurfaceMaterial.Start, SurfaceMaterial.Count);
                        if (Group.Detail == null)
                        {
                            CountFullDetail(SurfaceMaterial.Count);
                        }
                        else if (CountingFar)
                        {
                            FarCounts.Draws++;
                            FarCounts.Triangles += SurfaceMaterial.Count;
                        }
                    }

                    if (Group.Turning != null)
                    {
                        SetSurfacePose(SurfaceWorld);
                    }
                }
            }
        }

        // The clock of the placed models near the eye, so a mill does not jump when its own model replaces its distant copy.
        static double GetMotionSeconds(GraphicsDevice Device)
        {
            return LifeSimRenderResources.Get(Device).TavernEffects.Seconds;
        }


        // Gives the effect the view, the fog, and the light of the hour.
        static void BindView(GraphicsDevice Device, Matrix View, Matrix Projection, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (Effect == null || Effect.GraphicsDevice != Device)
            {
                if (Effect != null)
                {
                    Effect.Dispose();
                    WhiteTexture.Dispose();
                }
                string ShaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "TownSurface.mgfx");
                Effect = new Effect(Device, File.ReadAllBytes(ShaderPath));
                WhiteTexture = new Texture2D(Device, 1, 1);
                WhiteTexture.SetData(new[] { Color.White });
            }

            Effect.Parameters["ViewProjection"].SetValue(View * Projection);
            Effect.Parameters["Eye"].SetValue(Matrix.Invert(View).Translation);
            Effect.Parameters["FogRange"].SetValue(new Vector2(FogStart, FogSpan));
            Effect.Parameters["FogTint"].SetValue(FogTint);
            Effect.Parameters["Ambient"].SetValue(SkyDraw.SkyAmbient);
            Effect.Parameters["TowardSun"].SetValue(SkyDraw.KeyDirection);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["LitWindowRanks"].SetValue(WindowPanes.LitRankCount);
            Effect.Parameters["TowardFill"].SetValue(SkyDraw.FillDirection);
            Effect.Parameters["FillColor"].SetValue(SkyDraw.FillColor);
            Effect.Parameters["GroundShare"].SetValue(SkyDraw.GroundShare);
            LifeSimRenderResources.Get(Device).Shadows.Apply(Effect);
            LampGlow.Apply(Effect);
        }

        // Moving water lets what is behind it show through, so it is drawn once everything solid is there.
        static void DrawFlowingSurfaces(GraphicsDevice Device, Structure House, Matrix View, Matrix Projection, float FogStart, float FogSpan, Vector3 FogTint)
        {
            Proxy Mesh = Get(Device, House);
            if (Mesh == null)
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(House.OriginX, House.OriginY);
            foreach (ModelDraw Part in Mesh.Models)
            {
                if (Part.Mesh.ListFlowingMaterials == null || Part.Mesh.ListFlowingMaterials.Count == 0)
                {
                    continue;
                }

                BindView(Device, View, Projection, FogStart, FogSpan, FogTint);
                SetSurfacePose(Part.Pose * Matrix.CreateTranslation(Shift));
                Effect.CurrentTechnique = Effect.Techniques["TownSurface"];
                Device.BlendState = BlendState.NonPremultiplied;
                Device.DepthStencilState = DepthStencilState.DepthRead;
                Device.RasterizerState = RasterizerState.CullNone;
                Device.SetVertexBuffer(Part.Mesh.Vertices);
                Device.Indices = Part.Mesh.SurfaceIndices;
                foreach (MaterialRange SurfaceMaterial in Part.Mesh.ListFlowingMaterials)
                {
                    SetSurfaceMaterial(Vector3.One, SurfaceMaterial.Texture.Upload(Device), SurfaceMaterial.AlphaCut);
                    Effect.Parameters["UvShift"].SetValue(SurfaceMaterial.Flow.Sample(WaterDraw.Time));
                    Effect.CurrentTechnique.Passes[0].Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, SurfaceMaterial.Start, SurfaceMaterial.Count);
                    CountFullDetail(SurfaceMaterial.Count);
                }

                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
            }
        }

        // Counts a draw of a surface that keeps its full detail at any distance.
        static void CountFullDetail(int Triangles)
        {
            if (!CountingFar)
            {
                return;
            }

            FarCounts.Draws++;
            FarCounts.Triangles += Triangles;
            FarCounts.FullDetailDraws++;
            FarCounts.FullDetailTriangles += Triangles;
        }

        static void SetSurfacePose(Matrix World)
        {
            Effect.Parameters["World"].SetValue(World);
            Effect.Parameters["NormalTransform"].SetValue(Matrix.Transpose(Matrix.Invert(World)));
        }

        static void SetSurfaceMaterial(Vector3 Tint, Texture2D Albedo, int AlphaCut)
        {
            Effect.Parameters["Tint"].SetValue(Tint);
            Effect.Parameters["UvShift"].SetValue(Vector2.Zero);
            Effect.Parameters["Albedo"].SetValue(Albedo);
            Effect.Parameters["AlphaCut"].SetValue(AlphaCut / 255f);
            Effect.Parameters["HouseNumber"].SetValue(-1f);
        }

        public static void DrawReflection(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Eye, float Reach)
        {
            int Count = 0, Triangles = 0;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            List<MirroredStructure> ListMirroredStructure = new List<MirroredStructure>();
            foreach (Structure NearbyStructure in Nearby)
            {
                if (!NearbyStructure.Alive)
                {
                    continue;
                }
        
                Proxy NearbyMesh = Get(Device, NearbyStructure);
                if (NearbyMesh == null)
                {
                    continue;
                }
        
                Vector3 NearbyShift = ChunkOrigin.Near(NearbyStructure.OriginX, NearbyStructure.OriginY);
                BoundingBox Box = new BoundingBox(NearbyMesh.Bounds.Min + NearbyShift, NearbyMesh.Bounds.Max + NearbyShift);
                float EyeDistance = Vector3.DistanceSquared(Vector3.Clamp(Eye, Box.Min, Box.Max), Eye);
                if (EyeDistance <= Reach * Reach && Sight.Intersects(Box))
                {
                    ListMirroredStructure.Add(new MirroredStructure(NearbyStructure, EyeDistance));
                }
            }

            // Only some of the structures are drawn. One left out would show what it hides, upside down in the water.
            ListMirroredStructure.Sort(MirroredStructure.CompareOrder);
            foreach (MirroredStructure Reflected in ListMirroredStructure)
            {
                Structure NearbyStructure = Reflected.Placed;
                Proxy Mesh = Get(Device, NearbyStructure);
                Vector3 Shift = ChunkOrigin.Near(NearbyStructure.OriginX, NearbyStructure.OriginY);
                int Cost = 0;
                if (Mesh.Vertices != null)
                {
                    Cost = Mesh.Vertices.VertexCount / 3;
                }
                foreach (ModelDraw Surface in Mesh.Models)
                {
                    if (Surface.Mesh.ListGroups == null)
                    {
                        Cost += Surface.Mesh.Indices.Length / 3;
                        continue;
                    }
                    Matrix SurfaceWorld = Surface.Pose * Matrix.CreateTranslation(Shift);
                    if (Surface.Road != null && !RoadTile.GetGroundPose(Surface.Road, Shift, null, NearbyStructure, out SurfaceWorld))
                    {
                        continue;
                    }
                    foreach (SurfaceGroup Group in Surface.Mesh.ListGroups)
                    {
                        SurfaceLevel Level = Group.GetLevel(SurfaceWorld, View, Projection);
                        if (Level != null)
                        {
                            Cost += Level.Triangles;
                        }
                    }
                }

                if (Triangles + Cost > MostMirroredTriangles)
                {
                    continue;
                }
        
                DrawSolidSurfaces(Device, NearbyStructure, View, Projection, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
                DrawFlowingSurfaces(Device, NearbyStructure, View, Projection, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
                Triangles += Cost;
                if (++Count >= MostMirroredStructures)
                {
                    break;
                }
            }
        }

        // Draws the structures that cast in a shadow map. WholeWorld: all of them, where the camera can stand far from the loaded ones.
        // Simplest: with their simplest detail level, for a map whose texels are too wide to show more. ThroughGlass: without their glass, which the light of the
        // sun and the sky goes through.
        public static void DrawDepth(GraphicsDevice Device, Effect Depth, Matrix View, Matrix Projection, bool WholeWorld, bool Simplest, bool ThroughGlass)
        {
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Device.BlendState = BlendState.Opaque;
            if (WholeWorld && WorldStream.Structures != null)
            {
                foreach (Structure TownStructure in WorldStream.Structures.Structures)
                {
                    if (TownStructure.Alive)
                    {
                        DrawProxyDepth(Device, Depth, TownStructure, View, Projection, Sight, Simplest, ThroughGlass);
                    }
                }

                return;
            }

            foreach (Structure NearbyStructure in Nearby)
            {
                if (NearbyStructure.Alive && NearbyStructure.ShowsPieces())
                {
                    DrawProxyDepth(Device, Depth, NearbyStructure, View, Projection, Sight, Simplest, ThroughGlass);
                }
            }
        }

        // Puts the structures the horizon drew back in the scene's depth, without color, once the scene has cleared the horizon's depth.
        // The trees and the rest of the scene then stay behind them, as the horizon's projection cannot share its depth with the scene's.
        public static void DrawFarDepth(GraphicsDevice Device, Effect Depth, Matrix View, Matrix Projection)
        {
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Device.BlendState = DepthOnly;
            foreach (Structure HorizonStructure in ListHorizonStructure)
            {
                DrawProxyDepth(Device, Depth, HorizonStructure, View, Projection, Sight, false, false);
            }

            Device.BlendState = BlendState.Opaque;
        }

        // Puts the structures of the last view in the depth of the current target, without color, so what another game draws there stays behind them.
        // ReplacedStructure: the one that game draws itself, or null.
        public static void DrawViewDepth(GraphicsDevice Device, Matrix View, Matrix Projection, Structure ReplacedStructure)
        {
            Effect Depth = LifeSimRenderResources.Get(Device).Shadows.GetDepthEffect(Device);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Device.BlendState = DepthOnly;
            foreach (Structure HorizonStructure in ListHorizonStructure)
            {
                if (HorizonStructure != ReplacedStructure)
                {
                    DrawProxyDepth(Device, Depth, HorizonStructure, View, Projection, Sight, false, false);
                }
            }

            // The horizon leaves out the ones close enough to be drawn piece by piece.
            foreach (Structure NearbyStructure in Nearby)
            {
                if (NearbyStructure.Alive && NearbyStructure != ReplacedStructure && !ListHorizonStructure.Contains(NearbyStructure))
                {
                    DrawProxyDepth(Device, Depth, NearbyStructure, View, Projection, Sight, false, false);
                }
            }

            Device.BlendState = BlendState.Opaque;
        }

        // Asks for the models that DrawViewDepth needs of the structures near the last view, which are read in the background. True once they are all there.
        public static bool PrepareViewDepth(GraphicsDevice Device, Structure ReplacedStructure)
        {
            foreach (Structure NearbyStructure in Nearby)
            {
                if (!NearbyStructure.Alive || NearbyStructure == ReplacedStructure || Broken.Contains(NearbyStructure))
                {
                    continue;
                }

                Proxy Mesh = Get(Device, NearbyStructure);
                if (Mesh == null || Mesh.Awaiting.Count > 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Draws a structure's proxy in Depth with the blend state already set.
        static void DrawProxyDepth(GraphicsDevice Device, Effect Depth, Structure House, Matrix View, Matrix Projection, BoundingFrustum Sight, bool Simplest,
            bool ThroughGlass)
        {
            Proxy Mesh = Get(Device, House);
            if (Mesh == null || (Mesh.Vertices == null && Mesh.Models.Count == 0))
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(House.OriginX, House.OriginY);
            if (!Sight.Intersects(new BoundingBox(Mesh.Bounds.Min + Shift, Mesh.Bounds.Max + Shift)))
            {
                return;
            }

            Depth.CurrentTechnique = Depth.Techniques["Depth"];
            Matrix World = Matrix.CreateTranslation(Shift);
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Depth.Parameters["WorldViewProj"].SetValue(World * View * Projection);
            DrawBuffer(Device, Depth, Mesh.Vertices);
            if (Mesh.MergedVertices != null)
            {
                Device.SetVertexBuffer(Mesh.MergedVertices);
                Device.Indices = Mesh.MergedIndices;
                foreach (EffectPass DepthPass in Depth.CurrentTechnique.Passes)
                {
                    DepthPass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Mesh.MergedTriangles);
                }
            }

            if (Mesh.DetailVertices != null && Simplest)
            {
                if (Mesh.SimplestTriangles > 0)
                {
                    Device.SetVertexBuffer(Mesh.DetailVertices);
                    Device.Indices = Mesh.SimplestIndices;
                    foreach (EffectPass DepthPass in Depth.CurrentTechnique.Passes)
                    {
                        DepthPass.Apply();
                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Mesh.SimplestTriangles);
                    }
                }
            }
            else if (Mesh.DetailVertices != null && ShowDetailLevels(Mesh, World, View, Projection))
            {
                if (Mesh.DetailTriangles > 0)
                {
                    Device.SetVertexBuffer(Mesh.DetailVertices);
                    Device.Indices = Mesh.DetailIndices;
                    foreach (EffectPass DepthPass in Depth.CurrentTechnique.Passes)
                    {
                        DepthPass.Apply();
                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Mesh.DetailTriangles);
                    }
                }
            }

            foreach (ModelDraw Part in Mesh.Models)
            {
                // A terrain-following road decal contributes no building shadow.
                if (Part.Road != null)
                {
                    continue;
                }
                if (Part.Mesh.SurfaceIndices != null && Part.ListDrawnGroups.Count == 0)
                {
                    continue;
                }
                Matrix SurfaceWorld = Part.Pose * World;
                Depth.Parameters["WorldViewProj"].SetValue(SurfaceWorld * View * Projection);
                if (Part.Mesh.SurfaceIndices != null)
                {
                    Device.SetVertexBuffer(Part.Mesh.Vertices);
                    Device.Indices = Part.Mesh.SurfaceIndices;
                    foreach (EffectPass DepthPass in Depth.CurrentTechnique.Passes)
                    {
                        DepthPass.Apply();
                        int FirstIndex = 0;
                        int Triangles = 0;
                        foreach (SurfaceGroup Group in Part.ListDrawnGroups)
                        {
                            SurfaceLevel Level = Group.GetLevel(SurfaceWorld, View, Projection);
                            if (Level == null || Level.Triangles == 0 || Group.Turning != null)
                            {
                                continue;
                            }

                            // A merged mesh drew this group's opaque surfaces, so only its others draw here, one material at a time. The ones with
                            // holes wait for DrawCutOutDepth.
                            bool Merged = IsMergedPart(Part, Group);
                            if (Merged || !CastsWhole(Part.Mesh, Level, ThroughGlass))
                            {
                                for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
                                {
                                    MaterialRange SurfaceMaterial = Part.Mesh.ListMaterials[M];
                                    if (CastsWhole(SurfaceMaterial, ThroughGlass) && (!Merged || !IsMergedMaterial(SurfaceMaterial)))
                                    {
                                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, SurfaceMaterial.Start, SurfaceMaterial.Count);
                                    }
                                }

                                continue;
                            }

                            if (FirstIndex + Triangles * 3 != Level.FirstIndex)
                            {
                                if (Triangles > 0)
                                {
                                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, FirstIndex, Triangles);
                                }
                                FirstIndex = Level.FirstIndex;
                                Triangles = 0;
                            }
                            Triangles += Level.Triangles;
                        }
                        if (Triangles > 0)
                        {
                            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, FirstIndex, Triangles);
                        }
                    }

                    DrawCutOutDepth(Device, Depth, Part, SurfaceWorld, View, Projection);
                    DrawTurningDepth(Device, Depth, Part, SurfaceWorld * View * Projection);
                }
                else
                {
                    DrawBuffer(Device, Depth, Part.Mesh.Vertices);
                }
            }
        }

        // Whether the picture's holes show through the surface, which then casts the shadow of what the picture keeps.
        static bool IsCutOut(MaterialRange SurfaceMaterial)
        {
            return SurfaceMaterial.AlphaCut > 0 && !SurfaceMaterial.Blend && SurfaceMaterial.Texture != null;
        }

        static bool CastsWhole(MaterialRange SurfaceMaterial, bool ThroughGlass)
        {
            return !IsCutOut(SurfaceMaterial) && !(ThroughGlass && SurfaceMaterial.Blend);
        }

        static bool CastsWhole(ModelMesh Mesh, SurfaceLevel Level, bool ThroughGlass)
        {
            for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
            {
                if (!CastsWhole(Mesh.ListMaterials[M], ThroughGlass))
                {
                    return false;
                }
            }

            return true;
        }

        // Draws the still surfaces with holes of the model whose buffers are bound.
        static void DrawCutOutDepth(GraphicsDevice Device, Effect Depth, ModelDraw Part, Matrix SurfaceWorld, Matrix View, Matrix Projection)
        {
            Depth.CurrentTechnique = Depth.Techniques["CutOut"];
            foreach (SurfaceGroup Group in Part.ListDrawnGroups)
            {
                SurfaceLevel Level = Group.GetLevel(SurfaceWorld, View, Projection);
                if (Level == null || Level.Triangles == 0 || Group.Turning != null)
                {
                    continue;
                }

                for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
                {
                    MaterialRange SurfaceMaterial = Part.Mesh.ListMaterials[M];
                    if (!IsCutOut(SurfaceMaterial) || SurfaceMaterial.LiesOnGround)
                    {
                        continue;
                    }

                    Depth.Parameters["ColorMap"].SetValue(SurfaceMaterial.Texture.Upload(Device));
                    Depth.Parameters["AlphaCut"].SetValue(SurfaceMaterial.AlphaCut / 255f);
                    foreach (EffectPass DepthPass in Depth.CurrentTechnique.Passes)
                    {
                        DepthPass.Apply();
                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, SurfaceMaterial.Start, SurfaceMaterial.Count);
                    }
                }
            }

            Depth.CurrentTechnique = Depth.Techniques["Depth"];
        }

        // Draws the turning groups of the model whose buffers are bound, each in its own place of the moment.
        static void DrawTurningDepth(GraphicsDevice Device, Effect Depth, ModelDraw Part, Matrix SurfaceWorldViewProjection)
        {
            foreach (SurfaceGroup Group in Part.ListDrawnGroups)
            {
                if (Group.Turning == null)
                {
                    continue;
                }

                Depth.Parameters["WorldViewProj"].SetValue(Group.Turning.GetTurn(GetMotionSeconds(Device)) * SurfaceWorldViewProjection);
                foreach (EffectPass DepthPass in Depth.CurrentTechnique.Passes)
                {
                    DepthPass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, Group.ArrayLevels[0].FirstIndex, Group.ArrayLevels[0].Triangles);
                }
            }
        }

        // In a merged mesh, the alpha of a window holds its rank, which counts the house it belongs to.
        static Color GetMergedColor(MaterialRange SurfaceMaterial, Color SourceColor, int HouseNumber)
        {
            if (SurfaceMaterial.IsWindow)
            {
                SourceColor.A = Convert.ToByte(WindowPanes.GetRank(SourceColor.A, HouseNumber));
            }

            return SourceColor;
        }

        // A surface the merged mesh can hold: opaque and without an alpha cut, so the merged draw needs no material state.
        static bool IsMergedMaterial(MaterialRange SurfaceMaterial)
        {
            return !SurfaceMaterial.Blend && SurfaceMaterial.AlphaCut == 0;
        }

        // Keeps in each model's ListDrawnGroups only the groups with a surface the proxy's merged meshes do not hold, so a model the merged
        // meshes hold whole costs nothing more to draw.
        static void CollectDrawnGroups(Proxy Made)
        {
            foreach (ModelDraw Part in Made.Models)
            {
                if (Part.Mesh.ListMaterials == null)
                {
                    continue;
                }

                Part.ListDrawnGroups.Clear();
                foreach (SurfaceGroup Group in Part.Mesh.ListGroups)
                {
                    if (HasUnmergedSurface(Part, Group))
                    {
                        Part.ListDrawnGroups.Add(Group);
                    }
                }
            }
        }

        // Whether a level of the group holds a surface neither merged mesh holds for this model.
        static bool HasUnmergedSurface(ModelDraw Part, SurfaceGroup Group)
        {
            foreach (SurfaceLevel Level in Group.ArrayLevels)
            {
                if (Level == null)
                {
                    continue;
                }

                for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
                {
                    if (!IsMergedPart(Part, Group) || !IsMergedMaterial(Part.Mesh.ListMaterials[M]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Whether one of the proxy's merged meshes holds the group's opaque surfaces.
        static bool IsMergedPart(ModelDraw Part, SurfaceGroup Group)
        {
            if (Group.Turning != null)
            {
                return false;
            }

            if (Group.Detail == null)
            {
                return Part.Merged;
            }

            return Part.DetailMerged;
        }

        // Records the slice of each texture of a published model, so the towns' texture array holds it.
        static void AddSliceTextures(ModelMesh PublishedMesh)
        {
            if (PublishedMesh == null || PublishedMesh.ListMaterials == null)
            {
                return;
            }

            foreach (MaterialRange SurfaceMaterial in PublishedMesh.ListMaterials)
            {
                if (SurfaceMaterial.Texture == null)
                {
                    continue;
                }

                while (ListSliceTexture.Count <= SurfaceMaterial.Texture.Slice)
                {
                    ListSliceTexture.Add(null);
                }

                ListSliceTexture[SurfaceMaterial.Texture.Slice] = SurfaceMaterial.Texture;
            }
        }

        // Merges the opaque surfaces of the proxy's models without detail levels into one mesh in the structure's space. The roads follow
        // the ground, the surfaces with detail levels change with distance, and the turning ones move, so they keep their own draws.
        static void BuildMergedSurface(GraphicsDevice Device, Proxy Made)
        {
            List<TownMergedVertex> ListMergedVertex = new List<TownMergedVertex>();
            List<int> ListMergedIndex = new List<int>();
            foreach (ModelDraw Part in Made.Models)
            {
                if (Part.Road != null || Part.Mesh.ListMaterials == null)
                {
                    continue;
                }

                Matrix NormalPose = Matrix.Transpose(Matrix.Invert(Part.Pose));
                // Each source vertex's place in the merged mesh, or -1 before it is added.
                int[] ArrayMergedIndex = new int[Part.Mesh.ArraySurface.Length];
                for (int V = 0; V < ArrayMergedIndex.Length; V++)
                {
                    ArrayMergedIndex[V] = -1;
                }

                foreach (SurfaceGroup Group in Part.Mesh.ListGroups)
                {
                    SurfaceLevel Level = Group.ArrayLevels[0];
                    if (Group.Detail != null || Group.Turning != null || Level == null)
                    {
                        continue;
                    }

                    for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
                    {
                        MaterialRange SurfaceMaterial = Part.Mesh.ListMaterials[M];
                        if (!IsMergedMaterial(SurfaceMaterial))
                        {
                            continue;
                        }

                        Part.Merged = true;
                        int Slice = 0;
                        if (SurfaceMaterial.Texture != null)
                        {
                            Slice = SurfaceMaterial.Texture.Slice;
                        }

                        for (int I = SurfaceMaterial.Start; I < SurfaceMaterial.Start + SurfaceMaterial.Count * 3; I++)
                        {
                            int SourceIndex = Part.Mesh.Indices[I];
                            if (ArrayMergedIndex[SourceIndex] < 0)
                            {
                                VertexPositionColorNormalTexture Source = Part.Mesh.ArraySurface[SourceIndex];
                                Vector3 Position = Vector3.Transform(Source.Position, Part.Pose);
                                Vector3 Normal = Vector3.TransformNormal(Source.Normal, NormalPose);
                                Vector3 Uvw = new Vector3(Source.TextureCoordinate, Slice);
                                ArrayMergedIndex[SourceIndex] = ListMergedVertex.Count;
                                ListMergedVertex.Add(new TownMergedVertex(Position, GetMergedColor(SurfaceMaterial, Source.Color, Part.HouseNumber), Normal, Uvw));
                            }

                            ListMergedIndex.Add(ArrayMergedIndex[SourceIndex]);
                        }
                    }
                }
            }

            CollectDrawnGroups(Made);
            if (ListMergedIndex.Count == 0)
            {
                return;
            }

            Made.MergedVertices = new VertexBuffer(Device, TownMergedVertex.Declaration, ListMergedVertex.Count, BufferUsage.WriteOnly);
            Made.MergedVertices.SetData(ListMergedVertex.ToArray());
            Made.MergedIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListMergedIndex.Count, BufferUsage.WriteOnly);
            Made.MergedIndices.SetData(ListMergedIndex.ToArray());
            Made.MergedTriangles = ListMergedIndex.Count / 3;
        }

        // Merges the opaque surfaces of a proxy's models with detail levels into one mesh in the structure's space, all their levels but the finest
        // ones left out, and records where each group's levels lie, so DetailIndices can hold the level each group shows. Runs off the render thread: it
        // only reads the models, which stay as they are once the proxy is built.
        static DetailSurface MergeDetailSurface(List<ModelDraw> ListParts, int LevelsLeftOut)
        {
            DetailSurface Merged = new DetailSurface(LevelsLeftOut);
            List<TownMergedVertex> ListMergedVertex = new List<TownMergedVertex>();
            List<int> ListMergedIndex = new List<int>();
            foreach (ModelDraw Part in ListParts)
            {
                if (Part.Road != null || Part.Mesh.ListMaterials == null)
                {
                    continue;
                }

                Matrix NormalPose = Matrix.Transpose(Matrix.Invert(Part.Pose));
                // Each source vertex's place in the merged mesh, or -1 before it is added.
                int[] ArrayMergedIndex = new int[Part.Mesh.ArraySurface.Length];
                for (int V = 0; V < ArrayMergedIndex.Length; V++)
                {
                    ArrayMergedIndex[V] = -1;
                }

                foreach (SurfaceGroup Group in Part.Mesh.ListGroups)
                {
                    if (Group.Detail == null)
                    {
                        continue;
                    }

                    Matrix GroupPose = Group.NodePose * Part.Pose;
                    DetailPiece Piece = new DetailPiece(Group, Group.Detail.GetWorldSize(GroupPose), Group.Detail.GetWorldCenter(GroupPose), LevelsLeftOut);
                    for (int L = Piece.FirstHeldLevel; L < Group.ArrayLevels.Length; L++)
                    {
                        SurfaceLevel Level = Group.ArrayLevels[L];
                        Piece.ArrayLevelStart[L] = ListMergedIndex.Count;
                        if (Level == null)
                        {
                            continue;
                        }

                        for (int M = Level.FirstMaterial; M < Level.FirstMaterial + Level.MaterialCount; M++)
                        {
                            MaterialRange SurfaceMaterial = Part.Mesh.ListMaterials[M];
                            if (!IsMergedMaterial(SurfaceMaterial))
                            {
                                continue;
                            }

                            if (!Merged.ListMergedParts.Contains(Part))
                            {
                                Merged.ListMergedParts.Add(Part);
                            }

                            int Slice = 0;
                            if (SurfaceMaterial.Texture != null)
                            {
                                Slice = SurfaceMaterial.Texture.Slice;
                            }

                            for (int I = SurfaceMaterial.Start; I < SurfaceMaterial.Start + SurfaceMaterial.Count * 3; I++)
                            {
                                int SourceIndex = Part.Mesh.Indices[I];
                                if (ArrayMergedIndex[SourceIndex] < 0)
                                {
                                    VertexPositionColorNormalTexture Source = Part.Mesh.ArraySurface[SourceIndex];
                                    Vector3 Position = Vector3.Transform(Source.Position, Part.Pose);
                                    Vector3 Normal = Vector3.TransformNormal(Source.Normal, NormalPose);
                                    Vector3 Uvw = new Vector3(Source.TextureCoordinate, Slice);
                                    ArrayMergedIndex[SourceIndex] = ListMergedVertex.Count;
                                    ListMergedVertex.Add(new TownMergedVertex(Position, GetMergedColor(SurfaceMaterial, Source.Color, Part.HouseNumber), Normal, Uvw));
                                }

                                ListMergedIndex.Add(ArrayMergedIndex[SourceIndex]);
                            }
                        }

                        Piece.ArrayLevelCount[L] = ListMergedIndex.Count - Piece.ArrayLevelStart[L];
                    }

                    Merged.ListPieces.Add(Piece);
                }
            }

            Merged.ArrayVertices = ListMergedVertex.ToArray();
            Merged.ArrayIndices = ListMergedIndex.ToArray();
            return Merged;
        }

        // Follows the player, once each frame: sends the last merge to the graphics card, finds the structures that need other levels, and starts the
        // next merge. The structures nearest to the eye come first.
        static void UpdateDetailSurfaces()
        {
            if (SentSurface != null)
            {
                SendDetailSurface();
                return;
            }

            if (DetailJob != null)
            {
                if (DetailJob.IsCompleted)
                {
                    TakeDetailSurface();
                }

                return;
            }

            if (ListDetailView.Count == 0)
            {
                return;
            }

            CheckDetailLevels();
            Proxy NearestProxy = null;
            Vector3 NearestShift = Vector3.Zero;
            float NearestDistance = float.MaxValue;
            foreach (KeyValuePair<Structure, Proxy> ProxyEntry in Cache)
            {
                if (ProxyEntry.Value.DetailPending)
                {
                    Vector3 Shift = ChunkOrigin.Near(ProxyEntry.Key.OriginX, ProxyEntry.Key.OriginY);
                    foreach (DetailView PlayerView in ListDetailView)
                    {
                        float Distance = Vector3.DistanceSquared(PlayerView.Eye, Shift);
                        if (Distance < NearestDistance)
                        {
                            NearestDistance = Distance;
                            NearestProxy = ProxyEntry.Value;
                            NearestShift = Shift;
                        }
                    }
                }
            }

            if (NearestProxy != null)
            {
                StartDetailJob(NearestProxy, GetUnusedLevels(NearestProxy.Models, NearestShift, HeldDistanceShare));
            }
        }

        // Goes through a few structures. One that would soon show a level its merge left out is merged again, and so is one that holds levels it is
        // far from showing.
        static void CheckDetailLevels()
        {
            for (int S = 0; S < StructuresCheckedPerFrame; S++)
            {
                if (CheckedStructure >= ListCheckedStructure.Count)
                {
                    ListCheckedStructure.Clear();
                    ListCheckedStructure.AddRange(Cache.Keys);
                    CheckedStructure = 0;
                    return;
                }

                Structure Checked = ListCheckedStructure[CheckedStructure];
                CheckedStructure++;
                if (!Cache.TryGetValue(Checked, out Proxy Held) || Held.DetailVertices == null || Held.DetailPending)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Checked.OriginX, Checked.OriginY);
                if (GetUnusedLevels(Held.Models, Shift, HeldDistanceShare) < Held.LevelsLeftOut
                    || GetUnusedLevels(Held.Models, Shift, DroppedDistanceShare) > Held.LevelsLeftOut)
                {
                    Held.DetailPending = true;
                }
            }
        }

        // How many of the finest levels no group of the models shows, even when a player comes as close as DistanceShare of their distance.
        static int GetUnusedLevels(List<ModelDraw> ListParts, Vector3 Shift, float DistanceShare)
        {
            int UnusedLevels = EveryLevelLeftOut;
            foreach (ModelDraw Part in ListParts)
            {
                if (Part.Road != null || Part.Mesh.ListMaterials == null)
                {
                    continue;
                }

                foreach (SurfaceGroup Group in Part.Mesh.ListGroups)
                {
                    if (Group.Detail == null)
                    {
                        continue;
                    }

                    Matrix GroupPose = Group.NodePose * Part.Pose;
                    Vector3 GroupCenter = Group.Detail.GetWorldCenter(GroupPose) + Shift;
                    float WorldSize = Group.Detail.GetWorldSize(GroupPose);
                    float ScreenHeight = 0f;
                    foreach (DetailView PlayerView in ListDetailView)
                    {
                        float Distance = Math.Max(0.01f, Vector3.Distance(PlayerView.Eye, GroupCenter) * DistanceShare);
                        ScreenHeight = Math.Max(ScreenHeight, WorldSize * PlayerView.Zoom * 0.5f / Distance);
                    }

                    int Level = Group.Detail.LevelAtScreenHeight(ScreenHeight);
                    // A hidden group, or one at its last level, needs none of the others.
                    if (Level >= 0 && Level < Group.ArrayLevels.Length - 1)
                    {
                        UnusedLevels = Math.Min(UnusedLevels, Level);
                    }
                }

                if (UnusedLevels == 0)
                {
                    break;
                }
            }

            return UnusedLevels;
        }

        static void StartDetailJob(Proxy Made, int LevelsLeftOut)
        {
            Made.DetailPending = false;
            DetailJobProxy = Made;
            List<ModelDraw> ListParts = Made.Models;
            DetailJob = Task.Run(() => MergeDetailSurface(ListParts, LevelsLeftOut));
        }

        // Takes a finished merge, unless a newer proxy replaced its own while it ran.
        static void TakeDetailSurface()
        {
            DetailSurface Merged = DetailJob.Result;
            DetailJob = null;
            if (DetailJobProxy.Disposed || Merged.ArrayIndices.Length == 0)
            {
                DetailJobProxy = null;
                return;
            }

            SentSurface = Merged;
            SentVertices = new VertexBuffer(DetailJobProxy.Device, TownMergedVertex.Declaration, Merged.ArrayVertices.Length, BufferUsage.WriteOnly);
            SentVertexCount = 0;
            SendDetailSurface();
        }

        // A large structure goes to the graphics card over several frames, so none of them waits for it.
        static void SendDetailSurface()
        {
            if (DetailJobProxy.Disposed)
            {
                DropSentSurface();
                return;
            }

            int Stride = TownMergedVertex.Declaration.VertexStride;
            int Count = Math.Min(VerticesSentPerFrame, SentSurface.ArrayVertices.Length - SentVertexCount);
            SentVertices.SetData(SentVertexCount * Stride, SentSurface.ArrayVertices, SentVertexCount, Count, Stride);
            SentVertexCount += Count;
            if (SentVertexCount == SentSurface.ArrayVertices.Length)
            {
                PublishDetailSurface();
            }
        }

        static void DropSentSurface()
        {
            if (SentVertices != null)
            {
                SentVertices.Dispose();
                SentVertices = null;
            }

            SentSurface = null;
            DetailJobProxy = null;
        }

        // Gives the merge that is now on the graphics card to its proxy, in place of the one it had.
        static void PublishDetailSurface()
        {
            DetailSurface Merged = SentSurface;
            Proxy Made = DetailJobProxy;
            Made.DisposeDetail();
            Made.DetailVertices = SentVertices;
            SentSurface = null;
            SentVertices = null;
            DetailJobProxy = null;
            foreach (ModelDraw MergedPart in Merged.ListMergedParts)
            {
                MergedPart.DetailMerged = true;
            }

            Made.LevelsLeftOut = Merged.LevelsLeftOut;
            Made.ListDetailPieces.Clear();
            Made.ListDetailPieces.AddRange(Merged.ListPieces);
            Made.ArrayDetailIndices = Merged.ArrayIndices;
            Made.DetailIndices = new DynamicIndexBuffer(Made.Device, IndexElementSize.ThirtyTwoBits, Merged.ArrayIndices.Length, BufferUsage.WriteOnly);
            List<int> ListSimplestIndex = new List<int>();
            foreach (DetailPiece Piece in Merged.ListPieces)
            {
                int SimplestLevel = Piece.ArrayLevelStart.Length - 1;
                ListSimplestIndex.AddRange(new ArraySegment<int>(Merged.ArrayIndices, Piece.ArrayLevelStart[SimplestLevel], Piece.ArrayLevelCount[SimplestLevel]));
            }

            // A buffer cannot be empty, even when no group has anything left at its last level.
            Made.SimplestIndices = new IndexBuffer(Made.Device, IndexElementSize.ThirtyTwoBits, Math.Max(1, ListSimplestIndex.Count), BufferUsage.WriteOnly);
            Made.SimplestIndices.SetData(ListSimplestIndex.ToArray());
            Made.SimplestTriangles = ListSimplestIndex.Count / 3;
            CollectDrawnGroups(Made);
        }

        // The models draw their own levels again until the next merge.
        static void DropDetailSurface(Proxy Held)
        {
            Held.DisposeDetail();
            Held.ListDetailPieces.Clear();
            Held.DetailTriangles = 0;
            Held.SimplestTriangles = 0;
            Held.DetailPending = true;
            foreach (ModelDraw Part in Held.Models)
            {
                Part.DetailMerged = false;
            }

            CollectDrawnGroups(Held);
        }

        // Picks the level each detail group shows at this view, as its own draws would, and copies those levels into DetailIndices when
        // one has changed. Only the main view picks them once they are set: the reflection and the shadows see the structure from
        // elsewhere, and picking again for them would copy the levels back and forth every frame. Returns false when the main view shows a level
        // the merge left out: the models then draw themselves.
        static bool ShowDetailLevels(Proxy Mesh, Matrix World, Matrix View, Matrix Projection)
        {
            if (!ChoosingLevels && Mesh.ListDetailPieces[0].ShownLevel != -2)
            {
                return true;
            }

            bool Changed = false;
            foreach (DetailPiece Piece in Mesh.ListDetailPieces)
            {
                int Level = Piece.Group.Detail.Level(Piece.WorldSize, Piece.Center + World.Translation, View, Projection);
                if (Level >= 0 && Level < Piece.FirstHeldLevel)
                {
                    if (ChoosingLevels)
                    {
                        DropDetailSurface(Mesh);
                        return false;
                    }

                    Level = Piece.FirstHeldLevel;
                }

                if (Level != Piece.ShownLevel)
                {
                    Piece.ShownLevel = Level;
                    Changed = true;
                }
            }

            if (!Changed)
            {
                return true;
            }

            if (ArrayShownIndices.Length < Mesh.ArrayDetailIndices.Length)
            {
                ArrayShownIndices = new int[Mesh.ArrayDetailIndices.Length];
            }

            int Count = 0;
            foreach (DetailPiece Piece in Mesh.ListDetailPieces)
            {
                if (Piece.ShownLevel < 0)
                {
                    continue;
                }

                int LevelCount = Piece.ArrayLevelCount[Piece.ShownLevel];
                Array.Copy(Mesh.ArrayDetailIndices, Piece.ArrayLevelStart[Piece.ShownLevel], ArrayShownIndices, Count, LevelCount);
                Count += LevelCount;
            }

            Mesh.DetailTriangles = Count / 3;
            if (Count > 0)
            {
                Mesh.DetailIndices.SetData(ArrayShownIndices, 0, Count, SetDataOptions.Discard);
            }

            return true;
        }

        // Draws one of the proxy's merged meshes, placed by World, with every texture read from the towns' texture array.
        static void DrawMergedSurface(GraphicsDevice Device, VertexBuffer Vertices, IndexBuffer Indices, int Triangles, Matrix World)
        {
            Effect.CurrentTechnique = Effect.Techniques["TownMerged"];
            SetSurfacePose(World);
            Effect.Parameters["Tint"].SetValue(Vector3.One);
            Effect.Parameters["AlbedoArray"].SetValue(AlbedoArray.Upload(Device, ListSliceTexture));
            Device.BlendState = BlendState.Opaque;
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            Effect.CurrentTechnique.Passes[0].Apply();
            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Triangles);
        }

        static void DrawBuffer(GraphicsDevice Device, Effect Shader, VertexBuffer Vertices)
        {
            if (Vertices == null)
            {
                return;
            }
        
            Device.SetVertexBuffer(Vertices);
            foreach (EffectPass Pass in Shader.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawPrimitives(PrimitiveType.TriangleList, 0, Vertices.VertexCount / 3);
            }
        }

        // What shows of a structure from afar and casts its shadow: its walls and floors, a dungeon's entrance, which is as large as
        // a building although it is a piece of furniture, and its street lamps. The rest of the furniture is indoors.
        static List<BuildingItem> GetSeenPieces(List<BuildingItem> ListBuilding, List<FurnitureItem> ListFurniture)
        {
            List<BuildingItem> ListSeenPiece = new List<BuildingItem>(ListBuilding);
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (Furnishing.Interaction == "Dungeon Gate" || IsStreetLamp(Furnishing))
                {
                    ListSeenPiece.Add(CreateStandIn(Furnishing));
                }
            }

            return ListSeenPiece;
        }

        // A lamp that only burns at night stands outdoors.
        internal static bool IsStreetLamp(FurnitureItem Furnishing)
        {
            return Furnishing.LightSchedule == FurnitureItem.LampSchedules.Night && !string.IsNullOrEmpty(Furnishing.Model) && LampGlow.IsLamp(Furnishing);
        }

        static List<FurnitureItem> GetStreetLamps(List<FurnitureItem> ListFurniture)
        {
            List<FurnitureItem> ListStreetLamp = new List<FurnitureItem>();
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (IsStreetLamp(Furnishing))
                {
                    ListStreetLamp.Add(Furnishing);
                }
            }

            return ListStreetLamp;
        }

        // The street lamps of every building, loaded or not, with where the building stands.
        internal static void CopyStreetLamps(List<PieceGroup> ListGroup)
        {
            foreach (KeyValuePair<Structure, Proxy> HeldEntry in Cache)
            {
                if (HeldEntry.Value.ListStreetLamp.Count > 0 && HeldEntry.Key.Alive)
                {
                    ListGroup.Add(new PieceGroup(HeldEntry.Value.ListStreetLamp, null, ChunkOrigin.Near(HeldEntry.Key.OriginX, HeldEntry.Key.OriginY)));
                }
            }
        }

        // A building piece that looks like the furniture, for the proxy alone.
        static BuildingItem CreateStandIn(FurnitureItem Furnishing)
        {
            BuildingItem StandIn = new BuildingItem();
            StandIn.Kind = BuildingKind.Wall;
            StandIn.Body = Furnishing.VisibleBody();
            StandIn.Swatch = Furnishing.Swatch;
            StandIn.Model = Furnishing.Model;
            StandIn.ModelMeters = Furnishing.ModelMeters;
            StandIn.ModelShift = Furnishing.ModelShift;
            return StandIn;
        }

        // Whether models a proxy waits for are read. While a world opens, nobody sees it, so it is built again only once they all are.
        static bool HasNewModel(List<string> ListAwaiting)
        {
            int ReadCount = 0;
            foreach (string AwaitedPath in ListAwaiting)
            {
                if (Models.ContainsKey(AwaitedPath))
                {
                    ReadCount++;
                }
            }

            if (LargestDiskBuilds == OpeningDiskBuilds)
            {
                return ReadCount > 0 && ReadCount == ListAwaiting.Count;
            }

            return ReadCount > 0;
        }

        static Proxy Get(GraphicsDevice Device, Structure House)
        {
            if (House == null || !House.Alive || Broken.Contains(House))
            {
                return null;
            }
        
            if (Cache.TryGetValue(House, out Proxy Held) && Held.Revision == House.Revision && Held.Device == Device)
            {
                bool Changed = Held.Routes != RoadRibbon.Routes;
                if (Held.ModelRevision != ModelRevision)
                {
                    Changed |= HasNewModel(Held.Awaiting);
                }

                Held.ModelRevision = ModelRevision;
                if (!Changed)
                {
                    return Held;
                }
            }
        
            bool ReadDisk = !House.PiecesLoaded && (Held == null || Held.Revision != House.Revision);
            if (ReadDisk && DiskBuilds >= LargestDiskBuilds)
            {
                return Held;
            }
        
            try
            {
                IList<BuildingItem> ListBuildings = GetSeenPieces(House.Buildings, House.Furniture);
                List<FurnitureItem> ListStreetLamp = GetStreetLamps(House.Furniture);
                if (ReadDisk)
                {
                    DiskBuilds++;
                    StructureFile.ReadProxyPieces(WorldStream.Slot, House.Id, out List<BuildingItem> ListSavedBuilding, out List<FurnitureItem> ListSavedFurniture);
                    ListBuildings = GetSeenPieces(ListSavedBuilding, ListSavedFurniture);
                    ListStreetLamp = GetStreetLamps(ListSavedFurniture);
                }
                else if (!House.PiecesLoaded)
                {
                    ListBuildings = Held.Buildings;
                    ListStreetLamp = Held.ListStreetLamp;
                }
        
                List<VertexPositionColorNormalTexture> ListPoints = new List<VertexPositionColorNormalTexture>();
                List<string> ListAwaiting = new List<string>();
                List<ModelDraw> ListDraws = new List<ModelDraw>();
                foreach (BuildingItem BuildingPiece in ListBuildings)
                {
                    if (BuildingPiece == null)
                    {
                        continue;
                    }

                    // The road ribbon already draws the town roads far away, so their tiles would only zigzag over it.
                    if (RoadTile.IsStrip(BuildingPiece) && RoadRibbon.IsOnRoute(House.Origin + new Vector2(BuildingPiece.Position.X, BuildingPiece.Position.Y)))
                    {
                        continue;
                    }
        
                    Vector3 Tint;
                    if (BuildingPiece.Swatch.LengthSquared() > 0.01f)
                    {
                        Tint = BuildingPiece.Swatch;
                    }
                    else
 if (BuildingPiece.Kind == BuildingKind.Floor)
                        {
                            Tint = new Vector3(0.44f, 0.32f, 0.22f);
                        }
                        else
                        {
                            Tint = new Vector3(0.56f, 0.53f, 0.46f);
                        }
                    if (Model(Device, BuildingPiece, Tint, out ModelDraw Draw))
                    {
                        Draw.HouseNumber = WindowPanes.GetHouseNumber(House, BuildingPiece);
                        ListDraws.Add(Draw);
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(BuildingPiece.Model))
                        {
                            Box(ListPoints, BuildingPiece.Reach(), Tint);
                        }
                        if (!string.IsNullOrEmpty(BuildingPiece.Model) && RequestedModels.Contains(BuildingPiece.Model) && !Models.ContainsKey(BuildingPiece.Model))
                        {
                            ListAwaiting.Add(BuildingPiece.Model);
                        }
                    }
                }
        
                Proxy Made = new Proxy
                { Revision = House.Revision, ModelRevision = ModelRevision, Routes = RoadRibbon.Routes, Buildings = ListBuildings, ListStreetLamp = ListStreetLamp, Device = Device };
                Made.Awaiting.AddRange(ListAwaiting);
                if (ListPoints.Count > 0 || ListDraws.Count > 0)
                {
                    Made.Models.AddRange(ListDraws);
                    Vector3 Min = new Vector3(float.MaxValue), Max = new Vector3(float.MinValue);
                    foreach (VertexPositionColorNormalTexture Point in ListPoints)
                    {
                        Min = Vector3.Min(Min, Point.Position);
                        Max = Vector3.Max(Max, Point.Position);
                    }
        
                    foreach (ModelDraw ModelToDraw in ListDraws)
                    {
                        foreach (Vector3 Corner in ModelToDraw.Mesh.Bounds.GetCorners())
                        {
                            Vector3 Position = Vector3.Transform(Corner, ModelToDraw.Pose);
                            Min = Vector3.Min(Min, Position);
                            Max = Vector3.Max(Max, Position);
                        }
                    }
        
                    Made.Bounds = new BoundingBox(Min, Max);
                    if (ListPoints.Count > 0)
                    {
                        Made.Vertices = new VertexBuffer(Device, VertexPositionColorNormalTexture.VertexDeclaration, ListPoints.Count, BufferUsage.WriteOnly);
                        Made.Vertices.SetData(ListPoints.ToArray());
                    }

                    // Each model published while the town loads rebuilds the proxy, so the merge waits for the last one.
                    if (ListAwaiting.Count == 0)
                    {
                        BuildMergedSurface(Device, Made);
                        Made.DetailPending = true;
                    }
                }
        
                if (Held != null)
                {
                    Held.Dispose();
                }
                Cache[House] = Made;
                return Made;
            }
            catch (Exception Ex)
            {
                Broken.Add(House);
                Trace.TraceError("Life Sim structure proxy " + House.Id + ": " + Ex);
                PictureOptions.RenderDiagnostic = "Could not build distant structure " + House.Id + ".";
                return null;
            }
        }

        static void PublishModels()
        {
            for (int R = ListModelRead.Count - 1; R >= 0; R--)
            {
                ModelRead FinishedRead = ListModelRead[R];
                if (!FinishedRead.Reading.IsCompleted)
                {
                    continue;
                }

                if (FinishedRead.Reading.IsCompletedSuccessfully)
                {
                    Models[FinishedRead.ModelPath] = FinishedRead.Reading.Result;
                    AddSliceTextures(FinishedRead.Reading.Result);
                }
                else
                {
                    Models[FinishedRead.ModelPath] = null;
                    Trace.TraceError("Distant mesh import " + FinishedRead.ModelPath + ": " + FinishedRead.Reading.Exception);
                }

                ListModelRead.RemoveAt(R);
                ModelRevision++;
            }
        }

        // Reads the nearest model asked for, once the one before it is read.
        static void StartNearestRead()
        {
            if (ListModelRead.Count > 0 || DicModelDistances.Count == 0)
            {
                return;
            }

            string NearestPath = null;
            float Nearest = float.MaxValue;
            foreach (KeyValuePair<string, float> PendingModel in DicModelDistances)
            {
                if (NearestPath == null || PendingModel.Value < Nearest)
                {
                    Nearest = PendingModel.Value;
                    NearestPath = PendingModel.Key;
                }
            }

            DicModelDistances.Remove(NearestPath);
            ListModelRead.Add(new ModelRead(NearestPath, StartRead(NearestPath, TaskScheduler.Default)));
        }

        // Nobody plays while a world opens, so every model asked for is read, as many at once as the scheduler lets through.
        static void StartEveryRead()
        {
            foreach (string PendingPath in DicModelDistances.Keys)
            {
                ListModelRead.Add(new ModelRead(PendingPath, StartRead(PendingPath, OpeningScheduler)));
            }

            DicModelDistances.Clear();
        }

        static Task<ModelMesh> StartRead(string PathName, TaskScheduler Scheduler)
        {
            Dictionary<string, TownTexture> DicWorldTextures = DicTextures;
            return Task.Factory.StartNew(() => ReadModel(PathName, DicWorldTextures), CancellationToken.None, TaskCreationOptions.None, Scheduler);
        }

        static ModelMesh ReadModel(string PathName, Dictionary<string, TownTexture> DicWorldTextures)
        {
            List<Vector3> ListPoints = new List<Vector3>();
            List<int> ListIndices = new List<int>();
            if (PathName.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
            {
                return ReadGltfMesh(PathName, DicWorldTextures);
            }
            else
            {
                FbxModel.ReadStaticTriangles(PathName, ListPoints, ListIndices);
            }
            if (ListIndices.Count == 0)
            {
                return null;
            }
            Vector3[] ArrayPositions = ListPoints.ToArray();
            int[] ArrayReduced = MeshSimplification.Simplify(ArrayPositions, ListIndices.ToArray(), 16);
            return new ModelMesh
            { Points = ArrayPositions, Indices = ArrayReduced, Bounds = BoundingBox.CreateFromPoints(ArrayPositions) };
        }

        static ModelMesh ReadGltfMesh(string PathName, Dictionary<string, TownTexture> DicWorldTextures)
        {
            SharpGLTF.Schema2.ModelRoot Root = SharpGLTF.Schema2.ModelRoot.Load(PathName);
            WindowPanes.NumberPanes(Root);
            List<VertexPositionColorNormalTexture> ListSurface = new List<VertexPositionColorNormalTexture>();
            List<int> ListIndices = new List<int>();
            List<MaterialRange> ListMaterials = new List<MaterialRange>();
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            Dictionary<int, GltfAuthoredLod> DicDetails = new Dictionary<int, GltfAuthoredLod>();
            GltfAuthoredLod.Read(PathName, Root, Root.DefaultScene, DicDetails);
            Dictionary<int, GltfUvAnimation> DicFlowByMaterial = new Dictionary<int, GltfUvAnimation>();
            if (Root.LogicalAnimations.Count > 0)
            {
                foreach (GltfMaterialAnimation MaterialAnimation in new GltfSceneData(Root).ListMaterialAnimation)
                {
                    if (MaterialAnimation.UvSampler != null)
                    {
                        DicFlowByMaterial[MaterialAnimation.MaterialIndex] = MaterialAnimation.CreateUvAnimation();
                    }
                }
            }

            List<SurfaceGroup> ListGroups = new List<SurfaceGroup>();
            // The surfaces without detail levels are always drawn whole, so they are gathered here and drawn once per material.
            List<int> ListFixedIndices = new List<int>();
            List<MaterialRange> ListFixedMaterials = new List<MaterialRange>();
            foreach (SharpGLTF.Schema2.Node BaseNode in SharpGLTF.Schema2.Node.Flatten(Root.DefaultScene))
            {
                if (BaseNode.Mesh == null)
                {
                    continue;
                }
                DicDetails.TryGetValue(BaseNode.LogicalIndex, out GltfAuthoredLod Detail);
                if (Math.Abs(BaseNode.LocalMatrix.GetDeterminant()) < 1e-15f)
                {
                    Detail = null;
                }
                SharpGLTF.Schema2.AnimationChannel TurningChannel = TurningSurface.GetChannel(Root, BaseNode);
                if (Detail == null && TurningChannel != null)
                {
                    ListGroups.Add(ReadTurningGroup(BaseNode, TurningChannel, DicWorldTextures, DicFlowByMaterial, ListSurface, ListIndices, ListMaterials,
                        ref Minimum, ref Maximum));
                    continue;
                }
                if (Detail == null)
                {
                    AppendGltfNode(BaseNode, BaseNode.WorldMatrix, DicWorldTextures, DicFlowByMaterial, ListSurface, ListFixedIndices, ListFixedMaterials, true, ref Minimum, ref Maximum);
                    continue;
                }

                SurfaceGroup Group = new SurfaceGroup(Detail, BaseNode.WorldMatrix, null);
                ListGroups.Add(Group);
                for (int L = 0; L < Group.ArrayLevels.Length; L++)
                {
                    SharpGLTF.Schema2.Node MeshNode = BaseNode;
                    System.Numerics.Matrix4x4 Transform = BaseNode.WorldMatrix;
                    if (L > 0)
                    {
                        MeshNode = Root.LogicalNodes[Detail.Nodes[L]];
                        Transform = MeshNode.LocalMatrix;
                        if (BaseNode.VisualParent != null)
                        {
                            Transform *= BaseNode.VisualParent.WorldMatrix;
                        }
                    }
                    SurfaceLevel Level = new SurfaceLevel { FirstIndex = ListIndices.Count, FirstMaterial = ListMaterials.Count };
                    AppendGltfNode(MeshNode, Transform, DicWorldTextures, DicFlowByMaterial, ListSurface, ListIndices, ListMaterials, L == 0, ref Minimum, ref Maximum);
                    Level.MaterialCount = ListMaterials.Count - Level.FirstMaterial;
                    Level.Triangles = (ListIndices.Count - Level.FirstIndex) / 3;
                    Group.ArrayLevels[L] = Level;
                }
            }

            List<MaterialRange> ListFlowingMaterials = TakeFlowingMaterials(ListFixedMaterials);
            if (ListFixedMaterials.Count > 0)
            {
                SurfaceGroup FixedGroup = new SurfaceGroup(null, Matrix.Identity, null);
                FixedGroup.ArrayLevels[0] = AppendMergedMaterials(ListFixedIndices, ListFixedMaterials, ListIndices, ListMaterials);
                ListGroups.Add(FixedGroup);
            }

            // Their indices come last, outside every detail level.
            foreach (MaterialRange FlowingMaterial in ListFlowingMaterials)
            {
                int FirstIndex = ListIndices.Count;
                ListIndices.AddRange(ListFixedIndices.GetRange(FlowingMaterial.Start, FlowingMaterial.Count * 3));
                FlowingMaterial.Start = FirstIndex;
            }

            return new ModelMesh { ArraySurface = ListSurface.ToArray(), Indices = ListIndices.ToArray(), ListMaterials = ListMaterials, ListFlowingMaterials = ListFlowingMaterials, ListGroups = ListGroups,
                Bounds = new BoundingBox(Minimum, Maximum) };
        }

        // Reads the mesh of a turning node as a group of its own. The bounds hold it whichever way it has turned.
        static SurfaceGroup ReadTurningGroup(SharpGLTF.Schema2.Node TurningNode, SharpGLTF.Schema2.AnimationChannel TurningChannel,
            Dictionary<string, TownTexture> DicWorldTextures, Dictionary<int, GltfUvAnimation> DicFlowByMaterial,
            List<VertexPositionColorNormalTexture> ListSurface, List<int> ListIndices, List<MaterialRange> ListMaterials, ref Vector3 Minimum, ref Vector3 Maximum)
        {
            double Duration = TurningChannel.LogicalParent.Duration;
            SurfaceGroup Group = new SurfaceGroup(null, TurningNode.WorldMatrix, new TurningSurface(TurningNode, TurningChannel, Duration));
            SurfaceLevel Level = new SurfaceLevel { FirstIndex = ListIndices.Count, FirstMaterial = ListMaterials.Count };
            int FirstPoint = ListSurface.Count;
            AppendGltfNode(TurningNode, TurningNode.WorldMatrix, DicWorldTextures, DicFlowByMaterial, ListSurface, ListIndices, ListMaterials, true, ref Minimum, ref Maximum);
            Level.MaterialCount = ListMaterials.Count - Level.FirstMaterial;
            Level.Triangles = (ListIndices.Count - Level.FirstIndex) / 3;
            Group.ArrayLevels[0] = Level;

            Vector3 Pivot = TurningNode.WorldMatrix.Translation;
            float Reach = 0f;
            for (int P = FirstPoint; P < ListSurface.Count; P++)
            {
                Reach = Math.Max(Reach, Vector3.Distance(ListSurface[P].Position, Pivot));
            }

            Minimum = Vector3.Min(Minimum, Pivot - new Vector3(Reach));
            Maximum = Vector3.Max(Maximum, Pivot + new Vector3(Reach));
            return Group;
        }

        // Removes the surfaces with a moving texture from the list and returns them.
        static List<MaterialRange> TakeFlowingMaterials(List<MaterialRange> ListSourceMaterials)
        {
            List<MaterialRange> ListFlowingMaterials = new List<MaterialRange>();
            for (int M = ListSourceMaterials.Count - 1; M >= 0; M--)
            {
                if (ListSourceMaterials[M].Flow != null && ListSourceMaterials[M].Texture != null)
                {
                    ListFlowingMaterials.Insert(0, ListSourceMaterials[M]);
                    ListSourceMaterials.RemoveAt(M);
                }
            }

            return ListFlowingMaterials;
        }

        // Appends the source ranges to ListIndices with one range per texture and alpha mode, and returns the level that holds them.
        static SurfaceLevel AppendMergedMaterials(List<int> ListSourceIndices, List<MaterialRange> ListSourceMaterials, List<int> ListIndices, List<MaterialRange> ListMaterials)
        {
            SurfaceLevel Level = new SurfaceLevel { FirstIndex = ListIndices.Count, FirstMaterial = ListMaterials.Count };
            bool[] ArrayAppended = new bool[ListSourceMaterials.Count];
            for (int M = 0; M < ListSourceMaterials.Count; M++)
            {
                if (ArrayAppended[M])
                {
                    continue;
                }

                MaterialRange FirstMaterial = ListSourceMaterials[M];
                MaterialRange MergedMaterial = new MaterialRange { Start = ListIndices.Count, Texture = FirstMaterial.Texture, AlphaCut = FirstMaterial.AlphaCut, Blend = FirstMaterial.Blend, LiesOnGround = FirstMaterial.LiesOnGround, IsWindow = FirstMaterial.IsWindow };
                for (int R = M; R < ListSourceMaterials.Count; R++)
                {
                    MaterialRange SourceMaterial = ListSourceMaterials[R];
                    if (ArrayAppended[R] || SourceMaterial.Texture != FirstMaterial.Texture || SourceMaterial.AlphaCut != FirstMaterial.AlphaCut || SourceMaterial.Blend != FirstMaterial.Blend
                        || SourceMaterial.LiesOnGround != FirstMaterial.LiesOnGround || SourceMaterial.IsWindow != FirstMaterial.IsWindow)
                    {
                        continue;
                    }

                    ListIndices.AddRange(ListSourceIndices.GetRange(SourceMaterial.Start, SourceMaterial.Count * 3));
                    ArrayAppended[R] = true;
                }

                MergedMaterial.Count = (ListIndices.Count - MergedMaterial.Start) / 3;
                ListMaterials.Add(MergedMaterial);
            }

            Level.MaterialCount = ListMaterials.Count - Level.FirstMaterial;
            Level.Triangles = (ListIndices.Count - Level.FirstIndex) / 3;
            return Level;
        }

        static void AppendGltfNode(SharpGLTF.Schema2.Node MeshNode, System.Numerics.Matrix4x4 Transform, Dictionary<string, TownTexture> DicWorldTextures,
            Dictionary<int, GltfUvAnimation> DicFlowByMaterial, List<VertexPositionColorNormalTexture> ListSurface, List<int> ListIndices, List<MaterialRange> ListMaterials, bool IncludeBounds, ref Vector3 Minimum, ref Vector3 Maximum)
        {
            bool Invertible = System.Numerics.Matrix4x4.Invert(Transform, out System.Numerics.Matrix4x4 Inverse);
            System.Numerics.Matrix4x4 NormalTransform = System.Numerics.Matrix4x4.Transpose(Inverse);
            foreach (SharpGLTF.Schema2.MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
            {
                GltfMaterialData Material = new GltfMaterialData(Primitive.Material);
                MaterialRange Range = new MaterialRange { Start = ListIndices.Count };
                if (Material.Alpha == SharpGLTF.Schema2.AlphaMode.MASK)
                {
                    Range.AlphaCut = Convert.ToInt32(255f * Material.AlphaCutoff);
                }
                else if (Material.Alpha == SharpGLTF.Schema2.AlphaMode.BLEND)
                {
                    Range.Blend = true;
                    Range.AlphaCut = 1;
                }
                if (Primitive.Material != null)
                {
                    Range.LiesOnGround = Primitive.Material.Name != null && Primitive.Material.Name.EndsWith(GroundPictureName, StringComparison.Ordinal);
                    DicFlowByMaterial.TryGetValue(Primitive.Material.LogicalIndex, out Range.Flow);
                }
                if (Material.Texture != null && Material.Texture.PrimaryImage != null)
                {
                    Range.Texture = TownTexture.GetTexture(DicWorldTextures, Material.Texture.PrimaryImage.Content.Content);
                }
                GltfMeshData Geometry = new GltfMeshData(Primitive);
                Range.IsWindow = WindowPanes.HasNumbers(Material, Geometry.HasTransparentColor);
                IList<System.Numerics.Vector2> ListUvs = Geometry.GetTextureCoordinates(Material.TextureCoordinate);
                VertexPositionColorNormalTexture[] ArrayVertices = new VertexPositionColorNormalTexture[Geometry.Positions.Count];
                Color BaseColor = new Color(Material.Color.X, Material.Color.Y, Material.Color.Z, Material.Color.W);
                for (int V = 0; V < ArrayVertices.Length; V++)
                {
                    System.Numerics.Vector3 Point = System.Numerics.Vector3.Transform(Geometry.Positions[V], Transform);
                    Vector3 Position = new Vector3(Point.X, Point.Y, Point.Z);
                    Vector2 Uv = Vector2.Zero;
                    if (ListUvs != null)
                    {
                        Uv = GltfTextureCoordinates.Transform(new Vector2(ListUvs[V].X, ListUvs[V].Y), Material.UvScale, Material.UvRotation, Material.UvOffset);
                    }
                    Vector3 Normal = Vector3.Zero;
                    if (Invertible && Geometry.Normals != null)
                    {
                        System.Numerics.Vector3 Direction = System.Numerics.Vector3.TransformNormal(Geometry.Normals[V], NormalTransform);
                        Normal = new Vector3(Direction.X, Direction.Y, Direction.Z);
                    }
                    Color Tint = BaseColor;
                    if (Geometry.Colors != null)
                    {
                        System.Numerics.Vector4 VertexColor = Geometry.Colors[V];
                        Tint = new Color(Material.Color.X * VertexColor.X, Material.Color.Y * VertexColor.Y, Material.Color.Z * VertexColor.Z, Material.Color.W * VertexColor.W);
                    }
                    ArrayVertices[V] = new VertexPositionColorNormalTexture(Position, Tint, Normal, Uv);
                    if (IncludeBounds)
                    {
                        Minimum = Vector3.Min(Minimum, Position);
                        Maximum = Vector3.Max(Maximum, Position);
                    }
                }
                int FirstVertex = ListSurface.Count;
                if (Invertible && Geometry.Normals != null)
                {
                    ListSurface.AddRange(ArrayVertices);
                    foreach (int VertexIndex in Geometry.ListVertexIndex)
                    {
                        ListIndices.Add(FirstVertex + VertexIndex);
                    }
                }
                else
                {
                    bool Mirrored = Transform.GetDeterminant() < 0f;
                    for (int T = 0; T < Geometry.ListVertexIndex.Count; T += 3)
                    {
                        VertexPositionColorNormalTexture A = ArrayVertices[Geometry.ListVertexIndex[T]];
                        VertexPositionColorNormalTexture B = ArrayVertices[Geometry.ListVertexIndex[T + 1]];
                        VertexPositionColorNormalTexture C = ArrayVertices[Geometry.ListVertexIndex[T + 2]];
                        Vector3 Normal = Vector3.Cross(B.Position - A.Position, C.Position - A.Position);
                        if (Mirrored)
                        {
                            Normal = -Normal;
                        }
                        A.Normal = Normal;
                        B.Normal = Normal;
                        C.Normal = Normal;
                        ListIndices.Add(ListSurface.Count);
                        ListSurface.Add(A);
                        ListIndices.Add(ListSurface.Count);
                        ListSurface.Add(B);
                        ListIndices.Add(ListSurface.Count);
                        ListSurface.Add(C);
                    }
                }
                Range.Count = (ListIndices.Count - Range.Start) / 3;
                if (Range.Count > 0)
                {
                    ListMaterials.Add(Range);
                }
            }
        }

        static bool Model(GraphicsDevice Device, BuildingItem Piece, Vector3 Tint, out ModelDraw Draw)
        {
            Draw = null;
            if (string.IsNullOrEmpty(Piece.Model) || Piece.ModelMeters <= 0f)
            {
                return false;
            }
        
            if (!Models.TryGetValue(Piece.Model, out ModelMesh Mesh))
            {
                if (RequestedModels.Add(Piece.Model))
                {
                    if (File.Exists(Piece.Model))
                    {
                        DicModelDistances.Add(Piece.Model, float.MaxValue);
                    }
                    else
                    {
                        Models[Piece.Model] = null;
                    }
                }
        
                return false;
            }
        
            if (Mesh == null || Mesh.Indices.Length == 0)
            {
                return false;
            }
        
            BoxVolume Box = Piece.Body;
            Vector3 Scale = new Vector3(Box.Height / Piece.ModelMeters);
            if (Piece.Model.IndexOf("Path_Straight", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float ScaleAdjustment;

                if (Box.Height > 12f)
                {
                    ScaleAdjustment = Box.Height;
                }
                else
                {
                    ScaleAdjustment = 48f;
                }

                Scale = new Vector3(36f / 0.50f, 28f, (ScaleAdjustment) / 0.98f);
            }
            else if (Piece.Model.IndexOf("Medieval Village Pack", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float ScaleAdjustment2;

                if (Piece.Model.IndexOf("Props", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ScaleAdjustment2 = 2.5f;
                }
                else
                {
                    ScaleAdjustment2 = 5f;
                }

                Scale *= ScaleAdjustment2;
            }
        
            Matrix Pose = Matrix.CreateTranslation(Piece.ModelShift) * Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Scale) * Matrix.CreateRotationY(
                -Box.Angle) * Matrix.CreateTranslation(Box.Position.X, Box.Position.Z, Box.Position.Y);
            bool Gltf = Piece.Model.EndsWith(".glb", StringComparison.OrdinalIgnoreCase);
            if (Gltf)
            {
                Pose = PlacedBoxDraw.ModelPose(Piece.Model, Piece.ModelMeters, Piece.ModelShift, Box, Vector3.Zero, Piece.Kind == BuildingKind.OverheadBeam);
                if (Mesh.Vertices == null || Mesh.Vertices.IsDisposed || Mesh.Vertices.GraphicsDevice != Device)
                {
                    if (Mesh.Vertices != null)
                    {
                        Mesh.Vertices.Dispose();
                    }
                    Mesh.Vertices = new VertexBuffer(Device, VertexPositionColorNormalTexture.VertexDeclaration, Mesh.ArraySurface.Length, BufferUsage.WriteOnly);
                    Mesh.Vertices.SetData(Mesh.ArraySurface);
                    if (Mesh.SurfaceIndices != null)
                    {
                        Mesh.SurfaceIndices.Dispose();
                    }
                    Mesh.SurfaceIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, Mesh.Indices.Length, BufferUsage.WriteOnly);
                    Mesh.SurfaceIndices.SetData(Mesh.Indices);
                }
                Draw = new ModelDraw { Mesh = Mesh, Pose = Pose, Tint = Tint };
                Draw.ListDrawnGroups.AddRange(Mesh.ListGroups);
                if (RoadTile.IsTile(Piece))
                {
                    Draw.Road = Piece;
                    Vector3 Feet = new Vector3(Piece.Position.X, Piece.Position.Z, Piece.Position.Y);
                    Draw.Pose = RoadTile.Pose(Piece, Feet, 0f, 0f);
                }
                return true;
            }
            if (Mesh.Vertices == null || Mesh.Vertices.IsDisposed || Mesh.Vertices.GraphicsDevice != Device)
            {
                if (Mesh.Vertices != null)
                {
                    Mesh.Vertices.Dispose();
                }
                VertexPositionColorNormalTexture[] ArrayPoints = new VertexPositionColorNormalTexture[Mesh.Indices.Length];
                for (int I = 0; I < Mesh.Indices.Length; I += 3)
                {
                    Vector3 A = Mesh.Points[Mesh.Indices[I]], B = Mesh.Points[Mesh.Indices[I + 1]], C = Mesh.Points[Mesh.Indices[I + 2]];
                    Vector3 Normal = Vector3.Cross(B - A, C - A);
                    ArrayPoints[I] = new VertexPositionColorNormalTexture(A, Color.White, Normal, Vector2.Zero);
                    ArrayPoints[I + 1] = new VertexPositionColorNormalTexture(B, Color.White, Normal, Vector2.Zero);
                    ArrayPoints[I + 2] = new VertexPositionColorNormalTexture(C, Color.White, Normal, Vector2.Zero);
                }
        
                Mesh.Vertices = new VertexBuffer(Device, VertexPositionColorNormalTexture.VertexDeclaration, ArrayPoints.Length, BufferUsage.WriteOnly);
                Mesh.Vertices.SetData(ArrayPoints);
            }
        
            Draw = new ModelDraw
            { Mesh = Mesh, Pose = Pose, Tint = Tint };
            return true;
        }

        static void Box(List<VertexPositionColorNormalTexture> Points, BoxVolume Box, Vector3 Tint)
        {
            if (Box.Width <= 0f || Box.Length <= 0f || Box.Height <= 0f)
            {
                return;
            }
        
            Matrix Pose = Matrix.CreateScale(Box.Width, Box.Height, Box.Length) * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Box.Position.X, Box.Position.Z + Box.Height * 0.5f,
                Box.Position.Y);
            Vector3[] ArrayCorners =
            {
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,-0.5f),
                new Vector3(0.5f,-0.5f,0.5f), new Vector3(-0.5f,-0.5f,0.5f),
                new Vector3(-0.5f,0.5f,-0.5f), new Vector3(0.5f,0.5f,-0.5f),
                new Vector3(0.5f,0.5f,0.5f), new Vector3(-0.5f,0.5f,0.5f) };
            int[] ArrayFaces =
            { 4,5,6,4,6,7, 0,1,5,0,5,4, 1,2,6,1,6,5, 2,3,7,2,7,6, 3,0,4,3,4,7 };
            Color SurfaceColor = new Color(Tint);
            for (int F = 0; F < ArrayFaces.Length; F += 3)
            {
                Vector3 A = Vector3.Transform(ArrayCorners[ArrayFaces[F]], Pose);
                Vector3 B = Vector3.Transform(ArrayCorners[ArrayFaces[F + 1]], Pose);
                Vector3 C = Vector3.Transform(ArrayCorners[ArrayFaces[F + 2]], Pose);
                Vector3 Outward = Vector3.Cross(C - A, B - A);
                Points.Add(new VertexPositionColorNormalTexture(A, SurfaceColor, Outward, Vector2.Zero));
                Points.Add(new VertexPositionColorNormalTexture(B, SurfaceColor, Outward, Vector2.Zero));
                Points.Add(new VertexPositionColorNormalTexture(C, SurfaceColor, Outward, Vector2.Zero));
            }
        }
    }
}
