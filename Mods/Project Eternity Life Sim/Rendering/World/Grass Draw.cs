using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class GrassDraw
    {
        [ThreadStatic]
        static List<Structure> NearStructures;
        [ThreadStatic]
        static List<PieceGroup> NearGroups;

        [StructLayout(LayoutKind.Sequential)]
        struct GrassVertex : IVertexType
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 Uv;
            public Vector2 Bend;

            public static readonly VertexDeclaration Declaration;

            public VertexDeclaration VertexDeclaration
            {
                get
                {
                    return Declaration;
                }
            }

            static GrassVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector2,
                    VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));
            }

        }

        sealed class Tuft
        {
            public Vector3[] Position;
            public Vector3[] Normal;
            public Vector2[] Uv;
            public int[] Index;
            public float MinY;
            public float MaxY;
        }

        sealed class Patch : IDisposable
        {
            public VertexBuffer Vertices;
            public IndexBuffer Indices;
            public int Triangles;
            public int Revision;
            public int Spread;
            public int Grass;
            public Vector3 Anchor;

            public void Dispose()
            {
                if (Vertices != null)
                {
                    Vertices.Dispose();
                    Vertices = null;
                }

                if (Indices != null)
                {
                    Indices.Dispose();
                    Indices = null;
                }

                Triangles = 0;
            }
        }

        const float FadeEnd = 1250f;
        const int Spread = 3;
        const int StepSlots = 8;
        const float CrumbLife = 1.05f;
        const float CrumbGap = 8f;
        static Effect Effect;
        static Texture2D Texture;
        static Tuft Dense;
        static bool Failed;
        static readonly Dictionary<MapInfo, Patch> Patches;
        static readonly List<MapInfo> Drop;
        static readonly List<GrassVertex> BuiltVerts;
        static readonly List<int> BuiltIndices;
        static readonly Vector4[] StepPack;
        static readonly Vector4[] MovePack;
        static readonly Body[] Bodies;
        static readonly bool[] BodyUsed;
        static readonly Track[] Tracks;
        static readonly Crumb[] Crumbs;
        static int CrumbNext;
        static int CrumbCount;
        static float LastClock;

        struct Body
        {
            public PlayerCharacter Who;
            public Vector3 Place;
            public Vector2 Move;
            public float Speed;
            public float Dist2;
        }

        struct Track
        {
            public PlayerCharacter Who;
            public Vector2 At;
            public Vector2 Crumb;
        }

        struct Crumb
        {
            public Vector2 At;
            public Vector2 Move;
            public float FeetY;
            public float Born;
        }

        static GrassDraw()
        {
            Patches = new Dictionary<MapInfo, Patch>();
            Drop = new List<MapInfo>();
            BuiltVerts = new List<GrassVertex>(8192);
            BuiltIndices = new List<int>(12288);
            StepPack = new Vector4[StepSlots];
            MovePack = new Vector4[StepSlots];
            Bodies = new Body[16];
            BodyUsed = new bool[16];
            Tracks = new Track[16];
            Crumbs = new Crumb[StepSlots];
        }


        public static void All(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, Vector3 Eye)
        {
            if (Info == null)
            {
                return;
            }

            MapInfo[] ArraySingle = new MapInfo[1];
            ArraySingle[0] = Info;
            All(Device, ArraySingle, View, Projection, Eye);
        }

        public static void All(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, Vector3 Eye)
        {
            if (Device == null || Maps == null || Maps.Count == 0)
            {
                return;
            }

            if (PictureOptions.Grass <= 0)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null || Texture == null || Dense == null)
            {
                return;
            }

            Retain(Maps);
            Matrix ViewProj = View * Projection;
            BoundingFrustum Frustum = new BoundingFrustum(ViewProj);
            Effect.Parameters["ViewProj"].SetValue(ViewProj);
            Effect.Parameters["WindTime"].SetValue(VegetationWeather.Seconds);
            Effect.Parameters["WindDir"].SetValue(VegetationWeather.GetWindDirection());
            Effect.Parameters["WindStrength"].SetValue(4f + Climate.Now.Strength);
            Effect.Parameters["SunDir"].SetValue(SkyDraw.KeyDirection);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["Ambient"].SetValue(SkyDraw.SkyAmbient);
            Effect.Parameters["Eye"].SetValue(Eye);
            float GrassReach = PictureOptions.Reach;
            EffectParameter FadeNear = Effect.Parameters["FadeStart"];
            EffectParameter FadeFar = Effect.Parameters["FadeEnd"];
            if (FadeNear != null)
            {
                FadeNear.SetValue(860f * GrassReach);
            }

            if (FadeFar != null)
            {
                FadeFar.SetValue(1250f * GrassReach);
            }
            int Steps = Feet(Maps, Eye);
            Effect.Parameters["StepCount"].SetValue(Steps);
            Effect.Parameters["Steps"].SetValue(StepPack);
            Effect.Parameters["StepMove"].SetValue(MovePack);
            Effect.Parameters["Clump"].SetValue(Texture);
            LifeSimRenderResources.Get(Device).Shadows.Apply(Effect);
            Effect.CurrentTechnique = Effect.Techniques["Grass"];
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                for (int M = 0; M < Maps.Count; M++)
                {
                    MapInfo Info = Maps[M];
                    if (!Seen(Frustum, Info))
                    {
                        continue;
                    }

                    Patch Field = Ready(Device, Info, Eye);
                    if (Field == null || Field.Triangles < 1)
                    {
                        continue;
                    }

                    Device.SetVertexBuffer(Field.Vertices);
                    Device.Indices = Field.Indices;
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Field.Triangles);
                }
            }
        }

        static int Feet(IList<MapInfo> Maps, Vector3 Eye)
        {
            for (int S = 0; S < StepSlots; S++)
            {
                StepPack[S] = Vector4.Zero;
                MovePack[S] = Vector4.Zero;
            }

            float Now = VegetationWeather.Seconds;
            float Dt = Now - LastClock;
            LastClock = Now;
            if (Dt < 0.001f || Dt > 0.5f)
            {
                Dt = 0f;
            }

            int BodyCount = 0;
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Info = Maps[M];
                if (Info == null || Info.People == null)
                {
                    continue;
                }

                for (int P = 0; P < Info.People.Count && BodyCount < Bodies.Length; P++)
                {
                    PlayerCharacter Who = Info.People[P];
                    if (Who == null || Who.Combat.HiddenFromBattle)
                    {
                        continue;
                    }

                    Vector3 World = ChunkOrigin.ModelWorld(Who.Position, ChunkOrigin.Shift(Info));
                    Vector3 Place = WorldAnchor.Render(World);
                    Vector2 At = new Vector2(World.X, World.Z);
                    Vector2 Move = new Vector2(Who.Movement.MovementSpeed.X + Who.Movement.ExternalSpeed.X, Who.Movement.MovementSpeed.Y + Who.Movement.ExternalSpeed.Y);
                    int Follow = Followed(Who);
                    if (Follow >= 0 && Dt > 0f)
                    {
                        Vector2 StepDelta = (At - Tracks[Follow].At) / Dt;
                        if (StepDelta.LengthSquared() > Move.LengthSquared())
                        {
                            Move = StepDelta;
                        }
                    }

                    float Speed = Move.Length();
                    if (Speed > 80f)
                    {
                        Move *= 80f / Speed;
                        Speed = 80f;
                    }
                    Bodies[BodyCount].Who = Who;
                    Bodies[BodyCount].Place = Place;
                    Bodies[BodyCount].Move = Move;
                    Bodies[BodyCount].Speed = Speed;
                    float DX = Place.X - Eye.X;
                    float DZ = Place.Z - Eye.Z;
                    Bodies[BodyCount].Dist2 = DX * DX + DZ * DZ;
                    BodyUsed[BodyCount] = false;
                    BodyCount++;
                    Trail(Who, At, Move, Place.Y, Speed, Now);
                }
            }

            for (int B = BodyCount; B < Bodies.Length; B++)
            {
                Bodies[B].Who = null;
            }

            Release();
            int Slot = 0;
            int Guard = 0;
            while (Slot < 4 && Guard < BodyCount)
            {
                int Best = -1;
                float BestDist = float.MaxValue;
                for (int B = 0; B < BodyCount; B++)
                {
                    if (BodyUsed[B] || Bodies[B].Dist2 >= BestDist)
                    {
                        continue;
                    }

                    Best = B;
                    BestDist = Bodies[B].Dist2;
                }

                if (Best < 0)
                {
                    break;
                }

                BodyUsed[Best] = true;
                WriteStep(Slot, Bodies[Best].Place, Bodies[Best].Move, 24f + Math.Min(Bodies[Best].Speed * 0.2f, 12f), MathHelper.Clamp(0.75f + Bodies[Best].Speed / 34f, 0.75f, 1.25f));
                Slot++;
                Guard++;
            }

            for (int N = 0; N < CrumbCount && Slot < StepSlots; N++)
            {
                int Index = CrumbNext - 1 - N;
                if (Index < 0)
                {
                    Index += StepSlots;
                }

                Crumb Mark = Crumbs[Index];
                float Life = 1f - (Now - Mark.Born) / CrumbLife;
                if (Life <= 0f)
                {
                    continue;
                }

                WriteStep(Slot, WorldAnchor.Render(new Vector3(Mark.At.X, Mark.FeetY, Mark.At.Y)), Mark.Move, 22f, Life * 0.9f);
                Slot++;
            }

            return Slot;
        }

        static void WriteStep(int Slot, Vector3 Place, Vector2 Move, float Reach, float Strength)
        {
            StepPack[Slot] = new Vector4(Place.X, Place.Y, Place.Z, Strength);
            MovePack[Slot] = new Vector4(Move.X, Move.Y, Reach, 0f);
        }

        static void Trail(PlayerCharacter Who, Vector2 At, Vector2 Move, float FeetY, float Speed, float Now)
        {
            int Follow = Followed(Who);
            if (Follow < 0)
            {
                for (int T = 0; T < Tracks.Length; T++)
                {
                    if (Tracks[T].Who == null)
                    {
                        Tracks[T].Who = Who;
                        Tracks[T].At = At;
                        Tracks[T].Crumb = At;
                        return;
                    }
                }

                return;
            }

            Vector2 Delta = At - Tracks[Follow].Crumb;
            if (Speed > 5f && Delta.LengthSquared() > CrumbGap * CrumbGap)
            {
                Crumbs[CrumbNext].At = Tracks[Follow].At;
                Crumbs[CrumbNext].Move = Move;
                Crumbs[CrumbNext].FeetY = FeetY;
                Crumbs[CrumbNext].Born = Now;
                CrumbNext++;
                if (CrumbNext >= StepSlots)
                {
                    CrumbNext = 0;
                }

                if (CrumbCount < StepSlots)
                {
                    CrumbCount++;
                }

                Tracks[Follow].Crumb = At;
            }

            Tracks[Follow].At = At;
        }

        static int Followed(PlayerCharacter Who)
        {
            for (int T = 0; T < Tracks.Length; T++)
            {
                if (Tracks[T].Who == Who)
                {
                    return T;
                }
            }

            return -1;
        }

        static void Release()
        {
            for (int T = 0; T < Tracks.Length; T++)
            {
                if (Tracks[T].Who == null)
                {
                    continue;
                }

                bool Still = false;
                for (int B = 0; B < Bodies.Length; B++)
                {
                    if (Bodies[B].Who == Tracks[T].Who)
                    {
                        Still = true;
                        break;
                    }
                }

                if (!Still)
                {
                    Tracks[T].Who = null;
                }
            }
        }

        static bool Seen(BoundingFrustum Frustum, MapInfo Info)
        {
            float SpanX;
            float SpanZ;
            Vector3 Shift = ChunkOrigin.Near(Info);
            if (!Span(Info, out SpanX, out SpanZ))
            {
                return false;
            }

            BoundingBox Box = new BoundingBox(new Vector3(Shift.X, -80f, Shift.Z), new Vector3(Shift.X + SpanX, 480f, Shift.Z + SpanZ));
            return Frustum.Contains(Box) != ContainmentType.Disjoint;
        }

        static Patch Ready(GraphicsDevice Device, MapInfo Info, Vector3 Eye)
        {
            if (Info == null || Info.Heights == null)
            {
                return null;
            }

            float SpanX;
            float SpanZ;
            if (!Span(Info, out SpanX, out SpanZ))
            {
                return null;
            }

            Vector3 Shift = ChunkOrigin.Near(Info);
            float NearX = Math.Max(Shift.X, Math.Min(Eye.X, Shift.X + SpanX)) - Eye.X;
            float NearZ = Math.Max(Shift.Z, Math.Min(Eye.Z, Shift.Z + SpanZ)) - Eye.Z;
            float FarGrass = 1055f * PictureOptions.Reach;
            if (NearX * NearX + NearZ * NearZ > FarGrass * FarGrass)
            {
                return null;
            }

            Patch Field;
            int Revision = Info.Heights.Revision;
            int Mode = PictureOptions.Grass;
            if (Patches.TryGetValue(Info, out Field) && Field.Revision == Revision && Field.Spread == Spread && Field.Grass == Mode && Field.Anchor == Shift)
            {
                return Field;
            }

            if (Field == null)
            {
                Field = new Patch();
                Patches[Info] = Field;
            }

            Field.Dispose();
            Field.Revision = Revision;
            Field.Spread = Spread;
            Field.Grass = PictureOptions.Grass;
            Field.Anchor = Shift;
            Fill(Info, Shift);
            if (BuiltVerts.Count < 3 || BuiltIndices.Count < 3)
            {
                return Field;
            }

            Field.Vertices = new VertexBuffer(Device, GrassVertex.Declaration, BuiltVerts.Count, BufferUsage.WriteOnly);
            Field.Vertices.SetData(BuiltVerts.ToArray());
            Field.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, BuiltIndices.Count, BufferUsage.WriteOnly);
            Field.Indices.SetData(BuiltIndices.ToArray());
            Field.Triangles = BuiltIndices.Count / 3;
            return Field;
        }

        static void Fill(MapInfo Info, Vector3 Shift)
        {
            BuiltVerts.Clear();
            BuiltIndices.Clear();
            HeightField Field = Info.Heights;
            float SpanX = (Field.SamplesX - 1) * Field.Spacing;
            float SpanZ = (Field.SamplesZ - 1) * Field.Spacing;
            bool Woods = Info.Forest != null && Info.Forest.HasTrees && Info.Forest.Density >= 0.2f;
            float PlaceAdjustment;

            if (Woods)
            {
                PlaceAdjustment = 10f;
            }
            else
            {
                PlaceAdjustment = 13f;
            }

            float Place = (PlaceAdjustment) * PictureOptions.GrassGap;
            if (SpanX < Place || SpanZ < Place)
            {
                return;
            }

            int Across = (int)(Math.Max(SpanX, SpanZ) / Place);
            if (Across > 36)
            {
                Place = Math.Max(SpanX, SpanZ) / 36f;
            }

            int SeedX = Info.ChunkX * 13 + 3;
            int SeedZ = Info.ChunkZ * 29 + 7;
            for (float Z = Place * 0.5f; Z < SpanZ; Z += Place)
            {
                for (float X = Place * 0.5f; X < SpanX; X += Place)
                {
                    int CellX = (int)X;
                    int CellZ = (int)Z;
                    float LocalX = X + (Hash(SeedX + CellX, SeedZ + CellZ) - 0.5f) * Place * 0.7f;
                    float LocalZ = Z + (Hash(SeedZ + CellZ, SeedX + CellX) - 0.5f) * Place * 0.7f;
                    if (LocalX < 1f || LocalZ < 1f || LocalX >= SpanX - 1f || LocalZ >= SpanZ - 1f)
                    {
                        continue;
                    }

                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Field.Sample(LocalX, LocalZ, out Height, out SlopeX, out SlopeY))
                    {
                        continue;
                    }
                    if (Field.Excavation != null && Field.Excavation.GetDensity(Field, new Vector3(LocalX, Height, LocalZ)) > 0.1f)
                    {
                        continue;
                    }

                    if (SlopeX * SlopeX + SlopeY * SlopeY > 0.95f)
                    {
                        continue;
                    }

                    Vector4 Blend = Field.ReadBlend(LocalX, LocalZ);
                    if (Blend.W > 0.42f || Blend.Z > 0.75f)
                    {
                        continue;
                    }

                    if (Woods)
                    {
                        if (Blend.Y > 0.82f && Blend.X < 0.08f)
                        {
                            continue;
                        }
                    }
                    else if (Blend.X < 0.18f)
                    {
                        continue;
                    }

                    if (Wet(Info, Field, LocalX, LocalZ) || Blocked(Info, LocalX, LocalZ))
                    {
                        continue;
                    }

                    Tuft Mesh = Dense;
                    float Scale = 24f + Hash(CellX * 3 + 1, CellZ * 5 + 2) * 7f;
                    float Yaw = Hash(CellZ + 11, CellX + 19) * 6.2831853f;
                    float Phase = Hash(CellX + 41, CellZ + 17) * 6.2831853f;
                    Vector3 Feet = new Vector3(LocalX + Shift.X, Height + Shift.Y - 0.35f, LocalZ + Shift.Z);
                    Plant(Mesh, Feet, Scale, Yaw, Phase);
                }
            }
        }

        static void Plant(Tuft Mesh, Vector3 Feet, float Scale, float Yaw, float Phase)
        {
            int Room = Mesh.Position.Length;
            if (BuiltVerts.Count + Room > 220000)
            {
                return;
            }

            int Base = BuiltVerts.Count;
            float Turn = (float)Math.Cos(Yaw);
            float Spin = (float)Math.Sin(Yaw);
            float Tall = Mesh.MaxY - Mesh.MinY;
            if (Tall < 0.0001f)
            {
                Tall = 1f;
            }

            for (int P = 0; P < Room; P++)
            {
                Vector3 Local = Mesh.Position[P];
                float X = Local.X * Scale;
                float Z = Local.Z * Scale;
                Vector3 Normal = Mesh.Normal[P];
                GrassVertex Vertex = new GrassVertex();
                Vertex.Position = new Vector3(Feet.X + Turn * X + Spin * Z, Feet.Y + Local.Y * Scale, Feet.Z - Spin * X + Turn * Z);
                Vertex.Normal = new Vector3(Turn * Normal.X + Spin * Normal.Z, Normal.Y, -Spin * Normal.X + Turn * Normal.Z);
                Vertex.Uv = Mesh.Uv[P];
                Vertex.Bend = new Vector2((Local.Y - Mesh.MinY) / Tall, Phase);
                BuiltVerts.Add(Vertex);
            }

            for (int I = 0; I < Mesh.Index.Length; I++)
            {
                BuiltIndices.Add(Base + Mesh.Index[I]);
            }
        }

        static bool Wet(MapInfo Info, HeightField Field, float X, float Z)
        {
            if (Info.Water == null)
            {
                return false;
            }

            for (int W = 0; W < Info.Water.Count; W++)
            {
                WaterVolume Volume = Info.Water[W];
                if (Volume != null && Volume.Covers(Field, X, Z))
                {
                    return true;
                }
            }

            return false;
        }

        static bool Blocked(MapInfo Info, float X, float Z)
        {
            if (Info == null)
            {
                return false;
            }

            if (NearStructures == null)
            {
                NearStructures = new List<Structure>();
                NearGroups = new List<PieceGroup>();
            }

            NearGroups.Clear();
            StructureWorld.Near(Info, X - 128f, Z - 128f, X + 128f, Z + 128f, NearStructures, NearGroups);
            foreach (PieceGroup ActiveGroup in NearGroups)
            {
                foreach (BuildingItem Box in ActiveGroup.Buildings)
                {
                    if (Box == null)
                    {
                        continue;
                    }

                    float Reach = 48f;
                    if (!string.IsNullOrEmpty(Box.Model) && Box.Model.IndexOf("Medieval Village Pack", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (Box.Model.IndexOf("Props", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Reach = 36f;
                        }
                        else
                        {
                            Reach = 120f;
                        }
                    }

                    float DX = Box.Position.X + ActiveGroup.Shift.X - X;
                    float DZ = Box.Position.Y + ActiveGroup.Shift.Y - Z;
                    if (DX * DX + DZ * DZ < Reach * Reach)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static bool Span(MapInfo Info, out float SpanX, out float SpanZ)
        {
            SpanX = 0f;
            SpanZ = 0f;
            if (Info.Heights == null || Info.Heights.Spacing <= 0.01f)
            {
                return false;
            }

            SpanX = (Info.Heights.SamplesX - 1) * Info.Heights.Spacing;
            SpanZ = (Info.Heights.SamplesZ - 1) * Info.Heights.Spacing;
            return SpanX > 1f && SpanZ > 1f;
        }

        public static void Forget(MapInfo Info)
        {
            Patch Field;
            if (Info == null || !Patches.TryGetValue(Info, out Field))
            {
                return;
            }

            Field.Dispose();
            Patches.Remove(Info);
        }

        static void Retain(IList<MapInfo> Maps)
        {
            if (Patches.Count == 0)
            {
                return;
            }

            Drop.Clear();
            foreach (KeyValuePair<MapInfo, Patch> Pair in Patches)
            {
                bool Keep = false;
                for (int M = 0; M < Maps.Count; M++)
                {
                    if (Maps[M] == Pair.Key)
                    {
                        Keep = true;
                        break;
                    }
                }

                if (!Keep)
                {
                    Drop.Add(Pair.Key);
                }
            }

            for (int D = 0; D < Drop.Count; D++)
            {
                Patches[Drop[D]].Dispose();
                Patches.Remove(Drop[D]);
            }
        }

        static float Hash(int X, int Z)
        {
            int N = X * 374761393 + Z * 668265263;
            N = (N ^ (N >> 13)) * 1274126177;
            return (N & 0x7fffffff) / 2147483647f;
        }

        public static void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        static void Ensure(GraphicsDevice Device)
        {
            if ((Effect != null && Texture != null && Dense != null) || Failed)
            {
                return;
            }

            try
            {
                string Shader = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "Grass.mgfx");
                string Model = Path.Combine(WorldSlot.ModelsRoot(), "Grass", "Grass 2.glb");
                if (!File.Exists(Shader) || !File.Exists(Model))
                {
                    Failed = true;
                    return;
                }

                if (Effect == null)
                {
                    Effect = new Effect(Device, File.ReadAllBytes(Shader));
                }

                if (Dense == null)
                {
                    byte[] ArrayImage;
                    Dense = Load(Model, out ArrayImage);
                    if (Dense == null || ArrayImage == null)
                    {
                        Failed = true;
                        return;
                    }

                    if (Texture == null)
                    {
                        using (MemoryStream Stream = new MemoryStream(ArrayImage))
                        {
                            Texture2D Full = Texture2D.FromStream(Device, Stream);
                            Texture = WithMips(Device, Full);
                        }
                    }
                }

            }
            catch (Exception)
            {
                Failed = true;
            }
        }

    }
}
