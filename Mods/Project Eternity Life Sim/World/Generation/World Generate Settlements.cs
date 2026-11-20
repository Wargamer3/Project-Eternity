using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class WorldGenerator
    {
        const float HouseSpacing = 272f;
        const float StreetGap = 128f;

        void BuildCities()
        {
            RoadRibbon.Clear();
            TownBook Book = new TownBook();
            Book.WorldIndex = Slot.Index;
            List<Vector2> ListSites = new List<Vector2>();
            int Towns = 12;
            float Keep = TownKeep();
            int Margin = Math.Max(4, (int)Math.Ceiling(Keep / Slot.Spacing));
            int Span = Global - Margin * 2;
            if (Span < 1)
            {
                Span = 1;
            }

            for (int S = 0; S < Towns * 200 && ListSites.Count < Towns; S++)
            {
                int X = Margin + (Hash(S, 3) % Span);
                int Z = Margin + (Hash(S, 9) % Span);
                float Slope = SlopeAt(X, Z);
                if (!ClearOfWater(X, Z, Keep))
                {
                    continue;
                }

                float Elevation = Ocean.Level + (Heights[X, Z] - Ocean.Level) / Slot.ElevationScale;
                if (Elevation < Ocean.Level + 3f || Elevation > 36f || Slope > 0.42f || Moisture[X, Z] > 0.82f)
                {
                    continue;
                }

                Vector2 Site = new Vector2(ToWorld(X), ToWorld(Z));
                bool Far = true;
                for (int I = 0; I < ListSites.Count; I++)
                {
                    if (Vector2.Distance(ListSites[I], Site) < Slot.ChunkSize * 5f)
                    {
                        Far = false;
                        break;
                    }
                }

                if (Far)
                {
                    ListSites.Add(Site);
                }
            }

            List<Edge> ListEdges = Delaunay.Edges(ListSites);
            if (ListEdges.Count == 0)
            {
                for (int S = 0; S < ListSites.Count; S++)
                {
                    int Near = -1;
                    float Best = float.MaxValue;
                    for (int J = 0; J < ListSites.Count; J++)
                    {
                        if (S == J)
                        {
                            continue;
                        }

                        float Distance = Vector2.DistanceSquared(ListSites[S], ListSites[J]);
                        if (Distance < Best)
                        {
                            Best = Distance;
                            Near = J;
                        }
                    }

                    if (Near > S)
                    {
                        Edge Fallback = new Edge();
                        Fallback.A = S;
                        Fallback.B = Near;
                        Fallback.Length = (float)Math.Sqrt(Best);
                        ListEdges.Add(Fallback);
                    }
                }
            }

            List<Edge> ListRoads = Spanning.Keep(ListEdges, ListSites.Count);
            List<float>[] ArrayMouths = new List<float>[ListSites.Count];
            for (int S = 0; S < ListSites.Count; S++)
            {
                ArrayMouths[S] = new List<float>();
            }

            for (int R = 0; R < ListRoads.Count; R++)
            {
                Vector2 Delta = ListSites[ListRoads[R].B] - ListSites[ListRoads[R].A];
                float Angle = (float)Math.Atan2(Delta.X, -Delta.Y);
                ArrayMouths[ListRoads[R].A].Add(Angle);
                ArrayMouths[ListRoads[R].B].Add(Angle + (float)Math.PI);
            }

            bool[] ArrayUsed = new bool[12];
            int Spin = Hash(Seed, 23);
            float[] ArrayReach = new float[ListSites.Count];
            for (int S = 0; S < ListSites.Count; S++)
            {
                int Tier = (Spin + S * 5) % 12;
                int Guard = 0;
                while (ArrayUsed[Tier] && Guard < 12)
                {
                    Tier = (Tier + 1) % 12;
                    Guard++;
                }

                ArrayUsed[Tier] = true;
                int Houses;
                int Works;
                TownSize(Tier, out Houses, out Works);
                float Heading;
                if (ArrayMouths[S].Count > 0)
                {
                    Heading = ArrayMouths[S][0];
                }
                else
                {
                    Heading = (Hash(Seed, S + 11) % 628) / 100f;
                }
                ArrayReach[S] = StampCity(Book, S, ListSites[S], Houses, Works, Heading, ArrayMouths[S]);
            }

            for (int R = 0; R < ListRoads.Count; R++)
            {
                StampRoad(ListSites[ListRoads[R].A], ListSites[ListRoads[R].B], ArrayReach[ListRoads[R].A], ArrayReach[ListRoads[R].B]);
                Book.Link(ListRoads[R].A, ListRoads[R].B);
            }

            Book.Save(Slot.CitiesPath);
            RoadRibbon.Write(Slot);
        }

        static void TownSize(int Tier, out int Houses, out int Works)
        {
            switch (Tier)
            {
                case 0: Houses = 2; Works = 0; break;

                case 1: Houses = 3; Works = 0; break;

                case 2: Houses = 3; Works = 1; break;

                case 3: Houses = 4; Works = 1; break;

                case 4: Houses = 5; Works = 1; break;

                case 5: Houses = 6; Works = 1; break;

                case 6: Houses = 6; Works = 2; break;

                case 7: Houses = 7; Works = 2; break;

                case 8: Houses = 8; Works = 2; break;

                case 9: Houses = 8; Works = 3; break;

                case 10: Houses = 10; Works = 3; break;

                default: Houses = 10; Works = 4; break;
            }
        }

        float StampCity(TownBook Book, int Index, Vector2 Site, int Houses, int Works, float Heading, List<float> Mouths)
        {
            Vector2 Along = new Vector2((float)Math.Sin(Heading), (float)-Math.Cos(Heading));
            Vector2 Side = new Vector2(Along.Y, -Along.X);
            bool Street = Houses >= 5;
            string Root = Path.Combine(WorldSlot.ModelsRoot(), "Medieval Village Pack");
            string Props = Path.Combine(Root, "Props");
            string[] ArrayWorkNames = new string[] { "Inn", "Blacksmith", "Mill", "Stable", "Sawmill", "Bell_Tower" };
            int WorkShift = Hash(Seed, Index + 8) % ArrayWorkNames.Length;
            List<Vector2> ListSpots = new List<Vector2>();
            List<float> ListFaces = new List<float>();
            List<string> ListModels = new List<string>();
            if (Street)
            {
                LayStreet(Site, Along, Side, Houses, Works, WorkShift, ArrayWorkNames, Root, ListSpots, ListFaces, ListModels);
            }
            else
            {
                LayRing(Site, Index, Houses, Works, WorkShift, ArrayWorkNames, Root, ListSpots, ListFaces, ListModels);
            }

            float Furthest = 80f;
            for (int S = 0; S < ListSpots.Count; S++)
            {
                Furthest = Math.Max(Furthest, Vector2.Distance(Site, ListSpots[S]));
            }

            Furthest += 70f;
            FlattenPad(Site.X, Site.Y, Furthest * 0.82f, Furthest + 36f);
            QuietForest(Site, Furthest + 48f);
            int Town = Book.AddTown(TownBook.TownName(Book.Towns.Count), Site.X, Site.Y, SampleWorld(Site.X, Site.Y), ChunkOf(Site.X), ChunkOf(Site.Y));
            Book.Towns[Town].Radius = Furthest + 36f;
            Structure[] ArrayBuildingStructures = new Structure[ListSpots.Count];
            for (int S = 0; S < ListSpots.Count; S++)
            {
                string Work = null;
                if (S >= Houses)
                {
                    Work = Path.GetFileNameWithoutExtension(ListModels[S]).Replace('_', ' ');
                }

                ArrayBuildingStructures[S] = StakeLot(Town, ListSpots[S], ListFaces[S], Work);
                if (S >= Houses)
                {
                    PlaceModel(ListSpots[S], ListModels[S], 4f, 56f, ListFaces[S], ArrayBuildingStructures[S]);
                    if (Work == "Blacksmith")
                    {
                        Vector2 Face = new Vector2((float)Math.Sin(ListFaces[S]), (float)-Math.Cos(ListFaces[S]));
                        PlaceMeters(ListSpots[S] + Face * (4f * PracticeMath.UnitsPerMeter), Path.Combine(WorldSlot.ModelsRoot(), "Town", "Anvil.glb"), 0.74f, 0.7f, 0.61f, ListFaces[S]);
                    }
                }
                else
                {
                    PlaceHouse(ListSpots[S], ListFaces[S], ArrayBuildingStructures[S], Hash(Seed, Index * 13 + S));
                }
            }

            Vector2 Well;
            if (Street)
            {
                Well = Site + Side * 48f;
            }
            else
            {
                Well = Site;
            }
            string Kit = Path.Combine(WorldSlot.ModelsRoot(), "Town");
            float Meter = PracticeMath.UnitsPerMeter;
            PlaceMeters(Well, Path.Combine(Kit, "Well.glb"), 2.24f, 3.09f, 1.99f, Heading);
            PlaceMeters(Well + Side * (2.2f * Meter), Path.Combine(Kit, "Barrel.glb"), 0.81f, 0.9f, 0.81f, Heading);
            if (Houses >= 3)
            {
                PlaceMeters(Well + Along * (3.2f * Meter), Path.Combine(Kit, "Bench.glb"), 2f, 0.48f, 0.48f, Heading);
                PlaceMeters(Well + Along * (3.2f * Meter) + Side * Meter, Path.Combine(Kit, "Brazier.glb"), 0.78f, 0.85f, 0.82f, Heading);
            }

            if (Houses >= 5)
            {
                PlaceMeters(Well - Along * (4.5f * Meter), Path.Combine(Kit, "Market Stall.glb"), 2.77f, 2.88f, 1.85f, Heading + (float)Math.PI);
                PlaceMeters(Well - Along * (4.5f * Meter) + Side * (1.6f * Meter), Path.Combine(Kit, "Crate.glb"), 1f, 1f, 1f, Heading);
                PlaceMeters(Well - Along * (2.2f * Meter), Path.Combine(Kit, "Oven.glb"), 1.95f, 1.75f, 1.82f, Heading);
            }

            if (Houses >= 8)
            {
                PlaceMeters(Well + Along * (3.2f * Meter) - Side * (2.4f * Meter), Path.Combine(Kit, "Cart.glb"), 1.65f, 0.98f, 2.73f, Heading);
                PlaceMeters(Well - Side * (3f * Meter), Path.Combine(Kit, "Lantern Post.glb"), 1.45f, 3.77f, 0.38f, Heading);
                PlaceMeters(Well + Along * Meter, Path.Combine(Kit, "Weapon Rack.glb"), 1.54f, 1.53f, 0.7f, Heading + (float)Math.PI);
            }

            PlacePier(Site, Furthest);

            if (Street)
            {
                LaySpan(Site - Along * Furthest, Site + Along * Furthest);
            }

            for (int M = 0; M < Mouths.Count; M++)
            {
                float Turn = Mouths[M];
                if (Street && Math.Abs(WrapAngle(Turn - Heading)) < 0.4f)
                {
                    continue;
                }

                if (Street && Math.Abs(WrapAngle(Turn - Heading - (float)Math.PI)) < 0.4f)
                {
                    continue;
                }

                Vector2 Way = new Vector2((float)Math.Sin(Turn), (float)-Math.Cos(Turn));
                float Inner;
                if (Street)
                {
                    Inner = 48f;
                }
                else
                {
                    Inner = Furthest * 0.38f;
                }
                LaySpan(Site + Way * Inner, Site + Way * Furthest);
            }

            Vector2 Keeper = Well + Along * 40f;
            Book.Admit(StarterAt(Index), Town, Keeper.X, Keeper.Y, true);
            int Extras = Math.Max(1, Houses / 2);
            for (int E = 0; E < Extras; E++)
            {
                float Sign;
                if (E % 2 == 0)
                {
                    Sign = 1f;
                }
                else
                {
                    Sign = -1f;
                }
                Vector2 At = Site + Along * ((52f + (E / 2) * 44f) * Sign);
                Book.Admit(TownBook.NeighborName(Hash(Seed, Index * 19 + E + 3)), Town, At.X, At.Y, false);
            }

            PaintDisc(Site, Furthest * 0.5f, new Color(86, 78, 64));
            return Furthest;
        }

        /// <summary>
        /// One lot per town building, turned to face the street. Works are public and named after their trade, houses are private.
        /// The town pad is already flat so the lot is graded at the ground under the building.
        /// </summary>
        Structure StakeLot(int Town, Vector2 Spot, float Face, string Work)
        {
            float Half = 80f;
            float DoorReach = 48f;
            if (Work == null)
            {
                Half = 176f;
                DoorReach = 24f;
            }

            BuildingZone Lot = new BuildingZone();
            Lot.Town = Town;
            Lot.OriginX = Spot.X;
            Lot.OriginY = Spot.Y;
            Lot.Rects.Add(new LotRect(Vector2.Zero, new Vector2(Half, Half), Face));
            Lot.Public = Work != null;
            if (Work != null)
            {
                Lot.Name = Work;
            }
            else
            {
                Lot.Name = "House";
            }
            Lot.Level = SampleWorld(Spot.X, Spot.Y);
            Lot.Graded = true;
            Vector2 Facing = new Vector2((float)Math.Sin(Face), (float)-Math.Cos(Face));
            Vector2 DoorAt = Spot + Facing * DoorReach;
            Lot.SetDoor(DoorAt.X, DoorAt.Y, SampleWorld(DoorAt.X, DoorAt.Y));
            Lots.Add(Lot, null);
            int ChunkX = ChunkOf(Spot.X);
            int ChunkZ = ChunkOf(Spot.Y);
            MapInfo Home = new MapInfo(new MapContainer(ChunkX + "_" + ChunkZ, null), null, null);
            Home.ChunkX = ChunkX;
            Home.ChunkZ = ChunkZ;
            ChunkFile.Place(Slot, Home);
            return Structures.Create(Lot, Home);
        }

        static string StarterAt(int Index)
        {
            string[] ArrayNames = new string[]
            {
                "Wren", "Ada", "Bea", "Cora", "Nell", "Ida", "Mae", "Ruth", "Lark", "Fern", "Joy", "Tess",
            };
            return ArrayNames[Math.Abs(Index) % ArrayNames.Length];
        }

        void LayRing(Vector2 Site, int Index, int Houses, int Works, int WorkShift, string[] WorkNames, string Root, List<Vector2> Spots, List<float> Faces, List<string> Models)
        {
            int Slots = Houses + Works;
            float Ring = HouseSpacing / (2f * (float)Math.Sin(Math.PI / Slots));
            float Spin = (Hash(Seed, Index + 4) % 1000) / 1000f * (float)(Math.PI * 2.0);
            for (int I = 0; I < Slots; I++)
            {
                float Turn = Spin + I * (float)(Math.PI * 2.0) / Slots;
                Vector2 Offset = new Vector2((float)Math.Sin(Turn), (float)-Math.Cos(Turn)) * Ring;
                Spots.Add(Site + Offset);
                Faces.Add((float)Math.Atan2(-Offset.X, Offset.Y));
                if (I >= Houses)
                {
                    Models.Add(Path.Combine(Root, WorkNames[(WorkShift + I - Houses) % WorkNames.Length] + ".fbx"));
                }
                else
                {
                    Models.Add(string.Empty);
                }
            }
        }

        void LayStreet(Vector2 Site, Vector2 Along, Vector2 Side, int Houses, int Works, int WorkShift, string[] WorkNames, string Root, List<Vector2> Spots, List<float> Faces, List<string> Models)
        {
            int Left = (Houses + 1) / 2;
            int Right = Houses / 2;
            float Lot = HouseSpacing;
            float Gap = StreetGap;
            float Mid = (Math.Max(Left, Right) - 1) * 0.5f;
            for (int I = 0; I < Houses; I++)
            {
                bool OnLeft = I < Left;
                int Slot;
                if (OnLeft)
                {
                    Slot = I;
                }
                else
                {
                    Slot = I - Left;
                }
                float AlongAt = (Slot - Mid) * Lot;
                float SideSign;
                if (OnLeft)
                {
                    SideSign = -1f;
                }
                else
                {
                    SideSign = 1f;
                }
                Spots.Add(Site + Along * AlongAt + Side * (Gap * SideSign));
                Vector2 FaceDir = Side * -SideSign;
                Faces.Add((float)Math.Atan2(FaceDir.X, -FaceDir.Y));
                Models.Add(string.Empty);
            }

            float End = Mid * Lot + HouseSpacing * 0.5f + 64f;
            for (int W = 0; W < Works; W++)
            {
                float AlongAtAdjustment;

                if (W % 2 == 0)
                {
                    AlongAtAdjustment = -1f;
                }
                else
                {
                    AlongAtAdjustment = 1f;
                }

                float AlongAt = (AlongAtAdjustment) * End;
                float SideSign;
                if ((W / 2) % 2 == 0)
                {
                    SideSign = -1f;
                }
                else
                {
                    SideSign = 1f;
                }
                Spots.Add(Site + Along * AlongAt + Side * (Gap * SideSign));
                float FaceDirAdjustment;

                if (AlongAt >= 0f)
                {
                    FaceDirAdjustment = -1f;
                }
                else
                {
                    FaceDirAdjustment = 1f;
                }

                Vector2 FaceDir = Along * (FaceDirAdjustment);
                Faces.Add((float)Math.Atan2(FaceDir.X, -FaceDir.Y));
                Models.Add(Path.Combine(Root, WorkNames[(WorkShift + W) % WorkNames.Length] + ".fbx"));
            }
        }

        void LaySpan(Vector2 From, Vector2 To)
        {
            float Length = Vector2.Distance(From, To);
            if (Length < 8f)
            {
                return;
            }

            int Steps = Math.Max(1, (int)Math.Round(Length / 32f));
            Vector2 Delta = To - From;
            float Angle = (float)Math.Atan2(Delta.X, -Delta.Y);
            string Model = Path.Combine(WorldSlot.ModelsRoot(), "Medieval Village Pack", "Props", "Path_Straight.fbx");
            List<Vector2> ListRun = new List<Vector2>();
            for (int I = 0; I <= Steps; I++)
            {
                Vector2 At = Vector2.Lerp(From, To, I / (float)Steps);
                PlaceModel(At, Model, 2f, 8f, Angle, null, "Paved Road");
                ListRun.Add(At);
            }

            RoadRibbon.Add(ListRun);
        }

        void StampRoad(Vector2 From, Vector2 To, float FromReach, float ToReach)
        {
            Vector2 Delta = To - From;
            float Length = Delta.Length();
            float Margin = FromReach + ToReach + 24f;
            if (Length < Margin)
            {
                return;
            }

            Vector2 Dir = Delta / Length;
            Vector2 Side = new Vector2(-Dir.Y, Dir.X);
            Vector2 At = From + Dir * (FromReach + 8f);
            Vector2 Goal = To - Dir * (ToReach + 8f);
            string Model = Path.Combine(WorldSlot.ModelsRoot(), "Medieval Village Pack", "Props", "Path_Straight.fbx");
            List<Vector2> ListRun = new List<Vector2>();
            int Guard = 0;
            while (Vector2.DistanceSquared(At, Goal) > 30f * 30f && Guard < 420)
            {
                Guard++;
                Vector2 Want = Goal - At;
                if (Want.LengthSquared() < 1f)
                {
                    break;
                }

                Want.Normalize();
                Vector2 Step = RoadStep(At, Want, Side);
                Vector2 Next = At + Step;
                if (!UnderWater(Next) && !UnderWater(At))
                {
                    float Angle = (float)Math.Atan2(Step.X, -Step.Y);
                    PlaceModel(Next, Model, 2f, 8f, Angle, null, "Dirt Road");
                    PaintMark(Next, new Color(60, 58, 54));
                    FlattenPad(Next.X, Next.Y, 8f, 22f);
                    ListRun.Add(Next);
                }
                else if (ListRun.Count >= 2)
                {
                    RoadRibbon.Add(ListRun);
                    ListRun = new List<Vector2>();
                }
                else
                {
                    ListRun.Clear();
                }

                At = Next;
            }

            RoadRibbon.Add(ListRun);
        }

        Vector2 RoadStep(Vector2 At, Vector2 Want, Vector2 Side)
        {
            const float Step = 32f;
            Vector2[] ArrayBend = new Vector2[]
            {
                Want,
                Normalize(Want + Side * 0.85f),
                Normalize(Want - Side * 0.85f),
                Normalize(Want + Side * 1.5f),
                Normalize(Want - Side * 1.5f),
            };
            for (int B = 0; B < ArrayBend.Length; B++)
            {
                Vector2 Next = At + ArrayBend[B] * Step;
                if (!UnderWater(Next) && SlopeAt(FromWorld(Next.X), FromWorld(Next.Y)) < 0.55f)
                {
                    return ArrayBend[B] * Step;
                }
            }

            return Want * Step;
        }

        static Vector2 Normalize(Vector2 Value)
        {
            if (Value.LengthSquared() < 0.0001f)
            {
                return new Vector2(0f, 1f);
            }

            Value.Normalize();
            return Value;
        }

        static float WrapAngle(float Angle)
        {
            while (Angle > (float)Math.PI)
            {
                Angle -= (float)(Math.PI * 2.0);
            }

            while (Angle < -(float)Math.PI)
            {
                Angle += (float)(Math.PI * 2.0);
            }

            return Angle;
        }

        void QuietForest(Vector2 Site, float Radius)
        {
            int MinX = ChunkOf(Site.X - Radius);
            int MaxX = ChunkOf(Site.X + Radius);
            int MinZ = ChunkOf(Site.Y - Radius);
            int MaxZ = ChunkOf(Site.Y + Radius);
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    if (!Holds(X, Z))
                    {
                        continue;
                    }

                    float CenterX = (X + 0.5f) * Slot.ChunkSize;
                    float CenterZ = (Z + 0.5f) * Slot.ChunkSize;
                    if (Vector2.Distance(Site, new Vector2(CenterX, CenterZ)) > Radius)
                    {
                        continue;
                    }

                    ChunkForest[Pack(X, Z)].Density = 0.08f;
                }
            }
        }

        void PaintDisc(Vector2 At, float Radius, Color Ink)
        {
            int CX = FromWorld(At.X);
            int CZ = FromWorld(At.Y);
            int Reach = Math.Max(1, (int)Math.Ceiling(Radius / Slot.Spacing));
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int X = CX + I;
                    int Z = CZ + D;
                    if (X < 0 || Z < 0 || X >= Global || Z >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Dist <= Radius)
                    {
                        Picture[Z * Global + X] = Ink;
                    }
                }
            }
        }

        void PlaceMeters(Vector2 At, string Model, float Wide, float Tall, float Deep, float Angle, Structure Owner = null)
        {
            float Scale = PracticeMath.UnitsPerMeter;
            PlaceModel(At, Model, Tall, Tall * Scale, Angle, Owner, null, default, BuildingKind.Floor, Wide * Scale, Deep * Scale, 0f);
        }

        void PlacePier(Vector2 Site, float Reach)
        {
            float Step = Slot.Spacing;
            if (Step < 16f)
            {
                Step = 16f;
            }

            string Town = Path.Combine(WorldSlot.ModelsRoot(), "Town");
            float Meter = PracticeMath.UnitsPerMeter;
            for (int I = 0; I < 8; I++)
            {
                float Turn = I * MathHelper.PiOver4;
                Vector2 Dir = new Vector2((float)Math.Sin(Turn), (float)-Math.Cos(Turn));
                Vector2 At = Site + Dir * Reach;
                for (int S = 0; S < 16; S++)
                {
                    Vector2 Next = At + Dir * Step;
                    if (UnderWater(Next) && !UnderWater(At))
                    {
                        float Angle = (float)Math.Atan2(Dir.X, -Dir.Y);
                        Vector2 Side = new Vector2(-Dir.Y, Dir.X);
                        PlaceMeters(At, Path.Combine(Town, "Quay.glb"), 4.95f, 3.35f, 1.72f, Angle);
                        PlaceMeters(At + Dir * (2.2f * Meter), Path.Combine(Town, "Gangplank.glb"), 1.15f, 0.34f, 4.2f, Angle);
                        PlaceMeters(At + Side * (2f * Meter), Path.Combine(Town, "Bollard.glb"), 1.22f, 1.03f, 0.81f, Angle);
                        return;
                    }

                    At = Next;
                }
            }
        }

        void PlaceModel(Vector2 At, string Model, float Meters, float Height, float Angle = 0f, Structure Owner = null, string Road = null, Vector3 ModelShift = default,
            BuildingKind Kind = BuildingKind.Floor, float Span = 32f, float Depth = 32f, float Lift = 0f)
        {
            int ChunkX = ChunkOf(At.X);
            int ChunkZ = ChunkOf(At.Y);
            if (Owner == null && !Holds(ChunkX, ChunkZ))
            {
                return;
            }

            float Ground = SampleWorld(At.X, At.Y) + Lift;
            BuildingItem Item = new BuildingItem();
            Item.Kind = Kind;
            Item.Interaction = Road;
            Item.Model = Model;
            Item.ModelMeters = Meters;
            Item.ModelShift = ModelShift;
            if (Owner == null)
            {
                Item.Position = new Vector3(At.X - ChunkX * Slot.ChunkSize, At.Y - ChunkZ * Slot.ChunkSize, Ground);
            }
            else
            {
                Item.Position = new Vector3((float)(At.X - Owner.OriginX), (float)(At.Y - Owner.OriginY), Ground);
            }
            Item.Width = Span;
            Item.Length = Depth;
            Item.Height = Height;
            Item.Angle = Angle;
            Item.Swatch = new Vector3(0.62f, 0.52f, 0.38f);
            if (Owner == null)
            {
                ChunkBuildings[Pack(ChunkX, ChunkZ)].Add(Item);
            }
            else
            {
                Structures.Add(Owner, Item);
            }
        }

        void PlaceHouse(Vector2 Spot, float Face, Structure Owner, int Salt)
        {
            string Root = Path.Combine(WorldSlot.ModelsRoot(), "House Parts");
            bool DoorLeft = (Salt & 1) == 0;
            float DoorX = -3.2f;
            float WindowX = 0f;
            if (!DoorLeft)
            {
                DoorX = 0f;
                WindowX = -3.2f;
            }

            float ChimneyX = 1.6f;
            if ((Salt & 2) == 0)
            {
                ChimneyX = -1.6f;
            }

            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Floor.glb"), Vector3.Zero, new Vector3(-3.04f, -0.34f, -4f), new Vector3(3.04f, 0f, 0f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Ceiling.glb"), Vector3.Zero, new Vector3(-3.1f, 2.85f, -3.59f), new Vector3(3.1f, 3.05f, -0.41f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall Door.glb"), new Vector3(DoorX, 0f, 0f), new Vector3(0f, 0f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), 0f, BuildingKind.Door);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall Window.glb"), new Vector3(WindowX, 0f, 0f), new Vector3(0f, 0.38f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 3.2.glb"), new Vector3(3.2f, 0f, -4f), new Vector3(0f, 0.38f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), MathHelper.Pi, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 3.2.glb"), new Vector3(0f, 0f, -4f), new Vector3(0f, 0.38f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), MathHelper.Pi, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 4.glb"), new Vector3(-3.2f, 0f, -4f), new Vector3(0f, 0.38f, -0.45f), new Vector3(4f, 3.22f, 0.05f), MathHelper.PiOver2, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 4.glb"), new Vector3(3.2f, 0f, 0f), new Vector3(0f, 0.38f, -0.45f), new Vector3(4f, 3.22f, 0.05f), -MathHelper.PiOver2, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation Door.glb"), new Vector3(DoorX, 0f, 0f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.34f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 3.2.glb"), new Vector3(WindowX, 0f, 0f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.02f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 3.2.glb"), new Vector3(3.2f, 0f, -4f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.02f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 3.2.glb"), new Vector3(0f, 0f, -4f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.02f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 4.glb"), new Vector3(-3.2f, 0f, -4f), new Vector3(0f, -0.8f, -0.34f), new Vector3(4f, 0.37f, 0.02f), MathHelper.PiOver2, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 4.glb"), new Vector3(3.2f, 0f, 0f), new Vector3(0f, -0.8f, -0.34f), new Vector3(4f, 0.37f, 0.02f), -MathHelper.PiOver2, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(-3.2f, 0f, 0f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(3.2f, 0f, 0f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(-3.2f, 0f, -4f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(3.2f, 0f, -4f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Gable.glb"), Vector3.Zero, new Vector3(-3.2f, 2.88f, -0.38f), new Vector3(3.2f, 5.68f, 0.04f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Gable.glb"), new Vector3(0f, 0f, -4f), new Vector3(-3.2f, 2.88f, -0.38f), new Vector3(3.2f, 5.68f, 0.04f), MathHelper.Pi, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Roof.glb"), Vector3.Zero, new Vector3(-3.77f, 2.68f, -4f), new Vector3(3.77f, 6.02f, 0f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Roof End.glb"), Vector3.Zero, new Vector3(-3.83f, 2.68f, -0.59f), new Vector3(3.83f, 6.02f, 0.05f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Roof End.glb"), new Vector3(0f, 0f, -4f), new Vector3(-3.83f, 2.68f, -0.59f), new Vector3(3.83f, 6.02f, 0.05f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Door.glb"), new Vector3(DoorX + 1.6f, 0f, 0.05f), new Vector3(-0.77f, 0f, -0.1f), new Vector3(0.77f, 2.55f, 0.21f), MathHelper.Pi, BuildingKind.Door);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Window.glb"), new Vector3(WindowX + 1.6f, 1f, 0f), new Vector3(-0.73f, 0.03f, -0.3f), new Vector3(0.73f, 1.65f, 0.13f), MathHelper.Pi, BuildingKind.Window);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Awning.glb"), new Vector3(0f, 2.55f, 0.05f), new Vector3(-2.05f, 0f, -1.76f), new Vector3(2.05f, 1.41f, 0.16f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Sign.glb"), new Vector3(DoorX + 2.7f, 1.8f, 0.2f), new Vector3(-0.08f, 0f, -1.04f), new Vector3(0.08f, 0.8f, 0.14f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Chimney.glb"), new Vector3(ChimneyX, 4.3f, -2f), new Vector3(-0.46f, 0f, -0.46f), new Vector3(0.46f, 1.75f, 0.46f), 0f, BuildingKind.Floor);
        }

        void PlacePart(Vector2 Spot, float Face, Structure Owner, string Model, Vector3 Origin, Vector3 Min, Vector3 Max, float Turn, BuildingKind Kind)
        {
            Vector3 Center = (Min + Max) * 0.5f;
            Vector3 Size = Max - Min;
            if (Size.Y < 0.01f)
            {
                return;
            }

            float Cos = (float)Math.Cos(Turn);
            float Sin = (float)Math.Sin(Turn);
            float HouseX = Origin.X + Center.X * Cos - Center.Z * Sin;
            float HouseZ = Origin.Z + Center.X * Sin + Center.Z * Cos;
            Vector2 Step = HousePoint(HouseX, HouseZ, Face);
            float Scale = PracticeMath.UnitsPerMeter;
            PlaceModel(Spot + Step * Scale, Model, Size.Y, Size.Y * Scale, Face + MathHelper.Pi + Turn, Owner, null, new Vector3(-Center.X, -Min.Y, -Center.Z), Kind, Size.X * Scale, Size.Z * Scale, (Origin.Y + Min.Y) * Scale);
        }

        static Vector2 HousePoint(float X, float Z, float Face)
        {
            float Sin = (float)Math.Sin(Face);
            float Cos = (float)Math.Cos(Face);
            return new Vector2(Z * Sin - X * Cos, -X * Sin - Z * Cos);
        }

        void PaintMark(Vector2 At, Color Ink)
        {
            int X = FromWorld(At.X);
            int Z = FromWorld(At.Y);
            Picture[Z * Global + X] = Ink;
        }

        static float TownKeep()
        {
            int Houses = 10;
            int Left = (Houses + 1) / 2;
            float Mid = (Math.Max(Left, Houses / 2) - 1) * 0.5f;
            float End = Mid * HouseSpacing + HouseSpacing * 0.5f + 64f;
            float Building = (float)Math.Sqrt(End * End + StreetGap * StreetGap);
            return Building + 70f + 36f;
        }

        void FlattenPad(float WorldX, float WorldY, float Hard, float Soft)
        {
            Hard = Math.Max(Hard, Slot.Spacing);
            Soft = Math.Max(Soft, Hard + Slot.Spacing);
            if (Soft < Hard + 1f)
            {
                Soft = Hard + 1f;
            }

            int CX = FromWorld(WorldX);
            int CZ = FromWorld(WorldY);
            float Height = Heights[CX, CZ];
            int Reach = Math.Max(1, (int)Math.Ceiling(Soft / Slot.Spacing));
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int NX = CX + I;
                    int NZ = CZ + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Dist > Soft || HoldsBank(NX, NZ))
                    {
                        continue;
                    }

                    if (Dist <= Hard)
                    {
                        Heights[NX, NZ] = Height;
                        continue;
                    }

                    float T = (Dist - Hard) / (Soft - Hard);
                    float Weight = (1f - T) * (1f - T);
                    Heights[NX, NZ] += (Height - Heights[NX, NZ]) * Weight;
                }
            }
        }

    }
}
