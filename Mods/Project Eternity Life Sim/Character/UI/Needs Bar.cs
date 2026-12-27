using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct MotiveBar
    {
        public string Name;
        public string Short;
        public int Fill;
    }

    public static class Motives
    {
        public const int Full = 100;
        public const int RoomFull = 20;
        public const int Mess = 2;

        public static int Satisfaction(int Worse)
        {
            if (Worse < 0)
            {
                Worse = 0;
            }

            if (Worse > Full)
            {
                Worse = Full;
            }

            return Full - Worse;
        }

        public static int Happiness(PlayerCharacter Who)
        {
            return Happiness(Who, Room(Who));
        }

        static int Happiness(PlayerCharacter Who, int RoomSatisfaction)
        {
            if (Who == null)
            {
                return 0;
            }

            double SocialWeight = 1d;
            if (Who.AI.ListPersonality.Count > 0)
            {
                SocialWeight = 0d;
                foreach (Personality ActivePersonality in Who.AI.ListPersonality)
                {
                    float Weight = ActivePersonality.HappinessSocialWeight;
                    if (float.IsNaN(Weight) || float.IsInfinity(Weight) || Weight < 0f)
                    {
                        throw new System.InvalidOperationException("Personality Social happiness weight must be finite and non-negative.");
                    }

                    SocialWeight += Weight;
                }

                SocialWeight /= Who.AI.ListPersonality.Count;
            }

            double WeightedSatisfaction = Satisfaction(Who.Hunger) + Satisfaction(Who.Hygiene) + Satisfaction(Who.Sleep) + (Satisfaction(Who.Social) * SocialWeight) + Satisfaction(
                Who.Comfort) + Satisfaction(Who.Bladder) + Satisfaction(Who.Fun) + RoomSatisfaction;
            double TotalWeight = 7d + SocialWeight;
            return (int)System.Math.Round(WeightedSatisfaction / TotalWeight);
        }

        public static int Room(PlayerCharacter Who)
        {
            if (Who == null || Who.SharedMapContex == null)
            {
                return 0;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            BuildingZone Zone = BuildingZones.At(Here, Who.Position.X, Who.Position.Y);
            int Points = 0;
            if (Zone != null)
            {
                Points = RoomPoints(Who, Zone, Here);
            }

            Outlook Sky = new Outlook();
            bool Dry = false;
            NavMapGameManager World = Who.SharedMapContex.RootMapContainer;
            if (World != null && World.Clock != null && Here != null)
            {
                Dry = Climate.Roof(Who);
                Vector3 Shift = ChunkOrigin.Shift(Here);
                Sky = Forecast.Look(World, Who.Position.X + Shift.X, Who.Position.Y + Shift.Z);
            }

            return Scale(Forecast.Apply(Points, Sky, Dry));
        }

        public static bool Sheltered(MapInfo Chunk, float LocalX, float LocalY, int Floor)
        {
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return false;
            }

            LotWorld Lots;

            if (Chunk.Lots != null)
            {
                Lots = Chunk.Lots;
            }
            else
            {
                Lots = WorldStream.Lots;
            }
            BuildingZone Lot;
            if (Lots == null)
            {
                Lot = null;
            }
            else
            {
                Lot = Lots.At(Chunk.MapMapContainer.OffsetX + LocalX, Chunk.MapMapContainer.OffsetY + LocalY);
            }
            ZoneFootprint Foot;
            if (Lot == null)
            {
                Foot = null;
            }
            else
            {
                Foot = Lot.Foot(Chunk);
            }
            // Asked at every step of everyone: the room is only searched under a roof, a lot can be as large as a country.
            if (Foot == null || !HasRoof(Chunk, LocalX, LocalY, Floor))
            {
                return false;
            }

            float Tile = TileOf(Chunk);
            RoomCells Area = Flood(Foot, Tile);
            int Id;
            return Area.TryClosed(Key(Cell(LocalX, Tile), Cell(LocalY, Tile)), out Id);
        }

        static bool HasRoof(MapInfo Chunk, float LocalX, float LocalY, int Floor)
        {
            MapInfo.PieceSelection Selection = Chunk.SelectPieces(new Vector3(LocalX, LocalY, 0f));
            int Above = Floor + 1;
            for (int B = 0; B < Selection.Buildings.Count; B++)
            {
                BuildingItem Box = Selection.Buildings[B];
                if (Box != null && Box.Kind == BuildingKind.Floor && Box.Floor == Above && Box.FootprintContains(Selection.Point.X, Selection.Point.Y))
                {
                    return true;
                }
            }

            return false;
        }

        static int RoomPoints(PlayerCharacter Who, BuildingZone Zone, MapInfo Here)
        {
            float Tile = TileOf(Here);
            ZoneFootprint Standing = Zone.Foot(Here);
            RoomCells HereRoom = Flood(Standing, Tile);
            long At = Key(Cell(Who.Position.X, Tile), Cell(Who.Position.Y, Tile));
            int Id;
            int Points = 0;
            if (HereRoom.TryClosed(At, out Id))
            {
                Points = Sum(Zone, Standing, Tile, HereRoom, Id);
            }
            else
            {
                for (int F = 0; F < Zone.Footprints.Count; F++)
                {
                    Points += Sum(Zone, Zone.Footprints[F], Tile, null, -1);
                }
            }

            return Points;
        }

        public static int Contribution(FurnitureItem Box)
        {
            if (Box == null)
            {
                return 0;
            }

            if (IsMess(Box.Interaction))
            {
                return -Mess;
            }

            CatalogItem Card = BuildCatalog.Find(Box.Interaction);
            if (Card != null && Card.Page == CatalogPage.Decorative)
            {
                return Card.Room;
            }

            return 0;
        }

        static int Sum(BuildingZone Zone, ZoneFootprint Foot, float Tile, RoomCells Room, int Id)
        {
            if (Zone == null || Foot == null || Foot.Chunk == null)
            {
                return 0;
            }

            if (Room == null)
            {
                Room = Flood(Foot, Tile);
            }

            int Points = 0;
            if (Zone.Structure != null)
            {
                foreach (FurnitureItem ActiveFurniture in Zone.Structure.Furniture)
                {
                    double WorldX = Zone.Structure.OriginX + ActiveFurniture.Position.X;
                    double WorldY = Zone.Structure.OriginY + ActiveFurniture.Position.Y;
                    if (!Zone.ContainsWorld(WorldX, WorldY))
                    {
                        continue;
                    }

                    float LocalX = (float)(WorldX - Foot.Chunk.MapMapContainer.OffsetX);
                    float LocalY = (float)(WorldY - Foot.Chunk.MapMapContainer.OffsetY);
                    long At = Key(Cell(LocalX, Tile), Cell(LocalY, Tile));
                    int BoxId;
                    bool Known = Room.Component.TryGetValue(At, out BoxId);
                    if (Id >= 0 && (!Known || BoxId != Id))
                    {
                        continue;
                    }

                    if (Id < 0 && Known && Room.Closed.Contains(BoxId))
                    {
                        continue;
                    }

                    Points += Contribution(ActiveFurniture);
                }
            }

            return Points;
        }

        internal static HashSet<Point> PrivacyRoom(MapInfo Chunk, FurnitureItem Furniture, Vector3 Position, out float Tile)
        {
            Tile = TileOf(Chunk);
            LifeSimMap Map;

            if (Chunk != null)
            {
                if (Chunk.MapMapContainer != null)
                {
                    Map = Chunk.MapMapContainer.ActiveMap;
                }
                else
                {
                    Map = null;
                }
            }
            else
            {
                Map = null;
            }
            Vector3 Min = Vector3.Zero;
            Vector3 Max;
            if (Map == null)
            {
                Max = Vector3.Zero;
            }
            else
            {
                Max = new Vector3(Map.MapSize.X * Tile, Map.MapSize.Y * Tile, 0f);
            }
            if (Furniture.Structure != null)
            {
                BoundingBox Bounds = Furniture.Structure.Bounds;
                Vector2 Origin = StructureWorld.OriginOf(Chunk);
                Min = new Vector3(Bounds.Min.X - Origin.X - Tile, Bounds.Min.Y - Origin.Y - Tile, 0f);
                Max = new Vector3(Bounds.Max.X - Origin.X + Tile, Bounds.Max.Y - Origin.Y + Tile, 0f);
            }

            if (Max.X <= Min.X || Max.Y <= Min.Y)
            {
                return null;
            }

            ZoneFootprint Foot = new ZoneFootprint(null) { Chunk = Chunk, Min = Min, Max = Max };
            RoomCells Area = Flood(Foot, Tile, BuildFloor.Index(Position.Z));
            if (!Area.TryClosed(Key(Cell(Position.X, Tile), Cell(Position.Y, Tile)), out int Id))
            {
                return null;
            }

            HashSet<Point> Cells = new HashSet<Point>();
            foreach (KeyValuePair<long, int> AreaCellEntry in Area.Component)
            {
                if (AreaCellEntry.Value == Id)
                {
                    Split(AreaCellEntry.Key, out int X, out int Y);
                    Cells.Add(new Point(X, Y));
                }
            }

            return Cells;
        }

        static RoomCells Flood(ZoneFootprint Foot, float Tile, int? Floor = null)
        {
            RoomCells Area = new RoomCells();
            if (Foot == null || Foot.Chunk == null || Tile <= 0f)
            {
                return Area;
            }

            int X0 = (int)System.Math.Floor(Foot.Min.X / Tile);
            int Y0 = (int)System.Math.Floor(Foot.Min.Y / Tile);
            int X1 = (int)System.Math.Ceiling(Foot.Max.X / Tile) - 1;
            int Y1 = (int)System.Math.Ceiling(Foot.Max.Y / Tile) - 1;
            if (X1 < X0 || Y1 < Y0)
            {
                return Area;
            }

            HashSet<long> Walls = new HashSet<long>();
            if (Floor.HasValue)
            {
                MarkPrivacyWalls(Foot, Tile, Floor.Value, Walls);
            }
            else
            {
                MarkWalls(Foot, Tile, Walls);
            }

            LifeSimMap SelectedMap;

            if (Foot.Chunk.MapMapContainer == null)
            {
                SelectedMap = null;
            }
            else
            {
                SelectedMap = Foot.Chunk.MapMapContainer.ActiveMap;
            }

            int? Floor2 = Floor;

            int FloorOrDefault;

            if (Floor2 != null)
            {
                FloorOrDefault = Floor2.Value;
            }
            else
            {
                FloorOrDefault = 0;
            }

            MarkTerrain(SelectedMap, X0, Y0, X1, Y1, Walls, FloorOrDefault);
            HashSet<long> Seen = new HashSet<long>();
            int Next = 0;
            for (int Y = Y0; Y <= Y1; Y++)
            {
                for (int X = X0; X <= X1; X++)
                {
                    long Start = Key(X, Y);
                    if (Seen.Contains(Start) || Walls.Contains(Start))
                    {
                        continue;
                    }

                    List<long> ListComponent = new List<long>();
                    List<long> ListQueue = new List<long>();
                    ListQueue.Add(Start);
                    Seen.Add(Start);
                    bool Border = false;
                    for (int Q = 0; Q < ListQueue.Count; Q++)
                    {
                        int CX;
                        int CY;
                        Split(ListQueue[Q], out CX, out CY);
                        ListComponent.Add(ListQueue[Q]);
                        if (CX <= X0 || CX >= X1 || CY <= Y0 || CY >= Y1)
                        {
                            Border = true;
                        }

                        Push(ListQueue, Seen, Walls, CX - 1, CY, X0, Y0, X1, Y1, ref Border);
                        Push(ListQueue, Seen, Walls, CX + 1, CY, X0, Y0, X1, Y1, ref Border);
                        Push(ListQueue, Seen, Walls, CX, CY - 1, X0, Y0, X1, Y1, ref Border);
                        Push(ListQueue, Seen, Walls, CX, CY + 1, X0, Y0, X1, Y1, ref Border);
                    }

                    for (int C = 0; C < ListComponent.Count; C++)
                    {
                        Area.Component[ListComponent[C]] = Next;
                    }

                    if (!Border)
                    {
                        Area.Closed.Add(Next);
                    }

                    Next++;
                }
            }

            return Area;
        }

        static void Push(List<long> Queue, HashSet<long> Seen, HashSet<long> Walls, int X, int Y, int X0, int Y0, int X1, int Y1, ref bool Border)
        {
            if (X < X0 || X > X1 || Y < Y0 || Y > Y1)
            {
                Border = true;
                return;
            }

            long At = Key(X, Y);
            if (Walls.Contains(At) || Seen.Contains(At))
            {
                return;
            }

            Seen.Add(At);
            Queue.Add(At);
        }

        static void MarkWalls(ZoneFootprint Foot, float Tile, HashSet<long> Walls)
        {
            if (Foot.Lot == null || Foot.Lot.Structure == null)
            {
                return;
            }

            foreach (BuildingItem BoundaryPiece in Foot.Lot.Structure.Buildings)
            {
                if (BoundaryPiece == null || (BoundaryPiece.Kind != BuildingKind.Wall && BoundaryPiece.Kind != BuildingKind.Door && BoundaryPiece.Kind != BuildingKind.Window))
                {
                    continue;
                }

                float LocalX = BoundaryPiece.Position.X;
                float LocalY = BoundaryPiece.Position.Y;
                if (BoundaryPiece.Structure != null && Foot.Chunk.MapMapContainer != null)
                {
                    LocalX = (float)(BoundaryPiece.Structure.OriginX + BoundaryPiece.Position.X - Foot.Chunk.MapMapContainer.OffsetX);
                    LocalY = (float)(BoundaryPiece.Structure.OriginY + BoundaryPiece.Position.Y - Foot.Chunk.MapMapContainer.OffsetY);
                }

                if (Foot.Lot != null && !Foot.Lot.Contains(Foot.Chunk, LocalX, LocalY))
                {
                    continue;
                }

                float HalfW;
                if (BoundaryPiece.Width > 0f)
                {
                    HalfW = BoundaryPiece.Width * 0.5f;
                }
                else
                {
                    HalfW = Tile * 0.5f;
                }
                float HalfL;
                if (BoundaryPiece.Length > 0f)
                {
                    HalfL = BoundaryPiece.Length * 0.5f;
                }
                else
                {
                    HalfL = Tile * 0.5f;
                }
                int X0 = Cell(LocalX - HalfW + 0.01f, Tile);
                int X1 = Cell(LocalX + HalfW - 0.01f, Tile);
                int Y0 = Cell(LocalY - HalfL + 0.01f, Tile);
                int Y1 = Cell(LocalY + HalfL - 0.01f, Tile);
                for (int Y = Y0; Y <= Y1; Y++)
                {
                    for (int X = X0; X <= X1; X++)
                    {
                        Walls.Add(Key(X, Y));
                    }
                }
            }
        }

        static void MarkPrivacyWalls(ZoneFootprint Foot, float Tile, int Floor, HashSet<long> Walls)
        {
            List<Structure> ListStructures = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Foot.Chunk, Foot.Min.X, Foot.Min.Y, Foot.Max.X, Foot.Max.Y, ListStructures, ListGroups);
            foreach (PieceGroup ActiveGroup in ListGroups)
            {
                foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                {
                    if (ActiveBuilding == null || ActiveBuilding.Floor != Floor || (ActiveBuilding.Kind != BuildingKind.Wall && ActiveBuilding.Kind != BuildingKind.Door
                        && ActiveBuilding.Kind != BuildingKind.Window))
                    {
                        continue;
                    }

                    Vector3 Center = ActiveBuilding.Position - ActiveGroup.Shift;
                    float Radius = (ActiveBuilding.Width + ActiveBuilding.Length) * 0.5f;
                    for (int Y = Cell(Center.Y - Radius, Tile); Y <= Cell(Center.Y + Radius, Tile); Y++)
                    {
                        for (int X = Cell(Center.X - Radius, Tile); X <= Cell(Center.X + Radius, Tile); X++)
                        {
                            Vector3 Point = new Vector3((X + 0.5f) * Tile, (Y + 0.5f) * Tile, 0f) + ActiveGroup.Shift;
                            float Along;
                            float Across;
                            ActiveBuilding.MapToLocal(Point.X, Point.Y, out Along, out Across);
                            float Pad = Tile * 0.5f - 0.01f;
                            if (System.Math.Abs(Along) <= ActiveBuilding.Width * 0.5f + Pad && System.Math.Abs(Across) <= ActiveBuilding.Length * 0.5f + Pad)
                            {
                                Walls.Add(Key(X, Y));
                            }
                        }
                    }
                }
            }
        }

        static void MarkTerrain(LifeSimMap Map, int X0, int Y0, int X1, int Y1, HashSet<long> Walls, int Floor = 0)
        {
            if (Map == null || Map.LayerManager == null || Map.LayerManager.ListLayer.Count == 0 || Map.MapSize.X <= 0)
            {
                return;
            }

            if (Floor < 0 || Floor >= Map.LayerManager.ListLayer.Count)
            {
                return;
            }

            MapLayer Layer = Map.LayerManager.ListLayer[Floor];
            if (Layer.ArrayTerrain == null)
            {
                return;
            }

            for (int Y = Y0; Y <= Y1; Y++)
            {
                for (int X = X0; X <= X1; X++)
                {
                    if (X < 0 || Y < 0 || X >= Map.MapSize.X || Y >= Map.MapSize.Y)
                    {
                        continue;
                    }

                    if (Layer.ArrayTerrain[X, Y].TerrainTypeIndex == UnitStats.TerrainWallIndex)
                    {
                        Walls.Add(Key(X, Y));
                    }
                }
            }
        }

        static void Split(long Packed, out int X, out int Y)
        {
            X = (int)(Packed >> 32);
            Y = (int)Packed;
        }

        static int Scale(int Points)
        {
            if (Points <= 0)
            {
                return 0;
            }

            int Shown = Points * (Full / RoomFull);
            if (Shown > Full)
            {
                Shown = Full;
            }

            return Shown;
        }

        static bool IsMess(string Name)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return false;
            }

            if (Name.IndexOf("Trash Can", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            return Name.IndexOf("Litter", System.StringComparison.OrdinalIgnoreCase) >= 0 || Name.IndexOf("Trash", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static float TileOf(MapInfo Chunk)
        {
            LifeSimMap Map;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Chunk.MapMapContainer.ActiveMap;
            }
            if (Map != null && Map.TileSize.X > 0)
            {
                return Map.TileSize.X;
            }

            return 32f;
        }

        static int Cell(float Local, float Tile)
        {
            return (int)System.Math.Floor(Local / Tile);
        }

        static long Key(int X, int Y)
        {
            return ((long)X << 32) | (uint)Y;
        }

        public static MotiveBar[] Bars(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return new MotiveBar[]
                {
                    Named("Hunger", "Hun", 0),
                    Named("Hygiene", "Hyg", 0),
                    Named("Energy", "Nrg", 0),
                    Named("Social", "Soc", 0),
                    Named("Comfort", "Com", 0),
                    Named("Bladder", "Bld", 0),
                    Named("Fun", "Fun", 0),
                    Named("Room", "Room", 0),
                    Named("Happiness", "Happy", 0),
                };
            }

            int RoomSatisfaction = Room(Who);
            return new MotiveBar[]
            {
                Named("Hunger", "Hun", Satisfaction(Who.Hunger)),
                Named("Hygiene", "Hyg", Satisfaction(Who.Hygiene)),
                Named("Energy", "Nrg", Satisfaction(Who.Sleep)),
                Named("Social", "Soc", Satisfaction(Who.Social)),
                Named("Comfort", "Com", Satisfaction(Who.Comfort)),
                Named("Bladder", "Bld", Satisfaction(Who.Bladder)),
                Named("Fun", "Fun", Satisfaction(Who.Fun)),
                Named("Room", "Room", RoomSatisfaction),
                Named("Happiness", "Happy", Happiness(Who, RoomSatisfaction)),
            };
        }

        static MotiveBar Named(string Name, string Short, int Fill)
        {
            MotiveBar Bar = new MotiveBar();
            Bar.Name = Name;
            Bar.Short = Short;
            Bar.Fill = Fill;
            return Bar;
        }

        class RoomCells
        {
            public Dictionary<long, int> Component;
            public HashSet<int> Closed;

            public RoomCells()
            {
                Component = new Dictionary<long, int>();
                Closed = new HashSet<int>();
            }


            public bool TryClosed(long At, out int Id)
            {
                if (!Component.TryGetValue(At, out Id))
                {
                    Id = -1;
                    return false;
                }

                return Closed.Contains(Id);
            }
        }
    }

    public static class NeedsBar
    {
        static readonly Color Panel;
        static readonly Color Edge;
        static readonly Color Green;
        static readonly Color Red;
        static readonly Color Outline;
        static readonly Color Ring;

        static NeedsBar()
        {
            Panel = new Color(72, 88, 132, 214);
            Edge = new Color(168, 186, 220, 230);
            Green = new Color(42, 186, 58);
            Red = new Color(196, 38, 42);
            Outline = new Color(18, 22, 36, 230);
            Ring = new Color(36, 48, 92, 240);
        }


        public static void Draw(CustomSpriteBatch g, PlayerCharacter Who)
        {
            Texture2D Pixel = GameScreen.sprPixel;
            if (g == null || Pixel == null)
            {
                return;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            int Margin = 18;
            int Height = 112;
            if (Height > Pane.Height / 3)
            {
                Height = Pane.Height / 3;
            }

            Rectangle Bar = new Rectangle(Margin, Pane.Height - Height - 12, Pane.Width - Margin * 2, Height);
            if (Bar.Width < 80 || Bar.Height < 48)
            {
                return;
            }

            Rounded(g, Pixel, new Rectangle(Bar.X - 2, Bar.Y - 2, Bar.Width + 4, Bar.Height + 4), 22, Edge);
            Rounded(g, Pixel, Bar, 20, Panel);

            int Face = Bar.Height - 28;
            if (Face > 78)
            {
                Face = 78;
            }

            int FaceX = Bar.X + 16 + Face / 2;
            int FaceY = Bar.Y + Bar.Height / 2;
            Disc(g, Pixel, FaceX, FaceY, Face / 2 + 4, Ring);
            Disc(g, Pixel, FaceX, FaceY, Face / 2, new Color(120, 140, 180, 255));
            Texture2D Portrait;
            if (Who == null)
            {
                Portrait = null;
            }
            else
            {
                Texture2D SpriteUnit2 = Who.SpriteUnit;

                Texture2D SpriteUnitOrDefault;

                if (SpriteUnit2 != null)
                {
                    SpriteUnitOrDefault = SpriteUnit2;
                }
                else
                {
                    SpriteUnitOrDefault = Who.SpriteMap;
                }

                Portrait = (SpriteUnitOrDefault);
            }
            if (Portrait != null)
            {
                int Side = Face - 8;
                g.Draw(Portrait, new Rectangle(FaceX - Side / 2, FaceY - Side / 2, Side, Side), Color.White);
            }

            MotiveBar[] ArrayBars = Motives.Bars(Who);
            int Start = FaceX + Face / 2 + 22;
            int End = Bar.Right - 16;
            int Span = End - Start;
            if (Span < ArrayBars.Length * 12)
            {
                return;
            }

            int Slot = Span / ArrayBars.Length;
            int MeterW;
            if (Slot > 36)
            {
                MeterW = 16;
            }
            else
            {
                MeterW = 12;
            }
            int MeterH = Bar.Height - 40;
            if (MeterH < 24)
            {
                MeterH = 24;
            }

            int MeterTop = Bar.Y + 10;
            SpriteFont Font = TextHelper.fntShadowFont;
            for (int B = 0; B < ArrayBars.Length; B++)
            {
                int Center = Start + Slot * B + Slot / 2;
                Meter(g, Pixel, Center - MeterW / 2, MeterTop, MeterW, MeterH, ArrayBars[B].Fill);
                if (Font == null)
                {
                    continue;
                }

                string Label = ArrayBars[B].Name;
                if (Font.MeasureString(Label).X > Slot - 4)
                {
                    Label = ArrayBars[B].Short;
                }

                TextHelper.DrawTextMiddleAligned(g, Label, new Vector2(Center, MeterTop + MeterH + 4), Color.White);
            }
        }

        static void Meter(CustomSpriteBatch g, Texture2D Pixel, int X, int Y, int W, int H, int Fill)
        {
            if (Fill < 0)
            {
                Fill = 0;
            }

            if (Fill > Motives.Full)
            {
                Fill = Motives.Full;
            }

            Rounded(g, Pixel, new Rectangle(X - 2, Y - 2, W + 4, H + 4), W / 2 + 2, Outline);
            int GreenRows = H * Fill / Motives.Full;
            int Radius = W / 2;
            for (int R = 0; R < H; R++)
            {
                int SelectedRow;

                if (R < Radius)
                {
                    SelectedRow = R;
                }
                else
                {
                    int InsetAdjustment;
                    if (R >= H - Radius)
                    {
                        InsetAdjustment = H - 1 - R;
                    }
                    else
                    {
                        InsetAdjustment = Radius;
                    }
                
                    SelectedRow = (InsetAdjustment);
                }

                int Inset = Cap(Radius, SelectedRow);
                int Width = W - Inset * 2;
                if (Width <= 0)
                {
                    continue;
                }

                bool Satisfied = H - 1 - R < GreenRows;
                Color Selectedcolor;

                if (Satisfied)
                {
                    Selectedcolor = Green;
                }
                else
                {
                    Selectedcolor = Red;
                }

                g.Draw(Pixel, new Rectangle(X + Inset, Y + R, Width, 1), Selectedcolor);
            }
        }

        static void Disc(CustomSpriteBatch g, Texture2D Pixel, int CenterX, int CenterY, int Radius, Color Color)
        {
            for (int R = -Radius; R <= Radius; R++)
            {
                int Half = (int)System.Math.Sqrt(Radius * Radius - R * R);
                g.Draw(Pixel, new Rectangle(CenterX - Half, CenterY + R, Half * 2, 1), Color);
            }
        }

        static void Rounded(CustomSpriteBatch g, Texture2D Pixel, Rectangle Box, int Radius, Color Color)
        {
            if (Radius > Box.Width / 2)
            {
                Radius = Box.Width / 2;
            }

            if (Radius > Box.Height / 2)
            {
                Radius = Box.Height / 2;
            }

            if (Radius < 1)
            {
                g.Draw(Pixel, Box, Color);
                return;
            }

            g.Draw(Pixel, new Rectangle(Box.X, Box.Y + Radius, Box.Width, Box.Height - Radius * 2), Color);
            for (int R = 0; R < Radius; R++)
            {
                int Inset = Cap(Radius, R);
                g.Draw(Pixel, new Rectangle(Box.X + Inset, Box.Y + R, Box.Width - Inset * 2, 1), Color);
                g.Draw(Pixel, new Rectangle(Box.X + Inset, Box.Bottom - 1 - R, Box.Width - Inset * 2, 1), Color);
            }
        }

        static int Cap(int Radius, int Row)
        {
            float FromCenter = Radius - Row - 0.5f;
            float Inside = Radius * Radius - FromCenter * FromCenter;
            if (Inside < 0f)
            {
                Inside = 0f;
            }

            return (int)System.Math.Ceiling(Radius - System.Math.Sqrt(Inside));
        }
    }
}
