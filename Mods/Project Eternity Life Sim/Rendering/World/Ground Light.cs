using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SunShade
    {
        class Slot
        {
            public int Revision;
            public int Sun;
            public Vector3 Baked;
            public float[] Shade;
            public int Request;
            public bool Queued;
        }

        class Grid
        {
            public float OriginX;
            public float OriginZ;
            public float Spacing;
            public int SamplesX;
            public int SamplesZ;
            public float[] Heights;
        }

        class Job
        {
            public HeightField Field;
            public int Revision;
            public int Sun;
            public Vector3 Toward;
            public int Request;
            public float[] PointX;
            public float[] PointY;
            public float[] PointZ;
            public float Step;
            public bool March;
            public float DirX;
            public float DirY;
            public float Rise;
            public Grid[] Grids;
            public float[] Result;
        }

        static readonly Dictionary<HeightField, Slot> Cache;
        static readonly ConcurrentQueue<Job> Jobs;
        static readonly ConcurrentQueue<Job> Done;
        static readonly AutoResetEvent Wake;
        static readonly float[] Empty;
        static Thread Worker;
        static int Pending;
        // Either speed keeps a bake until the sun has turned about eight degrees. The fine key steps much faster than that.
        const float SunKeep = 0.99f;

        static SunShade()
        {
            Cache = new Dictionary<HeightField, Slot>();
            Jobs = new ConcurrentQueue<Job>();
            Done = new ConcurrentQueue<Job>();
            Wake = new AutoResetEvent(false);
            Empty = new float[0];
        }


        public static void Release(HeightField Field)
        {
            if (Field != null)
            {
                Cache.Remove(Field);
            }
        }

        public static float[] For(MapInfo Info)
        {
            Publish();
            HeightField Field;
            if (Info == null)
            {
                Field = null;
            }
            else
            {
                Field = Info.Heights;
            }
            HeightVertex[] ArrayVertices;
            if (Field == null)
            {
                ArrayVertices = null;
            }
            else
            {
                ArrayVertices = Field.DrawVertices;
            }
            if (ArrayVertices == null || ArrayVertices.Length == 0)
            {
                return Empty;
            }
        
        
            Vector3 Sun = SkyDraw.SunDirection;
            if (Sun.LengthSquared() > 0f)
            {
                Sun.Normalize();
            }
        
            int Key = SunKey(Sun);
            Slot Found;
            if (!Cache.TryGetValue(Field, out Found))
            {
                Found = new Slot();
                Cache[Field] = Found;
            }
        
        
            bool Current = Found.Shade != null && Found.Shade.Length == ArrayVertices.Length;
            bool Held = Current && Found.Revision == Field.Revision;
            if (Held && Vector3.Dot(Found.Baked, Sun) >= SunKeep)
            {
                return Found.Shade;
            }
        
        
            if (Found.Queued)
            {
                if (Found.Shade != null)
                {
                    return Found.Shade;
                }
                else
                {
                    return Empty;
                }
            }
        
        
            // Capture copies terrain snapshots. Bound in-flight jobs so opening
            // a large view cannot copy every chunk in a single render frame.
            if (Volatile.Read(ref Pending) >= 2)
            {
                if (Found.Shade != null)
                {
                    return Found.Shade;
                }
                else
                {
                    return Empty;
                }
            }
        
        
            Job Next = Capture(Info, Field, ArrayVertices, Sun, Key);
            if (Next == null)
            {
                if (Found.Shade != null)
                {
                    return Found.Shade;
                }
                else
                {
                    return Empty;
                }
            }
        
        
            Found.Request++;
            Next.Request = Found.Request;
            Next.Toward = Sun;
            Found.Queued = true;
            EnsureThread();
            Interlocked.Increment(ref Pending);
            Jobs.Enqueue(Next);
            Wake.Set();
            if (Found.Shade != null)
            {
                return Found.Shade;
            }
            else
            {
                return Empty;
            }
        }

        static void Publish()
        {
            Job Finished;
            while (Done.TryDequeue(out Finished))
            {
                Slot Found;
                if (Finished == null || Finished.Field == null || Finished.Result == null || !Cache.TryGetValue(Finished.Field, out Found))
                {
                    continue;
                }
        
        
                if (Finished.Request != Found.Request)
                {
                    continue;
                }
        
        
                Found.Queued = false;
                if (Finished.Field.Revision != Finished.Revision)
                {
                    continue;
                }
        
                Found.Shade = Finished.Result;
                Found.Sun = Finished.Sun;
                Found.Baked = Finished.Toward;
                Found.Revision = Finished.Revision;
            }
        }

        static void EnsureThread()
        {
            if (Worker != null)
            {
                return;
            }

            Worker = new Thread(BakeLoop);
            Worker.IsBackground = true;
            Worker.Name = "Sun shade";
            Worker.Start();
        }

        static void BakeLoop()
        {
            while (true)
            {
                Wake.WaitOne();
                Job Next;
                while (Jobs.TryDequeue(out Next))
                {
                    try
                    {
                        Next.Result = March(Next);
                    }
                    catch (Exception)
                    {
                        Next.Result = new float[Next.PointX.Length];
                        for (int R = 0; R < Next.Result.Length; R++)
                        {
                            Next.Result[R] = 1f;
                        }
                    }

                    Done.Enqueue(Next);
                    Interlocked.Decrement(ref Pending);
                }
            }
        }

        static Job Capture(MapInfo Info, HeightField Field, HeightVertex[] Vertices, Vector3 Sun, int Key)
        {
            if (Info == null || Field == null || Vertices == null || Vertices.Length == 0 || Field.Heights == null)
            {
                return null;
            }

            Vector3 Shift = ChunkOrigin.Shift(Info);
            float Flat = (float)Math.Sqrt(Sun.X * Sun.X + Sun.Z * Sun.Z);
            bool Ray = Sun.Y >= 0.08f && Flat >= 0.02f;
            float Step = Math.Max(Field.Spacing, 8f);
            Job Next = new Job();
            Next.Field = Field;
            Next.Revision = Field.Revision;
            Next.Sun = Key;
            Next.Step = Step;
            Next.March = Ray;
            if (Ray)
            {
                Next.DirX = Sun.X / Flat;
                Next.DirY = Sun.Z / Flat;
                Next.Rise = Sun.Y / Flat;
            }

            int Count = Vertices.Length;
            Next.PointX = new float[Count];
            Next.PointY = new float[Count];
            Next.PointZ = new float[Count];
            for (int P = 0; P < Count; P++)
            {
                Next.PointX[P] = Vertices[P].Position.X + Shift.X;
                Next.PointY[P] = Vertices[P].Position.Y;
                Next.PointZ[P] = Vertices[P].Position.Z + Shift.Z;
            }

            Next.Grids = CopyReach(Info, Shift, Step);
            return Next;
        }

        static Grid[] CopyReach(MapInfo Info, Vector3 Shift, float Step)
        {
            List<Grid> ListGrids = new List<Grid>();
            HashSet<MapInfo> Seen = new HashSet<MapInfo>();
            AddGrid(ListGrids, Seen, Info);
            float SpanX;
            if (Info.MapMapContainer == null)
            {
                SpanX = 0f;
            }
            else
            {
                SpanX = Info.MapMapContainer.SpanX;
            }
            float SpanZ;
            if (Info.MapMapContainer == null)
            {
                SpanZ = 0f;
            }
            else
            {
                SpanZ = Info.MapMapContainer.SpanY;
            }
            float Reach = 12f * Step;
            float Selectedval2;

            if (SpanX > 1f)
            {
                Selectedval2 = SpanX * 0.5f;
            }
            else
            {
                Selectedval2 = Step;
            }

            float Probe = Math.Max(Step, Selectedval2);
            float X0 = Shift.X - Reach;
            float X1 = Shift.X + Math.Max(SpanX, Step) + Reach;
            float Z0 = Shift.Z - Reach;
            float Z1 = Shift.Z + Math.Max(SpanZ, Step) + Reach;
            for (float Z = Z0; Z <= Z1; Z += Probe)
            {
                for (float X = X0; X <= X1; X += Probe)
                {
                    AddGrid(ListGrids, Seen, ChunkCross.At(X, Z));
                }
            }

            return ListGrids.ToArray();
        }

        static void AddGrid(List<Grid> Grids, HashSet<MapInfo> Seen, MapInfo Info)
        {
            if (Info == null || Info.Heights == null || Info.Heights.Heights == null || Info.MapMapContainer == null || !Seen.Add(Info))
            {
                return;
            }

            HeightField Field = Info.Heights;
            int Count = Field.SamplesX * Field.SamplesZ;
            if (Count <= 0 || Field.Heights.Length < Count || Field.Spacing <= 0.01f)
            {
                return;
            }

            Grid Copy = new Grid();
            Copy.OriginX = Info.MapMapContainer.OffsetX;
            Copy.OriginZ = Info.MapMapContainer.OffsetY;
            Copy.Spacing = Field.Spacing;
            Copy.SamplesX = Field.SamplesX;
            Copy.SamplesZ = Field.SamplesZ;
            Copy.Heights = new float[Count];
            Array.Copy(Field.Heights, Copy.Heights, Count);
            Grids.Add(Copy);
        }

        static float[] March(Job Next)
        {
            int Count = Next.PointX.Length;
            float[] ArrayShade = new float[Count];
            for (int P = 0; P < Count; P++)
            {
                float Value = 1f;
                if (Next.March)
                {
                    float Height = Next.PointY[P];
                    float X = Next.PointX[P];
                    float Z = Next.PointZ[P];
                    for (int S = 1; S <= 12; S++)
                    {
                        float Travel = S * Next.Step;
                        float Ground;
                        if (!GroundAt(Next.Grids, X + Next.DirX * Travel, Z + Next.DirY * Travel, out Ground))
                        {
                            break;
                        }

                        if (Ground > Height + 0.35f + Next.Rise * Travel)
                        {
                            Value = 0.42f;
                            break;
                        }
                    }
                }

                ArrayShade[P] = Value;
            }

            return ArrayShade;
        }

        static int SunKey(Vector3 Sun)
        {
            int X = (int)Math.Round(Sun.X * 50f);
            int Y = (int)Math.Round(Sun.Y * 50f);
            int Z = (int)Math.Round(Sun.Z * 50f);
            return X + Y * 128 + Z * 16384;
        }

        static bool GroundAt(Grid[] Grids, float X, float Z, out float Height)
        {
            Height = 0f;
            if (Grids == null)
            {
                return false;
            }

            for (int G = 0; G < Grids.Length; G++)
            {
                if (Sample(Grids[G], X, Z, out Height))
                {
                    return true;
                }
            }

            return false;
        }

        static bool Sample(Grid Grid, float WorldX, float WorldZ, out float Height)
        {
            Height = 0f;
            if (Grid == null || Grid.Heights == null || Grid.Spacing <= 0.01f)
            {
                return false;
            }

            float GX = (WorldX - Grid.OriginX) / Grid.Spacing;
            float GZ = (WorldZ - Grid.OriginZ) / Grid.Spacing;
            int X0 = (int)Math.Floor(GX);
            int Z0 = (int)Math.Floor(GZ);
            if (X0 < 0 || Z0 < 0 || X0 >= Grid.SamplesX || Z0 >= Grid.SamplesZ)
            {
                return false;
            }

            int X1 = X0 + 1;
            int Z1 = Z0 + 1;
            if (X1 >= Grid.SamplesX || Z1 >= Grid.SamplesZ)
            {
                Height = Grid.Heights[Z0 * Grid.SamplesX + X0];
                return true;
            }

            float TX = GX - X0;
            float TZ = GZ - Z0;
            float H00 = Grid.Heights[Z0 * Grid.SamplesX + X0];
            float H10 = Grid.Heights[Z0 * Grid.SamplesX + X1];
            float H01 = Grid.Heights[Z1 * Grid.SamplesX + X0];
            float H11 = Grid.Heights[Z1 * Grid.SamplesX + X1];
            float Along0 = H00 + (H10 - H00) * TX;
            float Along1 = H01 + (H11 - H01) * TX;
            Height = Along0 + (Along1 - Along0) * TZ;
            return true;
        }
    }

    // The real-time lamps. Each lamp has its own color times intensity, its reach, and its schedule: a night lamp lights only while the
    // sun is below the horizon, and no bake ever holds it, so it can switch on and off.
    public static class LampGlow
    {
        public const int Tile = 16;
        public const int MaxLights = 64;
        public const int PerTile = 16;
        const int Packets = PerTile / 4;
        // The reach of a plain lamp, in world units, unless its LightReach replaces it.
        public const float DefaultReach = 14f * PracticeMath.UnitsPerMeter;

        public static readonly Vector4[] Lights;
        // Parallel to Lights: rgb holds the lamp's color times its intensity, w is 1 when ground maps bake the lamp, so a mapped
        // ground leaves it out.
        public static readonly Vector4[] ArrayLightColor;
        public static int Count;
        public static Vector2 Grid;
        public static Vector2 Origin;
        public static Texture2D Tiles;
        public static readonly Vector3 Color;
        // The light of a carried flame, such as a torch or a lantern, and of a magical light, such as an everlight crystal, at full strength.
        static readonly Vector3 FlameColor;
        static readonly Vector3 MagicalLightColor;
        // A carried light shines from about the height of the hand that holds it.
        const float CarriedLightHeight = 1.2f * PracticeMath.UnitsPerMeter;
        // A light that sheds only dim light, such as a candle, glows at this part of a bright light's strength.
        const float DimOnlyStrength = 0.4f;

        static readonly float[] Best;
        static readonly float[] SpanX;
        static readonly float[] SpanY;
        static readonly float[] SpanRadius;
        static byte[] Slots;
        static float[] Far;
        static Color[] Pixels;
        static readonly List<Structure> Nearby;
        static readonly List<PieceGroup> Groups;
        static readonly Dictionary<string, Vector4> DicModelLights;

        static LampGlow()
        {
            Lights = new Vector4[MaxLights];
            ArrayLightColor = new Vector4[MaxLights];
            Grid = new Vector2(1f, 1f);
            Color = new Vector3(1f, 0.78f, 0.42f);
            FlameColor = new Vector3(1f, 0.62f, 0.28f);
            MagicalLightColor = new Vector3(0.86f, 0.92f, 1f);
            Best = new float[MaxLights];
            SpanX = new float[MaxLights];
            SpanY = new float[MaxLights];
            SpanRadius = new float[MaxLights];
            Slots = new byte[PerTile];
            Far = new float[PerTile];
            Pixels = new Color[1];
            Nearby = new List<Structure>();
            Groups = new List<PieceGroup>();
            DicModelLights = new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase);
        }

        internal static Vector4 ModelLight(FurnitureItem Item, Vector3 Shift)
        {
            if (string.IsNullOrEmpty(Item.Model) || Item.ModelMeters <= 0f)
            {
                return Vector4.Zero;
            }

            Vector4 LocalLight;
            if (!DicModelLights.TryGetValue(Item.Model, out LocalLight))
            {
                LocalLight = ReadModelLight(Item.Model);
                DicModelLights.Add(Item.Model, LocalLight);
            }

            float Scale = Item.Height / Item.ModelMeters;
            Vector3 Feet = new Vector3(Item.Position.X, Item.Position.Z, Item.Position.Y) + Shift;
            Vector3 Offset = new Vector3(LocalLight.X, LocalLight.Y, LocalLight.Z) + Item.ModelShift;
            Vector3 Position = Vector3.Transform(Offset * Scale, Matrix.CreateRotationY(-Item.Angle)) + Feet;
            return new Vector4(Position, LocalLight.W * Scale);
        }

        static Vector4 ReadModelLight(string FilePath)
        {
            if (!System.IO.File.Exists(FilePath))
            {
                return Vector4.Zero;
            }

            SharpGLTF.Schema2.ModelRoot Model = SharpGLTF.Schema2.ModelRoot.Load(FilePath);
            foreach (SharpGLTF.Schema2.Node LightNode in SharpGLTF.Schema2.Node.Flatten(Model.DefaultScene))
            {
                SharpGLTF.Schema2.PunctualLight Light = LightNode.PunctualLight;
                if (Light != null && Light.LightType == SharpGLTF.Schema2.PunctualLightType.Point && Light.Intensity > 0f && Light.Range > 0f && float.IsFinite(Light.Range))
                {
                    System.Numerics.Vector3 Position = LightNode.WorldMatrix.Translation;
                    return new Vector4(Position.X, Position.Y, Position.Z, Light.Range);
                }
            }
            return Vector4.Zero;
        }

        // A lamp's bulb in the frame Shift moves it into, with its reach in w, in world units. A LightReach above 0 replaces the reach
        // of the model's light or the plain lamp's.
        public static bool HasLampLight(FurnitureItem Item, Vector3 Shift, out Vector4 Light)
        {
            Light = Vector4.Zero;
            if (Item.Interaction == "Lamp")
            {
                float Head = Math.Max(Item.Height, 1.4f) * 0.75f;
                Light = new Vector4(new Vector3(Item.Position.X, Item.Position.Z + Head, Item.Position.Y) + Shift, DefaultReach);
            }
            else
            {
                CatalogItem Card = BuildCatalog.Find(Item.Interaction);
                if (Card == null || !Card.HasPointLight)
                {
                    return false;
                }

                Light = ModelLight(Item, Shift);
                if (Light.W <= 0f)
                {
                    return false;
                }
            }

            if (Item.LightReach > 0f)
            {
                Light.W = Item.LightReach;
            }

            return true;
        }

        // The light a lamp gives at full strength, its color times its intensity.
        public static Vector3 ScaledLightColor(FurnitureItem Lamp)
        {
            return Lamp.LightColor * Lamp.LightIntensity;
        }

        // A lamp that lights at every hour. Only those go into the baked light; a night lamp stays real time.
        public static bool IsAlwaysOn(FurnitureItem Lamp)
        {
            return Lamp.LightSchedule == FurnitureItem.LampSchedules.Always;
        }

        // A night lamp is on while the sun is below the horizon, where the sky's own light has faded.
        public static bool IsLampOn(FurnitureItem Lamp)
        {
            return IsAlwaysOn(Lamp) || !SkyDraw.IsSunUp;
        }

        public static void Gather(IList<MapInfo> Maps, Vector3 Eye, Matrix View, Matrix Projection, GraphicsDevice Device)
        {
            Count = 0;
            // The lights of a scene shine even where the player turned the lamps of the world off.
            bool HasSceneLight = SceneWorldLight.ListLamp.Count > 0;
            if ((!PictureOptions.Lamps && !HasSceneLight) || Device == null)
            {
                return;
            }

            Viewport Pane = Device.Viewport;
            int TilesX = Math.Max(1, (Pane.Width + Tile - 1) / Tile);
            int TilesY = Math.Max(1, (Pane.Height + Tile - 1) / Tile);
            int Cells = TilesX * TilesY;
            if (Slots.Length != Cells * PerTile)
            {
                Slots = new byte[Cells * PerTile];
                Far = new float[Cells * PerTile];
                Pixels = new Color[Cells * Packets];
            }
            else
            {
                Array.Clear(Slots, 0, Slots.Length);
            }

            Origin = new Vector2(Pane.X, Pane.Y);
            Grid = new Vector2(TilesX, TilesY);
            HouseLightAtlas Baked = LifeSimRenderResources.Get(Device).HouseLight;
            if (PictureOptions.Lamps && Maps != null && Pane.Width > 0 && Pane.Height > 0)
            {
                for (int M = 0; M < Maps.Count; M++)
                {
                    MapInfo Info = Maps[M];
                    if (Info == null || Info.MapMapContainer == null)
                    {
                        continue;
                    }

                    Groups.Clear();
                    StructureWorld.Near(Info, 0f, Nearby, Groups);
                    foreach (PieceGroup ActiveGroup in Groups)
                    {
                        foreach (FurnitureItem FurnitureToCheck in ActiveGroup.Furniture)
                        {
                            if (FurnitureToCheck == null)
                            {
                                continue;
                            }

                            float LocalX = FurnitureToCheck.Position.X + ActiveGroup.Shift.X;
                            float LocalY = FurnitureToCheck.Position.Y + ActiveGroup.Shift.Y;
                            if (LocalX < 0f || LocalY < 0f || LocalX >= Info.MapMapContainer.SpanX || LocalY >= Info.MapMapContainer.SpanY)
                            {
                                continue;
                            }

                            Vector3 Shift = ChunkOrigin.Near(Info) + new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                            Vector4 Light;
                            if (!HasLampLight(FurnitureToCheck, Shift, out Light) || !IsLampOn(FurnitureToCheck) || Baked.BakesLamp(FurnitureToCheck))
                            {
                                continue;
                            }

                            Vector3 At = new Vector3(Light.X, Light.Y, Light.Z);
                            float ScreenX;
                            float ScreenY;
                            float PixelRadius;
                            float Distance;
                            if (!Covers(At, Light.W, Eye, View, Projection, Pane, out ScreenX, out ScreenY, out PixelRadius, out Distance))
                            {
                                continue;
                            }

                            Vector4 LightColor = new Vector4(ScaledLightColor(FurnitureToCheck), Convert.ToSingle(IsAlwaysOn(FurnitureToCheck)));
                            int Index = Keep(Light, LightColor, Distance);
                            if (Index < 0)
                            {
                                continue;
                            }

                            SpanX[Index] = ScreenX;
                            SpanY[Index] = ScreenY;
                            SpanRadius[Index] = PixelRadius;
                        }
                    }

                    GatherCarriedLights(Info, Eye, View, Projection, Pane);
                }
            }

            GatherSceneLights(Eye, View, Projection, Pane);
            for (int B = 0; B < Count; B++)
            {
                Stamp(B, Best[B], SpanX[B], SpanY[B], SpanRadius[B], Pane, TilesX, TilesY);
            }

            for (int I = 0; I < Cells; I++)
            {
                for (int P = 0; P < Packets; P++)
                {
                    int Base = I * PerTile + P * 4;
                    Pixels[I * Packets + P] = new Color(Slots[Base], Slots[Base + 1], Slots[Base + 2], Slots[Base + 3]);
                }
            }

            if (Device == null)
            {
                return;
            }

            if (Tiles == null || Tiles.IsDisposed || Tiles.GraphicsDevice != Device || Tiles.Width != TilesX * Packets || Tiles.Height != TilesY)
            {
                if (Tiles != null && !Tiles.IsDisposed)
                {
                    Tiles.Dispose();
                }

                Tiles = new Texture2D(Device, TilesX * Packets, TilesY, false, SurfaceFormat.Color);
            }

            Tiles.SetData(Pixels);
        }

        // The lit items the people of the map carry, such as torches and lanterns: each person sheds its widest light, out to the end of its dim light.
        // A cone light shines all around, as the lamps are points.
        static void GatherCarriedLights(MapInfo Info, Vector3 Eye, Matrix View, Matrix Projection, Viewport Pane)
        {
            Vector3 Shift = ChunkOrigin.Near(Info);
            foreach (PlayerCharacter Carrier in Info.People)
            {
                ItemLight CarriedLight = Carrier.Inventory.GetWidestShedLight();
                if (CarriedLight == null)
                {
                    continue;
                }

                Vector3 At = new Vector3(Carrier.Position.X, Carrier.Position.Z + CarriedLightHeight, Carrier.Position.Y) + Shift;
                float Reach = PracticeMath.ToUnits(CarriedLight.BrightRadiusFeet + CarriedLight.DimRadiusFeet);
                float ScreenX;
                float ScreenY;
                float PixelRadius;
                float Distance;
                if (!Covers(At, Reach, Eye, View, Projection, Pane, out ScreenX, out ScreenY, out PixelRadius, out Distance))
                {
                    continue;
                }

                Vector3 CarriedColor = FlameColor;
                if (CarriedLight.Rank > 0)
                {
                    CarriedColor = MagicalLightColor;
                }

                if (CarriedLight.BrightRadiusFeet == 0)
                {
                    CarriedColor *= DimOnlyStrength;
                }

                int Index = Keep(new Vector4(At, Reach), new Vector4(CarriedColor, 0f), Distance);
                if (Index < 0)
                {
                    continue;
                }

                SpanX[Index] = ScreenX;
                SpanY[Index] = ScreenY;
                SpanRadius[Index] = PixelRadius;
            }
        }

        // The lights a scene places in the world.
        static void GatherSceneLights(Vector3 Eye, Matrix View, Matrix Projection, Viewport Pane)
        {
            for (int L = 0; L < SceneWorldLight.ListLamp.Count; L++)
            {
                Vector4 Lamp = SceneWorldLight.ListLamp[L];
                float ScreenX;
                float ScreenY;
                float PixelRadius;
                float Distance;
                if (!Covers(new Vector3(Lamp.X, Lamp.Y, Lamp.Z), Lamp.W, Eye, View, Projection, Pane, out ScreenX, out ScreenY, out PixelRadius, out Distance))
                {
                    continue;
                }

                int Index = Keep(Lamp, new Vector4(SceneWorldLight.ListLampColor[L], 0f), Distance);
                if (Index < 0)
                {
                    continue;
                }

                SpanX[Index] = ScreenX;
                SpanY[Index] = ScreenY;
                SpanRadius[Index] = PixelRadius;
            }
        }

        public static void Apply(Effect Shade)
        {
            if (Shade == null)
            {
                return;
            }

            EffectParameter Packed = Shade.Parameters["Lamps"];
            if (Count > 0 && Packed != null)
            {
                Packed.SetValue(Lights);
            }

            EffectParameter Used = Shade.Parameters["LampCount"];
            if (Used != null)
            {
                Used.SetValue(Count);
            }

            EffectParameter Size = Shade.Parameters["LampGrid"];
            if (Size != null)
            {
                Size.SetValue(Grid);
            }

            EffectParameter Corner = Shade.Parameters["LampOrigin"];
            if (Corner != null)
            {
                Corner.SetValue(Origin);
            }

            EffectParameter Map = Shade.Parameters["LampTiles"];
            if (Map != null && Tiles != null)
            {
                Map.SetValue(Tiles);
            }

            EffectParameter Tint = Shade.Parameters["LampColors"];
            if (Count > 0 && Tint != null)
            {
                Tint.SetValue(ArrayLightColor);
            }
        }

        static bool Covers(Vector3 At, float Reach, Vector3 Eye, Matrix View, Matrix Projection, Viewport Pane, out float ScreenX, out float ScreenY, out float PixelRadius,
            out float Distance)
        {
            ScreenX = 0f;
            ScreenY = 0f;
            PixelRadius = 0f;
            Distance = Vector3.DistanceSquared(At, Eye);
            Vector3 ViewPoint = Vector3.Transform(At, View);
            float Depth = -ViewPoint.Z;
            if (Depth + Reach < 0.2f)
            {
                return false;
            }
        
        
            // A sphere intersecting the near plane can cover the whole view.
            // Projecting only its center and r/z underestimates off-axis lights.
            if (Depth <= Reach + 0.2f)
            {
                ScreenX = Pane.X + Pane.Width * 0.5f;
                ScreenY = Pane.Y + Pane.Height * 0.5f;
                PixelRadius = Math.Max(Pane.Width, Pane.Height);
                return true;
            }
        
            float Denominator = Depth * Depth - Reach * Reach;
            float Rx = Reach * (float)Math.Sqrt(ViewPoint.X * ViewPoint.X + Denominator);
            float Ry = Reach * (float)Math.Sqrt(ViewPoint.Y * ViewPoint.Y + Denominator);
            float Left = (ViewPoint.X * Depth - Rx) / Denominator * Math.Abs(Projection.M11);
            float Right = (ViewPoint.X * Depth + Rx) / Denominator * Math.Abs(Projection.M11);
            float Bottom = (ViewPoint.Y * Depth - Ry) / Denominator * Math.Abs(Projection.M22);
            float Top = (ViewPoint.Y * Depth + Ry) / Denominator * Math.Abs(Projection.M22);
            if (Right < -1f || Left > 1f || Top < -1f || Bottom > 1f)
            {
                return false;
            }
        
            ScreenX = Pane.X + ((Left + Right) * 0.25f + 0.5f) * Pane.Width;
            ScreenY = Pane.Y + (0.5f - (Top + Bottom) * 0.25f) * Pane.Height;
            PixelRadius = Math.Max((Right - Left) * Pane.Width, (Top - Bottom) * Pane.Height) * 0.25f;
            return true;
        }

        static int Keep(Vector4 Packed, Vector4 LightColor, float Distance)
        {
            if (Count < Lights.Length)
            {
                Lights[Count] = Packed;
                ArrayLightColor[Count] = LightColor;
                Best[Count] = Distance;
                Count++;
                return Count - 1;
            }

            int Worst = 0;
            for (int L = 1; L < Lights.Length; L++)
            {
                if (Best[L] > Best[Worst])
                {
                    Worst = L;
                }
            }

            if (Distance >= Best[Worst])
            {
                return -1;
            }

            Lights[Worst] = Packed;
            ArrayLightColor[Worst] = LightColor;
            Best[Worst] = Distance;
            return Worst;
        }

        static void Stamp(int LightIndex, float Distance, float ScreenX, float ScreenY, float PixelRadius, Viewport Pane, int TilesX, int TilesY)
        {
            int X0 = (int)Math.Floor((ScreenX - PixelRadius - Pane.X) / Tile);
            int Y0 = (int)Math.Floor((ScreenY - PixelRadius - Pane.Y) / Tile);
            int X1 = (int)Math.Floor((ScreenX + PixelRadius - Pane.X) / Tile);
            int Y1 = (int)Math.Floor((ScreenY + PixelRadius - Pane.Y) / Tile);
            if (X0 < 0)
            {
                X0 = 0;
            }

            if (Y0 < 0)
            {
                Y0 = 0;
            }

            if (X1 >= TilesX)
            {
                X1 = TilesX - 1;
            }

            if (Y1 >= TilesY)
            {
                Y1 = TilesY - 1;
            }

            byte Mark = (byte)(LightIndex + 1);
            for (int Y = Y0; Y <= Y1; Y++)
            {
                int Row = Y * TilesX;
                for (int X = X0; X <= X1; X++)
                {
                    int Base = (Row + X) * PerTile;
                    int Slot = -1;
                    for (int S = 0; S < PerTile; S++)
                    {
                        if (Slots[Base + S] == 0)
                        {
                            Slot = S;
                            break;
                        }
                    }

                    if (Slot < 0)
                    {
                        int Worst = 0;
                        for (int S = 1; S < PerTile; S++)
                        {
                            if (Far[Base + S] > Far[Base + Worst])
                            {
                                Worst = S;
                            }
                        }

                        if (Distance >= Far[Base + Worst])
                        {
                            continue;
                        }

                        Slot = Worst;
                    }

                    Slots[Base + Slot] = Mark;
                    Far[Base + Slot] = Distance;
                }
            }
        }
    }

    // How much sky each terrain vertex can see, from the height of the ground around it.
    // Flat ground stays open. A ditch or a bank closes it. Cached until the heights change.
    public static class GroundOpen
    {

        static readonly Dictionary<HeightField, Slot> Cache;
        const int Steps = 3;
        const float Floor = 0.45f;

        static readonly float[] Empty;
        static readonly Vector2[] ArrayDirection;

        static GroundOpen()
        {
            Cache = new Dictionary<HeightField, Slot>();
            Empty = new float[0];
            ArrayDirection = new Vector2[8];
            for (int D = 0; D < ArrayDirection.Length; D++)
            {
                double Angle = D * Math.PI / 4.0;
                ArrayDirection[D] = new Vector2(Convert.ToSingle(Math.Cos(Angle)), Convert.ToSingle(Math.Sin(Angle)));
            }
        }

        public static void Release(HeightField Field)
        {
            if (Field != null)
            {
                Cache.Remove(Field);
            }
        }
        class Slot
        {
            public int Stamp;
            public float[] Open;
        }

        public static float[] For(MapInfo Info)
        {
            HeightField Field;
            if (Info == null)
            {
                Field = null;
            }
            else
            {
                Field = Info.Heights;
            }
            HeightVertex[] ArrayVertices;
            if (Field == null)
            {
                ArrayVertices = null;
            }
            else
            {
                ArrayVertices = Field.DrawVertices;
            }
            if (ArrayVertices == null || ArrayVertices.Length == 0 || Field.Spacing <= 0.01f)
            {
                return Empty;
            }

            int Key = StampOf(Info);
            Slot Found;
            if (!Cache.TryGetValue(Field, out Found))
            {
                Found = new Slot();
                Cache[Field] = Found;
            }

            if (Found.Open != null && Found.Open.Length == ArrayVertices.Length && Found.Stamp == Key)
            {
                return Found.Open;
            }

            float[] ArrayOpen = new float[ArrayVertices.Length];
            Vector3 Shift = ChunkOrigin.Shift(Info);
            float Spacing = Field.Spacing;
            Vector2 Minimum = new Vector2(float.MaxValue);
            Vector2 Maximum = new Vector2(float.MinValue);
            foreach (HeightVertex GroundVertex in ArrayVertices)
            {
                Vector2 Position = new Vector2(GroundVertex.Position.X + Shift.X, GroundVertex.Position.Z + Shift.Z);
                Minimum = Vector2.Min(Minimum, Position);
                Maximum = Vector2.Max(Maximum, Position);
            }
            Vector2 Margin = new Vector2(Steps * Spacing);
            Minimum -= Margin;
            Maximum += Margin;
            List<MapInfo> ListSampleMaps = new List<MapInfo>();
            if (ChunkCross.Maps != null)
            {
                // Keep the world's lookup order where map bounds overlap.
                foreach (MapInfo LoadedMap in ChunkCross.Maps)
                {
                    if (LoadedMap == null || LoadedMap.MapMapContainer == null)
                    {
                        continue;
                    }
                    float X = LoadedMap.MapMapContainer.OffsetX;
                    float Z = LoadedMap.MapMapContainer.OffsetY;
                    if (X <= Maximum.X && Z <= Maximum.Y && X + LoadedMap.MapMapContainer.SpanX > Minimum.X && Z + LoadedMap.MapMapContainer.SpanY > Minimum.Y)
                    {
                        ListSampleMaps.Add(LoadedMap);
                    }
                }
            }
            const int BatchSize = 64;
            System.Threading.Tasks.Parallel.For(0, (ArrayVertices.Length + BatchSize - 1) / BatchSize, B =>
            {
                int End = Math.Min((B + 1) * BatchSize, ArrayVertices.Length);
                for (int V = B * BatchSize; V < End; V++)
                {
                    Vector3 Position = ArrayVertices[V].Position + Shift;
                    ArrayOpen[V] = Measure(ListSampleMaps, Position.X, Position.Z, Position.Y, Spacing);
                }
            });

            Found.Open = ArrayOpen;
            Found.Stamp = Key;
            return ArrayOpen;
        }

        static float Measure(List<MapInfo> ListSampleMaps, float WorldX, float WorldZ, float Height, float Spacing)
        {
            float Blocked = 0f;
            foreach (Vector2 Direction in ArrayDirection)
            {
                float Horizon = 0f;
                for (int S = 1; S <= Steps; S++)
                {
                    float Travel = S * Spacing;
                    float Ground;
                    if (!HeightAt(ListSampleMaps, WorldX + Direction.X * Travel, WorldZ + Direction.Y * Travel, out Ground))
                    {
                        break;
                    }

                    float Slope = (Ground - Height - 0.6f) / Travel;
                    if (Slope > Horizon)
                    {
                        Horizon = Slope;
                    }
                }

                if (Horizon > 0f)
                {
                    float BlockedAdjustment;

                    if (Horizon > 0.74f)
                    {
                        BlockedAdjustment = 1f;
                    }
                    else
                    {
                        BlockedAdjustment = Horizon * 1.35f;
                    }

                    Blocked += BlockedAdjustment;
                }
            }

            float Cover = Blocked / 8f;
            float Open = 1f - Cover * 1.35f;
            if (Open < 0f)
            {
                Open = 0f;
            }

            return Floor + (1f - Floor) * Open;
        }

        static int StampOf(MapInfo Info)
        {
            int Key = 17;
            if (Info == null || Info.Heights == null || Info.MapMapContainer == null)
            {
                return Key;
            }

            Key = Key * 31 + Info.Heights.Revision;
            float X = Info.MapMapContainer.OffsetX;
            float Y = Info.MapMapContainer.OffsetY;
            float SpanX = Info.MapMapContainer.SpanX;
            float SpanY = Info.MapMapContainer.SpanY;
            Key = Key * 31 + RevisionAt(X - 8f, Y + SpanY * 0.5f);
            Key = Key * 31 + RevisionAt(X + SpanX + 8f, Y + SpanY * 0.5f);
            Key = Key * 31 + RevisionAt(X + SpanX * 0.5f, Y - 8f);
            Key = Key * 31 + RevisionAt(X + SpanX * 0.5f, Y + SpanY + 8f);
            return Key;
        }

        static int RevisionAt(float WorldX, float WorldY)
        {
            MapInfo Info = ChunkCross.At(WorldX, WorldY);
            if (Info == null || Info.Heights == null)
            {
                return 0;
            }

            return Info.Heights.Revision + 1;
        }

        static bool HeightAt(List<MapInfo> ListSampleMaps, float X, float Z, out float Height)
        {
            Height = 0f;
            MapInfo Info = ChunkCross.At(ListSampleMaps, X, Z);
            if (Info == null || Info.Heights == null || Info.MapMapContainer == null)
            {
                return false;
            }

            float SlopeX;
            float SlopeY;
            return Info.Heights.Sample(X - Info.MapMapContainer.OffsetX, Z - Info.MapMapContainer.OffsetY, out Height, out SlopeX, out SlopeY);
        }
    }
}
