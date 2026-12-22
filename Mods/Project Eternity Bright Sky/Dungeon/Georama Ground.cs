using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's georama (CEditGround with its CEditPartsInfo): the building grids, every plot's part and progress, the parts standing (at most
    /// 128) and the villagers' wishes (request[]) the town's rules read from them. A river cell takes the piece its neighbours call for
    /// (SetRiverParts, as a road does), a bridge goes only on a straight river and turns with it, and taking it away leaves the straight
    /// river; Revision changes with every part placed, moved or re-tiled, for the screen to redraw.
    /// </summary>
    public class GeoramaGround
    {
        public const int MaximumPlacedCount = 128;
        public const int NoPlacement = -1;

        /// <summary>
        /// SV_GEORAMA_DATA.npc[20], the villagers' talk saves.
        /// </summary>
        public const int VillagerSaveCount = 20;

        /// <summary>
        /// The chip stock's cells (elem_data[town][128]) and an empty one.
        /// </summary>
        public const int ChipCount = 128;
        public const int NoChip = -1;

        /// <summary>
        /// SV_GRD_NPC.flags' bit: the player asked what the villager's home needs.
        /// </summary>
        public const int AskedHomeFlag = 2;

        /// <summary>
        /// CEditGround::Load: a saved place is read one unit further along X and Z, so that it falls well inside its cell.
        /// </summary>
        public const float LoadNudge = 1f;

        /// <summary>
        /// The developer's start (EditInit with gdata0.edt): the first 22 plots are found, with every element set.
        /// </summary>
        public const int DeveloperPlotCount = 22;

        private const int LayoutCountOffset = 0;
        private const int LayoutRecordOffset = 4;
        private const int LayoutRecordSize = 16;
        private const int RecordTurnOffset = 2;
        private const int RecordPositionOffset = 4;
        private const int LayoutHeaderSize = 8;

        /// <summary>
        /// MuskaRequest's strip in front of a house (GetRectDirParts(..., 2, 14)): the side the house faces, as deep as the grid.
        /// </summary>
        private const int FrontSide = 2;
        private const int FrontDepth = 14;
        private const int OasisMargin = 2;

        /// <summary>
        /// YellowRequest lights a part's connector only while it stands on the grid itself (position[1] below 1).
        /// </summary>
        private const float ConnectorMaximumHeight = 1f;

        public readonly GeoramaTown Town;
        public readonly GeoramaMapInfo MapInfo;
        public readonly List<GeoramaArea> ListArea;
        public readonly GeoramaPartState[] ArrayPartState;
        public readonly GeoramaPlacedPart[] ArrayPlaced;
        public readonly bool[] ArrayRequest;

        /// <summary>
        /// Whether each plot's parts show the town's connector object (YellowRequest's "setuzoku", draw_on 1 or 2), read before a wish whose
        /// part is not complete is dropped.
        /// </summary>
        public readonly bool[] ArrayConnectorShown;

        /// <summary>
        /// request_event_flag: the town's reward (program 131) has run, so leaving the building mode no longer starts it.
        /// </summary>
        public bool IsRequestEventSeen;
        public int Revision;

        /// <summary>
        /// The story's progress (the game int flag 0) as RequestCheck last read it: Norune's Dran windmill wish waits for 100.
        /// </summary>
        public int StoryProgress;

        /// <summary>
        /// The name given to Suzy's shop (the game int flag GeoramaTown.QueensShopNameFlag) as it is while building; 0 for none.
        /// </summary>
        public int QueensShopName;
        private const int NoruneWindmillStory = 100;
        private const int NoruneHouseLimit = 7;

        /// <summary>
        /// Matataki's river wish (request[16], the river's plot) and the cells around its 3 by 2 shop that must all be water.
        /// </summary>
        public const int MatatakiRiverPlot = 16;
        private const int MatatakiIslandCells = 14;
        private const int QueensRoadPlot = 13;

        /// <summary>
        /// _SET_CLIP_POINT (clip_plane): while an event runs, the parts standing farther than ClipDistance from ClipPoint are not drawn, as
        /// the Moon Factory's head scene keeps only the head; NoClip draws them all, as every event's end leaves it.
        /// </summary>
        public Vector3 ClipPoint;
        public float ClipDistance;
        public const float NoClip = -1f;

        /// <summary>
        /// area_visible: which of the town's grids show their parts, as EditAreaClip last left them.
        /// </summary>
        private readonly bool[] ArrayAreaShown;

        /// <summary>
        /// EditAreaClip's box around a grid: from 2 altitude steps under it to 32 above.
        /// </summary>
        private const float AreaBoxDepth = 2f;
        private const float AreaBoxHeight = 32f;

        /// <summary>
        /// How far ahead of an eye standing over no grid the grids' distances are taken from.
        /// </summary>
        private const float ClipLookDistance = 500f;

        /// <summary>
        /// Matataki's two banks, never shown together, and how far from the eye its parts are drawn.
        /// </summary>
        private const int MatatakiFirstBank = 0;
        private const int MatatakiSecondBank = 2;
        private const float MatatakiClipDistance = 1200f;

        /// <summary>
        /// How near one of Queens' grids other than the nearest must be to show.
        /// </summary>
        private const float QueensClipDistance = 600f;

        /// <summary>
        /// Each villager's talk counter (SV_GRD_NPC.talk_message: 0 never met, 1 met once, then the chat it is at) and flags (2: asked what its
        /// home needs, which shows its chips on the Atla board), by its number.
        /// </summary>
        public readonly int[] ArrayVillagerTalk;
        public readonly int[] ArrayVillagerFlags;

        /// <summary>
        /// The town's Atla chips not set in a part (elem_data[town], 128, -1 empty); the board shows the first 120.
        /// </summary>
        public readonly int[] ArrayChip;
        private readonly GeoramaShape[] ArrayPlotShape;
        private readonly DungeonScenePart[] ArrayPlotPart;
        private readonly DungeonScenePart[] ArrayRoadPart;
        private readonly DungeonScenePart[] ArrayRiverPart;

        public GeoramaGround(GeoramaTown Town, GeoramaMapInfo MapInfo, List<DungeonScenePart> ListScenePart)
        {
            this.Town = Town;
            this.MapInfo = MapInfo;
            ListArea = new List<GeoramaArea>();
            ArrayPartState = new GeoramaPartState[GeoramaMapInfo.PlotCount];
            ArrayPlaced = new GeoramaPlacedPart[MaximumPlacedCount];
            ArrayRequest = new bool[GeoramaMapInfo.PlotCount];
            ArrayConnectorShown = new bool[GeoramaMapInfo.PlotCount];
            ArrayPlotShape = new GeoramaShape[GeoramaMapInfo.PlotCount];
            ArrayPlotPart = new DungeonScenePart[GeoramaMapInfo.PlotCount];
            ArrayRoadPart = new DungeonScenePart[GeoramaArea.RoadPieceCount];
            ArrayRiverPart = new DungeonScenePart[GeoramaMapInfo.RiverPieceCount];
            IsRequestEventSeen = false;
            Revision = 0;
            ClipPoint = Vector3.Zero;
            ClipDistance = NoClip;
            ArrayAreaShown = new bool[GeoramaMapInfo.AreaCount];
            ShowAllAreas();
            ArrayVillagerTalk = new int[VillagerSaveCount];
            ArrayVillagerFlags = new int[VillagerSaveCount];
            ArrayChip = new int[ChipCount];
            for (int C = 0; C < ChipCount; ++C)
            {
                ArrayChip[C] = NoChip;
            }

            for (int V = 0; V < MapInfo.ListVillager.Count && V < GeoramaTown.VillagerCount; ++V)
            {
                string TownCharacter = Town.ArrayVillagerCharacter[V];
                if (TownCharacter.Length > 0 && MapInfo.ListVillager[V].CharacterName != TownCharacter)
                {
                    MapInfo.ListVillager[V] = MapInfo.ListVillager[V].WithCharacter(TownCharacter);
                }
            }

            for (int A = 0; A < MapInfo.ListArea.Count && A < GeoramaMapInfo.AreaCount; ++A)
            {
                ListArea.Add(new GeoramaArea(MapInfo.ListArea[A]));
                ListArea[A].SetRiverEnds(Town.GetRiverEnds(A));
            }

            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                ArrayPartState[P] = new GeoramaPartState();
                ArrayPartState[P].Stock = Town.ArrayPartData[P].Maximum;
                if (!MapInfo.ArrayPlotDefined[P])
                {
                    continue;
                }

                ArrayPlotPart[P] = DungeonScenePart.Find(ListScenePart, MapInfo.ArrayPlotName[P]);
                ArrayPlotShape[P] = MapInfo.ArrayPlotShape[P];
                if (ArrayPlotShape[P] == null && ArrayPlotPart[P] != null)
                {
                    ArrayPlotShape[P] = ArrayPlotPart[P].Shape;
                }
            }

            for (int R = 0; R < ArrayRoadPart.Length; ++R)
            {
                ArrayRoadPart[R] = DungeonScenePart.Find(ListScenePart, MapInfo.ArrayRoadPieceName[R]);
            }

            for (int R = 0; R < ArrayRiverPart.Length; ++R)
            {
                ArrayRiverPart[R] = DungeonScenePart.Find(ListScenePart, MapInfo.ArrayRiverPieceName[R]);
            }

            PlaceFixedRiverEnds();
        }

        /// <summary>
        /// CEditGround::Clear's Matataki block: the town lays a river on each of its fixed ends (the stock lent for it, and none of them counted).
        /// </summary>
        private void PlaceFixedRiverEnds()
        {
            int RiverPlot = MapInfo.GetRiverPlot();
            if (Town.ListFixedRiverEnd.Count == 0 || RiverPlot < 0 || !HasPlot(RiverPlot))
            {
                return;
            }

            GeoramaPartState State = ArrayPartState[RiverPlot];
            State.Stock += Town.ListFixedRiverEnd.Count;
            foreach (GeoramaRiverEnd ActiveEnd in Town.ListFixedRiverEnd)
            {
                if (ActiveEnd.AreaIndex >= ListArea.Count)
                {
                    continue;
                }

                GeoramaArea Area = ListArea[ActiveEnd.AreaIndex];
                Vector3 CellCenter = Area.Origin + new Vector3((ActiveEnd.Inside.X + 0.5f) * Area.UnitSize, 0f, (ActiveEnd.Inside.Y + 0.5f) * Area.UnitSize);
                SetMapParts(RiverPlot, CellCenter, 0);
            }

            State.Placed = 0;
            State.Stock -= Town.ListFixedRiverEnd.Count;
        }

        /// <summary>
        /// The water cell DrawWater lays on every river, bridge and pond cell (RIVER 7, Norune's e01c08), or null.
        /// </summary>
        public DungeonScenePart WaterCellPart
        {
            get
            {
                return ArrayRiverPart[GeoramaMapInfo.WaterCellPiece];
            }
        }

        /// <summary>
        /// _SGET_ATRA_PARTS_NUM: the plots of the 24 whose part was found.
        /// </summary>
        public int GetObtainedPlotCount()
        {
            int Count = 0;
            foreach (GeoramaPartState ActiveState in ArrayPartState)
            {
                if (ActiveState.IsObtained)
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// EdPartsObjectOnOff in a house's interior (mode EdInteriorJumpID + 1): the objects the plot's elements name for the interior of the
        /// house's MAPJUMP Link (names[Link + 1]) go into ListName, and those to hide into ListHidden: a plain name while its element is not
        /// set, a name after '-' while it is.
        /// </summary>
        public void GetInteriorObjects(int Plot, int Link, List<string> ListName, List<string> ListHidden)
        {
            if (Plot < 0 || Plot >= GeoramaMapInfo.PlotCount || Link < 0 || Link >= GeoramaElement.InteriorNameCount)
            {
                return;
            }

            GeoramaPartData Data = Town.ArrayPartData[Plot];
            for (int E = 0; E < GeoramaPartData.ElementCount; ++E)
            {
                GeoramaElement ActiveElement = Data.ArrayElement[E];
                if (!ActiveElement.HasObjects)
                {
                    continue;
                }

                bool IsEnabled = ArrayPartState[Plot].ArrayElementEnabled[E];
                foreach (string ObjectName in ActiveElement.ArrayInteriorObjectNames[Link].Split(' '))
                {
                    if (ObjectName.Length == 0 || ObjectName[0] == GeoramaElement.OwnOnlyPrefix)
                    {
                        continue;
                    }

                    bool IsInverted = ObjectName[0] == GeoramaElement.InvertPrefix;
                    string BaseName = ObjectName.TrimStart(GeoramaElement.InvertPrefix);
                    if (!ListName.Contains(BaseName))
                    {
                        ListName.Add(BaseName);
                    }

                    if (IsInverted == IsEnabled && !ListHidden.Contains(BaseName))
                    {
                        ListHidden.Add(BaseName);
                    }
                }
            }
        }

        public bool HasPlot(int Plot)
        {
            return Plot >= 0 && Plot < GeoramaMapInfo.PlotCount && ArrayPlotShape[Plot] != null;
        }

        /// <summary>
        /// GetAtraMsgNo: the message of a plot's name among its town's; Suzy's shop takes the one of the name it was given.
        /// </summary>
        public int GetPlotMessage(int Plot)
        {
            int Message = Town.ArrayPartData[Plot].MessageNumber;
            if (Town.TownNumber == GeoramaTown.QueensTown && Plot == GeoramaTown.QueensShopNamePlot && QueensShopName > 0)
            {
                Message += QueensShopName + GeoramaTown.QueensShopNameMessageOffset;
            }

            return Message;
        }

        public GeoramaShape GetPlotShape(int Plot)
        {
            if (!HasPlot(Plot))
            {
                return null;
            }

            return ArrayPlotShape[Plot];
        }

        /// <summary>
        /// The part a plot's copies show; a road, which has none of its own, shows the piece a road takes alone.
        /// </summary>
        public DungeonScenePart GetPlotPart(int Plot)
        {
            if (!HasPlot(Plot))
            {
                return null;
            }

            if (ArrayPlotPart[Plot] == null && MapInfo.ArrayPlotSubtype[Plot] == GeoramaMapInfo.PartSubtypes.Road)
            {
                return ArrayRoadPart[GeoramaArea.IsolatedShape - 1];
            }

            if (ArrayPlotPart[Plot] == null && MapInfo.ArrayPlotSubtype[Plot] == GeoramaMapInfo.PartSubtypes.River)
            {
                return ArrayRiverPart[GeoramaArea.IsolatedShape - 1];
            }

            if (ArrayPlotPart[Plot] == null && MapInfo.ArrayPlotSubtype[Plot] == GeoramaMapInfo.PartSubtypes.Bridge)
            {
                return ArrayRiverPart[GeoramaMapInfo.BridgePiece];
            }

            return ArrayPlotPart[Plot];
        }

        /// <summary>
        /// GetAreaCode: the first grid a point is over, -1 off them all.
        /// </summary>
        public int GetAreaIndex(Vector3 Position)
        {
            for (int A = 0; A < ListArea.Count; ++A)
            {
                if (ListArea[A].Contains(Position))
                {
                    return A;
                }
            }

            return -1;
        }

        /// <summary>
        /// CEditGround::GetAlt: the ground's height under a point, 0 off the grids.
        /// </summary>
        public float GetAltitude(Vector3 Position)
        {
            int AreaIndex = GetAreaIndex(Position);
            if (AreaIndex < 0)
            {
                return 0f;
            }

            return ListArea[AreaIndex].GetAltitude(Position);
        }

        /// <summary>
        /// The developer's start: the first 22 plots are found and every element is set.
        /// </summary>
        public void UnlockDeveloperParts()
        {
            for (int P = 0; P < DeveloperPlotCount; ++P)
            {
                ArrayPartState[P].IsObtained = true;
                for (int E = 0; E < GeoramaPartData.ElementCount; ++E)
                {
                    ArrayPartState[P].ArrayElementEnabled[E] = true;
                }
            }
        }

        /// <summary>
        /// CEditGround::Load of a layout (gdata0.edt, GROUND_SAVE_HEADER then SV_GRD_PART records: plot, turn, place): the parts that raise
        /// the ground go down first, then the others, each a unit further along X and Z. A record off the 24 plots ends the list. Returns how
        /// many parts stand.
        /// </summary>
        public int LoadLayout(byte[] ArrayLayout)
        {
            if (ArrayLayout == null || ArrayLayout.Length < LayoutRecordOffset)
            {
                return 0;
            }

            int Count = BitConverter.ToInt16(ArrayLayout, LayoutCountOffset);
            int FirstRecord = BitConverter.ToInt16(ArrayLayout, LayoutRecordOffset);
            for (int Pass = 0; Pass < 3; ++Pass)
            {
                for (int R = 0; R < Count; ++R)
                {
                    int Record = FirstRecord + R * LayoutRecordSize;
                    if (Record + LayoutRecordSize > ArrayLayout.Length)
                    {
                        break;
                    }

                    int Plot = BitConverter.ToInt16(ArrayLayout, Record);
                    if (Plot < 0 || Plot >= GeoramaMapInfo.PlotCount)
                    {
                        break;
                    }

                    // Pass 0 the raising parts, pass 1 every record (a bridge's spot taking the river under it), pass 2 the bridges.
                    GeoramaShape Shape = GetPlotShape(Plot);
                    bool IsRaising = Shape != null && Shape.RaisesGround();
                    bool IsOnRiver = IsBridgeLike(MapInfo.ArrayPlotSubtype[Plot]);
                    if ((Pass == 0 && !IsRaising) || (Pass == 2 && !IsOnRiver))
                    {
                        continue;
                    }

                    if (Pass == 1 && IsOnRiver)
                    {
                        Plot = MapInfo.GetRiverPlot();
                        if (Plot < 0)
                        {
                            continue;
                        }
                    }

                    Vector3 Position = new Vector3(BitConverter.ToSingle(ArrayLayout, Record + RecordPositionOffset) + LoadNudge,
                        BitConverter.ToSingle(ArrayLayout, Record + RecordPositionOffset + 4),
                        BitConverter.ToSingle(ArrayLayout, Record + RecordPositionOffset + 8) + LoadNudge);
                    SetMapParts(Plot, Position, BitConverter.ToInt16(ArrayLayout, Record + RecordTurnOffset));
                }
            }

            int PlacedCount = 0;
            foreach (GeoramaPlacedPart ActivePart in ArrayPlaced)
            {
                if (ActivePart != null)
                {
                    ++PlacedCount;
                }
            }

            return PlacedCount;
        }

        /// <summary>
        /// CEditGround::Save in gdata0.edt's layout: each standing part's plot, turn and place, then a record of plot -1 ending the list.
        /// LoadLayout puts them back where they stood.
        /// </summary>
        public byte[] SaveLayout()
        {
            List<GeoramaPlacedPart> ListStanding = new List<GeoramaPlacedPart>();
            foreach (GeoramaPlacedPart ActivePart in ArrayPlaced)
            {
                if (ActivePart != null)
                {
                    ListStanding.Add(ActivePart);
                }
            }

            byte[] ArrayLayout = new byte[LayoutHeaderSize + (ListStanding.Count + 1) * LayoutRecordSize];
            WriteShort(ArrayLayout, LayoutCountOffset, ListStanding.Count);
            WriteShort(ArrayLayout, LayoutRecordOffset, LayoutHeaderSize);
            for (int R = 0; R <= ListStanding.Count; ++R)
            {
                int Record = LayoutHeaderSize + R * LayoutRecordSize;
                if (R == ListStanding.Count)
                {
                    WriteShort(ArrayLayout, Record, NoPlacement);
                    WriteShort(ArrayLayout, Record + RecordTurnOffset, NoPlacement);
                    continue;
                }

                GeoramaPlacedPart ActivePart = ListStanding[R];
                WriteShort(ArrayLayout, Record, ActivePart.Plot);
                WriteShort(ArrayLayout, Record + RecordTurnOffset, ActivePart.Turn);
                Array.Copy(BitConverter.GetBytes(ActivePart.Position.X), 0, ArrayLayout, Record + RecordPositionOffset, 4);
                Array.Copy(BitConverter.GetBytes(ActivePart.Position.Y), 0, ArrayLayout, Record + RecordPositionOffset + 4, 4);
                Array.Copy(BitConverter.GetBytes(ActivePart.Position.Z), 0, ArrayLayout, Record + RecordPositionOffset + 8, 4);
            }

            return ArrayLayout;
        }

        private static void WriteShort(byte[] ArrayData, int Offset, int Value)
        {
            Array.Copy(BitConverter.GetBytes((short)Value), 0, ArrayData, Offset, 2);
        }

        /// <summary>
        /// DrawPartsCursor's test: the turned part fits on the grid under the point, its cells are free and a copy is left to place.
        /// </summary>
        public bool CanPlace(int Plot, Vector3 Position, int Turn)
        {
            GeoramaShape Shape = GetPlotShape(Plot);
            int AreaIndex = GetAreaIndex(Position);
            if (Shape == null || AreaIndex < 0)
            {
                return false;
            }

            // CheckAreaRect takes the unturned part's sides.
            GeoramaArea Area = ListArea[AreaIndex];
            if (!Area.ContainsRect(Position, Shape.Width, Shape.Height))
            {
                return false;
            }

            GeoramaPartState State = ArrayPartState[Plot];
            // DrawPartsCursor for a part on a river: a straight river piece that is not a fixed end.
            if (MapInfo.ArrayPlotSubtype[Plot] == GeoramaMapInfo.PartSubtypes.OnRiver)
            {
                GeoramaPlacedPart River = GetPartAt(Position);
                if (River == null || River.Piece != GeoramaMapInfo.StraightRiverPiece || Area.IsFixedRiverEnd(Position))
                {
                    return false;
                }
            }

            return Area.CheckParts(Shape, MapInfo.ArrayPlotSubtype[Plot], Position, Turn) && State.Placed < State.Stock;
        }

        /// <summary>
        /// Where the part would stand for a point (SetMapParts): its cell's corner, half a cell further on an odd side, at the ground's height.
        /// </summary>
        public Vector3 GetPartPosition(int Plot, Vector3 Position, int Turn)
        {
            GeoramaShape Shape = GetPlotShape(Plot);
            int AreaIndex = GetAreaIndex(Position);
            if (Shape == null || AreaIndex < 0)
            {
                return Position;
            }

            return GetPartPosition(ListArea[AreaIndex], Shape, Position, Turn);
        }

        private static Vector3 GetPartPosition(GeoramaArea Area, GeoramaShape Shape, Vector3 Position, int Turn)
        {
            Vector3 PartPosition = Area.GetCellCorner(Position);
            if (Shape.GetTurnedWidth(Turn) % 2 == 1)
            {
                PartPosition.X += 0.5f * Area.UnitSize;
            }

            if (Shape.GetTurnedHeight(Turn) % 2 == 1)
            {
                PartPosition.Z += 0.5f * Area.UnitSize;
            }

            PartPosition.Y = Area.GetAltitude(PartPosition);
            return PartPosition;
        }

        /// <summary>
        /// CEditGround::SetMapParts: the plot's part goes on the grid under the point, turned, if it fits and a copy is left (placed then counts
        /// it); a part other than a road takes the road cells it covers (the roads go back to the stock) and a road re-tiles itself and its
        /// four neighbours. Returns its index, -1 when it could not go there.
        /// </summary>
        public int SetMapParts(int Plot, Vector3 Position, int Turn)
        {
            GeoramaShape Shape = GetPlotShape(Plot);
            int AreaIndex = GetAreaIndex(Position);
            if (Shape == null || AreaIndex < 0)
            {
                return NoPlacement;
            }

            GeoramaArea Area = ListArea[AreaIndex];
            GeoramaMapInfo.PartSubtypes Subtype = MapInfo.ArrayPlotSubtype[Plot];
            if (IsBridgeLike(Subtype))
            {
                return SetBridgeParts(Plot, Subtype, Shape, Area, AreaIndex, Position);
            }

            if (!Area.CheckParts(Shape, Subtype, Position, Turn))
            {
                return NoPlacement;
            }

            GeoramaPartState State = ArrayPartState[Plot];
            if (State.Placed == State.Stock)
            {
                return NoPlacement;
            }

            ++State.Placed;
            int Index = GetFreeIndex();
            if (Index == NoPlacement)
            {
                return NoPlacement;
            }

            int Width = Shape.GetTurnedWidth(Turn);
            int Height = Shape.GetTurnedHeight(Turn);
            if (Subtype != GeoramaMapInfo.PartSubtypes.Road)
            {
                for (int Column = 0; Column < Width; ++Column)
                {
                    for (int Row = 0; Row < Height; ++Row)
                    {
                        Vector3 CellPosition = new Vector3(Position.X - ((Width >> 1) - Column) * Area.UnitSize, Position.Y,
                            Position.Z - ((Height >> 1) - Row) * Area.UnitSize);
                        if (Area.GetExtra(CellPosition) == (int)GeoramaMapInfo.PartSubtypes.Road)
                        {
                            int DeletedPlot;
                            int DeletedTurn;
                            DeleteMapParts(CellPosition, out DeletedPlot, out DeletedTurn);
                        }
                    }
                }
            }

            GeoramaPlacedPart NewPart = new GeoramaPlacedPart(Plot, Subtype, Shape, ArrayPlotPart[Plot], Turn, GetPartPosition(Area, Shape, Position, Turn), AreaIndex);
            ArrayPlaced[Index] = NewPart;
            Area.SetParts(Index, NewPart, Position);
            if (Subtype == GeoramaMapInfo.PartSubtypes.Road)
            {
                RetileRoad(Area, Position, 0, 0);
                RetileRoad(Area, Position, 1, 0);
                RetileRoad(Area, Position, 0, 1);
                RetileRoad(Area, Position, -1, 0);
                RetileRoad(Area, Position, 0, -1);
            }
            else if (Subtype == GeoramaMapInfo.PartSubtypes.River)
            {
                RetileRiver(Area, Position, 0, 0);
                RetileRiver(Area, Position, 1, 0);
                RetileRiver(Area, Position, 0, 1);
                RetileRiver(Area, Position, -1, 0);
                RetileRiver(Area, Position, 0, -1);
            }

            ++Revision;
            return Index;
        }

        private static bool IsBridgeLike(GeoramaMapInfo.PartSubtypes Subtype)
        {
            return Subtype == GeoramaMapInfo.PartSubtypes.Bridge || Subtype == GeoramaMapInfo.PartSubtypes.OnRiver;
        }

        /// <summary>
        /// SetMapParts for a bridge (or a part on a river): only over a straight river piece, which it takes the turn and the place of
        /// (CheckParts is not asked; the player's turn is not used); nothing re-tiles, since a bridge joins the river as well.
        /// </summary>
        private int SetBridgeParts(int Plot, GeoramaMapInfo.PartSubtypes Subtype, GeoramaShape Shape, GeoramaArea Area, int AreaIndex, Vector3 Position)
        {
            int Index = Area.GetPlacedIndex(Position);
            if (Index < 0 || ArrayPlaced[Index] == null)
            {
                return NoPlacement;
            }

            GeoramaPlacedPart River = ArrayPlaced[Index];
            if (River.Subtype != GeoramaMapInfo.PartSubtypes.River || River.Piece != GeoramaMapInfo.StraightRiverPiece)
            {
                return NoPlacement;
            }

            // CheckDelete on the source: a water mill never stands on a fixed river end; a bridge may.
            if (Subtype != GeoramaMapInfo.PartSubtypes.Bridge && Area.IsFixedRiverEnd(Position))
            {
                return NoPlacement;
            }

            GeoramaPartState State = ArrayPartState[Plot];
            if (State.Placed == State.Stock)
            {
                return NoPlacement;
            }

            ++State.Placed;
            DungeonScenePart DrawnPart = ArrayPlotPart[Plot];
            int Piece = GeoramaPlacedPart.NoPiece;
            if (Subtype == GeoramaMapInfo.PartSubtypes.Bridge)
            {
                DrawnPart = ArrayRiverPart[GeoramaMapInfo.BridgePiece];
                Piece = GeoramaMapInfo.BridgePiece;
            }

            GeoramaPlacedPart NewPart = new GeoramaPlacedPart(Plot, Subtype, Shape, DrawnPart, River.Turn, GetPartPosition(Area, Shape, Position, River.Turn),
                AreaIndex, Piece);
            ArrayPlaced[Index] = NewPart;
            Area.SetParts(Index, NewPart, Position);
            ++Revision;
            return Index;
        }

        /// <summary>
        /// CheckDelete: whether a part stands on the point's cell and may leave it. A fixed river end stays (a bridge on it may go).
        /// </summary>
        public bool CanDelete(Vector3 Position)
        {
            GeoramaPlacedPart Part = GetPartAt(Position);
            if (Part == null)
            {
                return false;
            }

            return Part.Subtype == GeoramaMapInfo.PartSubtypes.Bridge || !ListArea[GetAreaIndex(Position)].IsFixedRiverEnd(Position);
        }

        /// <summary>
        /// CEditGround::DeleteMapParts: the part on the point's cell leaves the grid and goes back to the stock, the roads around it re-tile.
        /// Returns its index, -1 when no part stands there. Plot and Turn are the part's, for picking it up.
        /// </summary>
        public int DeleteMapParts(Vector3 Position, out int Plot, out int Turn)
        {
            Plot = NoPlacement;
            Turn = 0;
            int AreaIndex = GetAreaIndex(Position);
            if (AreaIndex < 0)
            {
                return NoPlacement;
            }

            GeoramaArea Area = ListArea[AreaIndex];
            int Index = Area.GetPlacedIndex(Position);
            if (!CanDelete(Position))
            {
                return NoPlacement;
            }

            GeoramaPlacedPart DeletedPart = ArrayPlaced[Index];

            GeoramaPartState State = ArrayPartState[DeletedPart.Plot];
            State.Placed = Math.Max(State.Placed - 1, 0);
            int RiverPlot = MapInfo.GetRiverPlot();
            if (IsBridgeLike(DeletedPart.Subtype) && RiverPlot >= 0)
            {
                // The straight river comes back under it; the game leaves the turn handed back at 0 and re-tiles nothing.
                GeoramaPlacedPart Straight = new GeoramaPlacedPart(RiverPlot, GeoramaMapInfo.PartSubtypes.River, GetPlotShape(RiverPlot),
                    ArrayRiverPart[GeoramaMapInfo.StraightRiverPiece], DeletedPart.Turn, DeletedPart.Position, DeletedPart.AreaIndex,
                    GeoramaMapInfo.StraightRiverPiece);
                ArrayPlaced[Index] = Straight;
                Area.SetParts(Index, Straight, Position);
                Plot = DeletedPart.Plot;
                ++Revision;
                return Index;
            }

            Vector3 PartPosition = DeletedPart.Position;
            List<int> ListLowered = Area.DeleteParts(DeletedPart, new Vector3(PartPosition.X + LoadNudge, PartPosition.Y, PartPosition.Z + LoadNudge));
            ArrayPlaced[Index] = null;
            // A house left on a plateau taken away comes down with the ground.
            foreach (int LoweredIndex in ListLowered)
            {
                GeoramaPlacedPart Lowered = ArrayPlaced[LoweredIndex];
                if (Lowered != null)
                {
                    Vector3 LoweredPosition = Lowered.Position;
                    LoweredPosition.Y = Area.GetAltitude(LoweredPosition);
                    ArrayPlaced[LoweredIndex] = Lowered.Moved(Lowered.DrawnPart, Lowered.Turn, LoweredPosition);
                }
            }

            if (DeletedPart.Subtype == GeoramaMapInfo.PartSubtypes.Road)
            {
                RetileRoad(Area, PartPosition, 1, 0);
                RetileRoad(Area, PartPosition, 0, 1);
                RetileRoad(Area, PartPosition, -1, 0);
                RetileRoad(Area, PartPosition, 0, -1);
            }
            else if (DeletedPart.Subtype == GeoramaMapInfo.PartSubtypes.River)
            {
                RetileRiver(Area, PartPosition, 1, 0);
                RetileRiver(Area, PartPosition, 0, 1);
                RetileRiver(Area, PartPosition, -1, 0);
                RetileRiver(Area, PartPosition, 0, -1);
            }

            Plot = DeletedPart.Plot;
            Turn = DeletedPart.Turn;
            ++Revision;
            return Index;
        }

        /// <summary>
        /// Whether the parts standing on the grid show; those on none always do.
        /// </summary>
        public bool IsAreaShown(int AreaIndex)
        {
            return AreaIndex < 0 || AreaIndex >= ArrayAreaShown.Length || ArrayAreaShown[AreaIndex];
        }

        /// <summary>
        /// EditAreaClip while building (its range below 0): every grid shows and nothing is clipped.
        /// </summary>
        public void ClearAreaClip()
        {
            ShowAllAreas();
            ClipDistance = NoClip;
        }

        private void ShowAllAreas()
        {
            for (int A = 0; A < ArrayAreaShown.Length; ++A)
            {
                ArrayAreaShown[A] = true;
            }
        }

        /// <summary>
        /// EditAreaClip while walking, talking or in an event: Matataki shows only the nearer of its two banks and, unless a script clips
        /// closer, the parts within 1200 of the eye; Queens shows the grid nearest to what the camera looks at and those within 600 of it. The
        /// other towns show them all, the grids out of the picture being nothing to draw anyway.
        /// </summary>
        public void ClipAreas(Vector3 Eye, Vector3 Target, BoundingFrustum ViewFrustum)
        {
            ShowAllAreas();
            if (Town.TownNumber != GeoramaTown.MatatakiTown && Town.TownNumber != GeoramaTown.QueensTown)
            {
                return;
            }

            if (GetAreaIndex(Eye) < 0)
            {
                Vector3 Forward = Target - Eye;
                Forward.Y = 0f;
                if (Forward.LengthSquared() > 0f)
                {
                    Forward.Normalize();
                }

                Target = Eye + Forward * ClipLookDistance;
            }

            int NearestArea = -1;
            bool[] ArrayInView = new bool[ArrayAreaShown.Length];
            float[] ArrayDistance = new float[ArrayAreaShown.Length];
            for (int A = 0; A < ListArea.Count && A < ArrayAreaShown.Length; ++A)
            {
                GeoramaArea Area = ListArea[A];
                Vector3 Minimum = Area.Origin - new Vector3(0f, AreaBoxDepth * Area.UnitAltitude, 0f);
                Vector3 Maximum = Minimum + new Vector3(Area.UnitSize * Area.Columns, AreaBoxHeight * Area.UnitAltitude, Area.UnitSize * Area.Rows);
                ArrayInView[A] = ViewFrustum.Intersects(new BoundingBox(Minimum, Maximum));
                ArrayDistance[A] = -1f;
                if (!ArrayInView[A])
                {
                    continue;
                }

                Vector2 Nearest = new Vector2(MathHelper.Clamp(Target.X, Minimum.X, Maximum.X), MathHelper.Clamp(Target.Z, Minimum.Z, Maximum.Z));
                ArrayDistance[A] = Vector2.Distance(Nearest, new Vector2(Target.X, Target.Z));
                if (NearestArea < 0 || ArrayDistance[A] < ArrayDistance[NearestArea])
                {
                    NearestArea = A;
                }
            }

            if (Town.TownNumber == GeoramaTown.QueensTown)
            {
                for (int A = 0; A < ListArea.Count && A < ArrayAreaShown.Length; ++A)
                {
                    ArrayAreaShown[A] = A == NearestArea || (ArrayDistance[A] > 0f && ArrayDistance[A] < QueensClipDistance);
                }

                return;
            }

            if (ListArea.Count > MatatakiSecondBank)
            {
                if (ArrayDistance[MatatakiFirstBank] > ArrayDistance[MatatakiSecondBank])
                {
                    ArrayAreaShown[MatatakiFirstBank] = !ArrayInView[MatatakiSecondBank];
                }
                else
                {
                    ArrayAreaShown[MatatakiSecondBank] = !ArrayInView[MatatakiFirstBank];
                }
            }

            if (ClipDistance < 0f || ClipDistance >= MatatakiClipDistance)
            {
                ClipPoint = Eye;
                ClipDistance = MatatakiClipDistance;
            }
        }

        /// <summary>
        /// CEditGround::GetPartsObject: the first copy of the plot standing, or null.
        /// </summary>
        public GeoramaPlacedPart GetFirstPart(int Plot)
        {
            foreach (GeoramaPlacedPart ActivePart in ArrayPlaced)
            {
                if (ActivePart != null && ActivePart.Plot == Plot)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        /// <summary>
        /// The part standing on the point's cell (CEditGround::GetParts), or null.
        /// </summary>
        public GeoramaPlacedPart GetPartAt(Vector3 Position)
        {
            int AreaIndex = GetAreaIndex(Position);
            if (AreaIndex < 0)
            {
                return null;
            }

            int Index = ListArea[AreaIndex].GetPlacedIndex(Position);
            if (Index < 0)
            {
                return null;
            }

            return ArrayPlaced[Index];
        }

        /// <summary>
        /// CEditGround::SetRoadParts: the road on the cell StepX, StepZ from the point takes the piece and turn its neighbours call for (a
        /// direction of 3 is -1).
        /// </summary>
        private void RetileRoad(GeoramaArea Area, Vector3 Position, int StepX, int StepZ)
        {
            int Column = Area.GetColumn(Position) + StepX;
            int Row = Area.GetRow(Position) + StepZ;
            int Index = Area.GetPlacedIndex(Column, Row);
            if (Index < 0 || ArrayPlaced[Index] == null || ArrayPlaced[Index].Subtype != GeoramaMapInfo.PartSubtypes.Road)
            {
                return;
            }

            int Code = Area.GetRoadCode(Column, Row);
            if (Code < 0)
            {
                return;
            }

            int Piece = GeoramaArea.GetRoadShape(Code) - 1;
            int Direction = GeoramaArea.GetRoadDirection(Code);
            if (Piece < 0 || Piece >= ArrayRoadPart.Length)
            {
                return;
            }

            if (Direction >= 3)
            {
                Direction = -1;
            }

            GeoramaPlacedPart Road = ArrayPlaced[Index];
            ArrayPlaced[Index] = Road.Moved(ArrayRoadPart[Piece], Direction, Road.Position);
        }

        /// <summary>
        /// CEditGround::SetRiverParts: the river on the cell StepX, StepZ from the point takes the piece and turn its neighbours call for (a
        /// direction of 3 is -1); a bridge there is taken away first, back to the stock, the straight river left in its place re-tiling.
        /// </summary>
        private void RetileRiver(GeoramaArea Area, Vector3 Position, int StepX, int StepZ)
        {
            int Column = Area.GetColumn(Position) + StepX;
            int Row = Area.GetRow(Position) + StepZ;
            int Index = Area.GetPlacedIndex(Column, Row);
            if (Index < 0 || ArrayPlaced[Index] == null)
            {
                return;
            }

            GeoramaMapInfo.PartSubtypes Subtype = ArrayPlaced[Index].Subtype;
            if (Subtype != GeoramaMapInfo.PartSubtypes.River && !IsBridgeLike(Subtype))
            {
                return;
            }

            if (IsBridgeLike(Subtype))
            {
                Vector3 BridgePosition = ArrayPlaced[Index].Position;
                int DeletedPlot;
                int DeletedTurn;
                DeleteMapParts(new Vector3(BridgePosition.X + LoadNudge, BridgePosition.Y, BridgePosition.Z + LoadNudge), out DeletedPlot, out DeletedTurn);
            }

            int Code = Area.GetRiverCode(Column, Row);
            if (Code < 0)
            {
                return;
            }

            int Piece = GeoramaArea.GetRoadShape(Code) - 1;
            int Direction = GeoramaArea.GetRoadDirection(Code);
            if (Piece < 0 || Piece >= GeoramaMapInfo.BridgePiece)
            {
                return;
            }

            if (Direction >= 3)
            {
                Direction = -1;
            }

            GeoramaPlacedPart River = ArrayPlaced[Index];
            ArrayPlaced[Index] = River.MovedPiece(ArrayRiverPart[Piece], Piece, Direction);
        }

        private int GetFreeIndex()
        {
            for (int P = 0; P < ArrayPlaced.Length; ++P)
            {
                if (ArrayPlaced[P] == null)
                {
                    return P;
                }
            }

            return NoPlacement;
        }

        /// <summary>
        /// CEditPartsInfo::CheckComplete: every element the plot's part has is set.
        /// </summary>
        public bool CheckComplete(int Plot)
        {
            if (Plot < 0 || Plot >= GeoramaMapInfo.PlotCount)
            {
                return false;
            }

            GeoramaPartData Data = Town.ArrayPartData[Plot];
            for (int E = 0; E < GeoramaPartData.ElementCount; ++E)
            {
                if (Data.ArrayElement[E].IsUsed && !ArrayPartState[Plot].ArrayElementEnabled[E])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// EditLoop while walking: the plot of a story building (kind 2) the player stands on whose wish is met and whose completion event has
        /// not run (FadeOutToEvent(plot + 200)); NoPlacement for none.
        /// </summary>
        public int GetStoryEventPlot(Vector3 Position)
        {
            GeoramaPlacedPart StoodPart = GetPartAt(Position);
            if (StoodPart == null || StoodPart.Plot < 0 || StoodPart.Plot >= GeoramaMapInfo.PlotCount)
            {
                return NoPlacement;
            }

            int Plot = StoodPart.Plot;
            if (Town.ArrayPartData[Plot].Kind != GeoramaPartData.StoryBuildingKind || GetCompletionEvent(Plot) || !CheckComplete(Plot))
            {
                return NoPlacement;
            }

            return Plot;
        }

        /// <summary>
        /// _SGET_CMP_EVENT: whether the plot's completion event has run.
        /// </summary>
        public bool GetCompletionEvent(int Plot)
        {
            if (Plot < 0 || Plot >= GeoramaMapInfo.PlotCount)
            {
                return false;
            }

            return ArrayPartState[Plot].IsCompletionEventSeen;
        }

        public void SetCompletionEvent(int Plot, bool IsSeen)
        {
            if (Plot < 0 || Plot >= GeoramaMapInfo.PlotCount)
            {
                return;
            }

            ArrayPartState[Plot].IsCompletionEventSeen = IsSeen;
        }

        /// <summary>
        /// _SCHECK_REQUEST: whether the plot's wish is met.
        /// </summary>
        public bool GetRequest(int Plot)
        {
            if (Plot < 0 || Plot >= GeoramaMapInfo.PlotCount)
            {
                return false;
            }

            return ArrayRequest[Plot];
        }

        public int GetRequestCount()
        {
            int Count = 0;
            foreach (bool IsRequested in ArrayRequest)
            {
                if (IsRequested)
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// _SGET_REQUEST: the wishes met, as a share of the town's in hundredths; 100 once they all are.
        /// </summary>
        public int GetRequestPercent()
        {
            return GetRequestPercent(GetRequestCount(), Town.RequestCount);
        }

        /// <summary>
        /// _SGET_REQUEST's share: Count of RequestCount wishes in hundredths, 100 once they all are.
        /// </summary>
        public static int GetRequestPercent(int Count, int RequestCount)
        {
            if (Count == RequestCount || RequestCount <= 0)
            {
                return 100;
            }

            return Count * 100 / RequestCount;
        }

        /// <summary>
        /// The test as the player leaves building (EditLoop): the reward has not run and every wish is met.
        /// </summary>
        public bool IsCompleteEventDue()
        {
            return !IsRequestEventSeen && GetRequestCount() == Town.RequestCount;
        }

        /// <summary>
        /// CEditGround::RequestCheck, every frame: the town's rules read the first part standing of each plot, then a wish whose part is not
        /// complete is dropped.
        /// </summary>
        public void RequestCheck()
        {
            GeoramaPlacedPart[] ArrayFirstPart = new GeoramaPlacedPart[GeoramaMapInfo.PlotCount];
            for (int R = 0; R < ArrayRequest.Length; ++R)
            {
                ArrayRequest[R] = false;
            }

            foreach (GeoramaPlacedPart ActivePart in ArrayPlaced)
            {
                if (ActivePart != null && ActivePart.Plot >= 0 && ActivePart.Plot < ArrayFirstPart.Length && ArrayFirstPart[ActivePart.Plot] == null)
                {
                    ArrayFirstPart[ActivePart.Plot] = ActivePart;
                }
            }

            if (Town.TownNumber == GeoramaTown.NoruneTown)
            {
                NornRequest(ArrayFirstPart);
            }
            else if (Town.TownNumber == GeoramaTown.MatatakiTown)
            {
                MatatagiRequest(ArrayFirstPart);
            }
            else if (Town.TownNumber == GeoramaTown.QueensTown)
            {
                QueensRequest(ArrayFirstPart);
            }
            else if (Town.TownNumber == GeoramaTown.MuskaRackaTown)
            {
                MuskaRequest(ArrayFirstPart);
            }
            else if (Town.TownNumber == GeoramaTown.YellowDropsTown)
            {
                YellowRequest(ArrayFirstPart);
            }

            for (int P = 0; P < ArrayRequest.Length; ++P)
            {
                if (!CheckComplete(P))
                {
                    ArrayRequest[P] = false;
                }
            }
        }

        /// <summary>
        /// NornRequest: Toan's house turned once; Macho's house in columns 10 to 13 of the first five rows; Laura's house kept out of columns 2
        /// to 10, rows 8 to 11; Paige's house within two cells of the pond; Claude's within four of Alnet's; Hag's house in the four rows on
        /// the windmill's side 2, once the story is at 100; Alnet's house farther than four cells from Macho's; the old man's cart with two
        /// houses (plots below 7) within four cells of it.
        /// </summary>
        private void NornRequest(GeoramaPlacedPart[] ArrayFirstPart)
        {
            if (ListArea.Count == 0)
            {
                return;
            }

            GeoramaArea Area = ListArea[0];
            ArrayRequest[0] = ArrayFirstPart[0] != null && ArrayFirstPart[0].Turn == 1;
            ArrayRequest[1] = ArrayFirstPart[1] != null && Area.HasPlotInRect(1, 10, 0, 4, 5);
            ArrayRequest[2] = ArrayFirstPart[2] != null && !Area.HasPlotInRect(2, 2, 8, 9, 4);
            ArrayRequest[3] = ArrayFirstPart[3] != null && HasPlotNear(Area, 3, ArrayFirstPart[12], 2);
            ArrayRequest[4] = ArrayFirstPart[4] != null && HasPlotNear(Area, 4, ArrayFirstPart[6], 4);
            if (ArrayFirstPart[5] != null && ArrayFirstPart[8] != null && StoryProgress >= NoruneWindmillStory)
            {
                int[] ArrayStrip = GetRectDirParts(Area, ArrayFirstPart[8], FrontSide, 4);
                ArrayRequest[5] = Area.HasPlotInRect(5, ArrayStrip[0], ArrayStrip[1], ArrayStrip[2], ArrayStrip[3]);
            }

            ArrayRequest[6] = ArrayFirstPart[6] != null && !HasPlotNear(Area, 6, ArrayFirstPart[1], 4);
            if (ArrayFirstPart[7] != null)
            {
                int[] ArrayRect = GetRectParts(Area, ArrayFirstPart[7], 4);
                int HouseCount = 0;
                foreach (int PlacedIndex in Area.GetPlacedIndicesInRect(ArrayRect[0], ArrayRect[1], ArrayRect[2], ArrayRect[3]))
                {
                    if (ArrayPlaced[PlacedIndex] != null && ArrayPlaced[PlacedIndex].Plot < NoruneHouseLimit)
                    {
                        ++HouseCount;
                    }
                }

                ArrayRequest[7] = HouseCount >= 2;
            }
        }

        /// <summary>
        /// MatatagiRequest (all three grids needed): the river runs unbroken from end to end in every grid (16); Pao's house where grids 0 and 1
        /// meet; four trees around Cacao's; a water mill within three cells of Bunbuku and Kululu's; the shop within four of Kye and Momo's;
        /// Mayor Baron's house in grid 2's last three rows, by the waterfall; Couscous's and Ro and Annie's on raised ground; Gob's within three
        /// of Kye and Momo's; the shop ringed by fourteen river, bridge or mill cells.
        /// </summary>
        private void MatatagiRequest(GeoramaPlacedPart[] ArrayFirstPart)
        {
            if (ListArea.Count < 3)
            {
                return;
            }

            bool IsChained = true;
            for (int A = 0; A < 3; ++A)
            {
                List<GeoramaRiverEnd> ListEnd = Town.GetRiverEnds(A);
                if (ListEnd.Count < 2 || !ListArea[A].CheckRiverChain(ListEnd[0].Inside.X, ListEnd[0].Inside.Y, ListEnd[1].Inside.X, ListEnd[1].Inside.Y))
                {
                    IsChained = false;
                }
            }

            ArrayRequest[MatatakiRiverPlot] = IsChained;
            ArrayRequest[0] = ArrayFirstPart[0] != null && (ListArea[0].HasPlotInRect(0, 0, 0, 4, 1) || ListArea[1].HasPlotInRect(0, 0, 5, 1, 1));
            ArrayRequest[1] = CountPlotsNear(ArrayFirstPart[1], 1, new int[] { 15 }) >= 4;
            if (ArrayFirstPart[2] != null)
            {
                GeoramaArea MillArea = ListArea[ArrayFirstPart[2].AreaIndex];
                ArrayRequest[2] = HasPlotNear(MillArea, 11, ArrayFirstPart[2], 3) || HasPlotNear(MillArea, 12, ArrayFirstPart[2], 3)
                    || HasPlotNear(MillArea, 13, ArrayFirstPart[2], 3);
            }

            ArrayRequest[3] = ArrayFirstPart[3] != null && HasPlotNear(ListArea[ArrayFirstPart[3].AreaIndex], 14, ArrayFirstPart[3], 4);
            ArrayRequest[4] = ArrayFirstPart[4] != null && ListArea[2].HasPlotInRect(4, 0, 5, 7, 3);
            ArrayRequest[5] = ArrayFirstPart[5] != null && IsRaised(ArrayFirstPart[5]);
            ArrayRequest[6] = ArrayFirstPart[6] != null && ArrayFirstPart[3] != null
                && HasPlotNear(ListArea[ArrayFirstPart[3].AreaIndex], 6, ArrayFirstPart[3], 3);
            ArrayRequest[7] = ArrayFirstPart[7] != null && IsRaised(ArrayFirstPart[7]);
            ArrayRequest[14] = CountPlotsNear(ArrayFirstPart[14], 1, new int[] { 16, 17, 11, 12, 13 }) >= MatatakiIslandCells;
        }

        /// <summary>
        /// QueensRequest (all three grids needed): Ruty's store on the west column of grid 1 or 2; Suzy's within three cells of the fountain;
        /// Lana's within two of the King's house; Jack's within two of Suzy's; Joker's on another grid than the Sheriff's office (or no office);
        /// Yaya's house unturned; the Cathedral turned -1 within three of the tower; Basker's store on grid 0, the high one; a road on the cell
        /// in front of the King's car (the house's cell 0, 3); the Sheriff's office within one cell of the King's house.
        /// </summary>
        private void QueensRequest(GeoramaPlacedPart[] ArrayFirstPart)
        {
            if (ListArea.Count < 3)
            {
                return;
            }

            ArrayRequest[0] = ArrayFirstPart[0] != null && (ListArea[1].HasPlotInRect(0, 0, 0, 1, 7) || ListArea[2].HasPlotInRect(0, 0, 0, 1, 8));
            ArrayRequest[1] = ArrayFirstPart[1] != null && IsPlotNear(1, ArrayFirstPart[10], 3);
            ArrayRequest[2] = ArrayFirstPart[2] != null && IsPlotNear(2, ArrayFirstPart[8], 2);
            ArrayRequest[3] = ArrayFirstPart[3] != null && IsPlotNear(3, ArrayFirstPart[1], 2);
            ArrayRequest[4] = ArrayFirstPart[4] != null && (ArrayFirstPart[9] == null || ArrayFirstPart[4].AreaIndex != ArrayFirstPart[9].AreaIndex);
            ArrayRequest[5] = ArrayFirstPart[5] != null && ArrayFirstPart[5].Turn == 0;
            ArrayRequest[6] = ArrayFirstPart[6] != null && ArrayFirstPart[6].Turn == -1 && IsPlotNear(6, ArrayFirstPart[11], 3);
            ArrayRequest[7] = ArrayFirstPart[7] != null && ArrayFirstPart[7].AreaIndex == 0;
            ArrayRequest[8] = ArrayFirstPart[8] != null && HasPlotInCell(ListArea[ArrayFirstPart[8].AreaIndex], QueensRoadPlot, ArrayFirstPart[8], 0, 3);
            ArrayRequest[9] = ArrayFirstPart[9] != null && IsPlotNear(9, ArrayFirstPart[8], 1);
        }

        /// <summary>
        /// GetRectParts(target, Margin) then CheckPartsRect in the target's grid; never without a target.
        /// </summary>
        private bool IsPlotNear(int Plot, GeoramaPlacedPart Target, int Margin)
        {
            return Target != null && Target.AreaIndex >= 0 && Target.AreaIndex < ListArea.Count
                && HasPlotNear(ListArea[Target.AreaIndex], Plot, Target, Margin);
        }

        /// <summary>
        /// GetPartsRect around GetRectParts(part, Margin) in the part's own grid: how many placed parts there are of the plots listed.
        /// </summary>
        private int CountPlotsNear(GeoramaPlacedPart Part, int Margin, int[] ArrayPlot)
        {
            if (Part == null || Part.AreaIndex < 0 || Part.AreaIndex >= ListArea.Count)
            {
                return 0;
            }

            GeoramaArea Area = ListArea[Part.AreaIndex];
            int[] ArrayRect = GetRectParts(Area, Part, Margin);
            int Count = 0;
            foreach (int PlacedIndex in Area.GetPlacedIndicesInRect(ArrayRect[0], ArrayRect[1], ArrayRect[2], ArrayRect[3]))
            {
                if (ArrayPlaced[PlacedIndex] != null && Array.IndexOf(ArrayPlot, ArrayPlaced[PlacedIndex].Plot) >= 0)
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// GetAlt_i at the part's place above 0: it stands on raised ground.
        /// </summary>
        private bool IsRaised(GeoramaPlacedPart Part)
        {
            if (Part.AreaIndex < 0 || Part.AreaIndex >= ListArea.Count)
            {
                return false;
            }

            GeoramaArea Area = ListArea[Part.AreaIndex];
            return Area.GetAltitudeUnits(Area.GetColumn(Part.Position), Area.GetRow(Part.Position)) > 0;
        }

        /// <summary>
        /// CheckPartsRect on GetRectParts(target, Margin): the plot stands within Margin cells of the target; never when there is no target
        /// (the game's empty rectangle).
        /// </summary>
        private static bool HasPlotNear(GeoramaArea Area, int Plot, GeoramaPlacedPart Target, int Margin)
        {
            if (Target == null)
            {
                return false;
            }

            int[] ArrayRect = GetRectParts(Area, Target, Margin);
            return Area.HasPlotInRect(Plot, ArrayRect[0], ArrayRect[1], ArrayRect[2], ArrayRect[3]);
        }

        /// <summary>
        /// MuskaRequest: each house wants its totem pole in the 14-cell strip on its side 2 (GetRectDirParts), turned as the house plus a
        /// set number of quarter turns (CheckRot); Chief Bonga's house also wants columns 1 to 6 of the first three rows and its completion
        /// event run, the three sisters' house a cell within two of the oasis, the jail one quarter turn; totem C wants columns 2 to 4 and no
        /// turn. A missing oasis meets nothing (the game reads it unchecked).
        /// </summary>
        private void MuskaRequest(GeoramaPlacedPart[] ArrayFirstPart)
        {
            if (ListArea.Count == 0)
            {
                return;
            }

            GeoramaArea Area = ListArea[0];
            if (ArrayFirstPart[0] != null && ArrayFirstPart[8] != null && Area.HasPlotInRect(0, 1, 0, 6, 3)
                && HasTotemInFront(Area, ArrayFirstPart[0], ArrayFirstPart[8], 8, 1) && GetCompletionEvent(0))
            {
                ArrayRequest[0] = true;
            }

            ArrayRequest[1] = HasTotemInFront(Area, ArrayFirstPart[1], ArrayFirstPart[10], 10, 1);
            ArrayRequest[2] = HasTotemInFront(Area, ArrayFirstPart[2], ArrayFirstPart[9], 9, 0);
            if (ArrayFirstPart[3] != null && ArrayFirstPart[9] != null && ArrayFirstPart[11] != null)
            {
                int[] ArrayOasisRect = GetRectParts(Area, ArrayFirstPart[11], OasisMargin);
                if (Area.HasPlotInRect(3, ArrayOasisRect[0], ArrayOasisRect[1], ArrayOasisRect[2], ArrayOasisRect[3]))
                {
                    ArrayRequest[3] = HasTotemInFront(Area, ArrayFirstPart[3], ArrayFirstPart[9], 9, 2);
                }
            }

            ArrayRequest[4] = HasTotemInFront(Area, ArrayFirstPart[4], ArrayFirstPart[9], 9, 1);
            ArrayRequest[5] = HasTotemInFront(Area, ArrayFirstPart[5], ArrayFirstPart[10], 10, 0);
            ArrayRequest[6] = HasTotemInFront(Area, ArrayFirstPart[6], ArrayFirstPart[8], 8, 0) && ArrayFirstPart[6].Turn == 1;
            ArrayRequest[7] = HasTotemInFront(Area, ArrayFirstPart[7], ArrayFirstPart[8], 8, 2);
            if (ArrayFirstPart[10] != null && Area.HasPlotInRect(10, 2, 0, 3, 14) && ArrayFirstPart[10].Turn == 0)
            {
                ArrayRequest[10] = true;
            }
        }

        /// <summary>
        /// YellowRequest: each robot piece wants the same turn as the piece it plugs on (CheckRot(..., 0)) and that piece in one cell of its own
        /// (GetRectParts by column and row, counted from its unturned corner): the head two cells of the chest, an arm the shoulder in its
        /// side, a shoulder the chest on one cell but not the next, a shoulder's second piece on the shoulder, the waist two cells of the
        /// chest, a leg the waist; the chest alone is met once it stands. Then every plot's connector shows while its wish is met and its
        /// part stands on the grid.
        /// </summary>
        private void YellowRequest(GeoramaPlacedPart[] ArrayFirstPart)
        {
            if (ListArea.Count == 0)
            {
                return;
            }

            GeoramaArea Area = ListArea[0];
            ArrayRequest[0] = CheckRot(ArrayFirstPart[0], ArrayFirstPart[7], 0) && HasPlotInCell(Area, 7, ArrayFirstPart[0], 0, 2)
                && HasPlotInCell(Area, 7, ArrayFirstPart[0], 1, 2);
            ArrayRequest[1] = CheckRot(ArrayFirstPart[1], ArrayFirstPart[5], 0) && HasPlotInCell(Area, 5, ArrayFirstPart[1], 0, -1);
            ArrayRequest[2] = CheckRot(ArrayFirstPart[2], ArrayFirstPart[6], 0) && HasPlotInCell(Area, 6, ArrayFirstPart[2], 0, -1);
            ArrayRequest[3] = CheckRot(ArrayFirstPart[3], ArrayFirstPart[7], 0) && HasPlotInCell(Area, 7, ArrayFirstPart[3], 2, 1)
                && !HasPlotInCell(Area, 7, ArrayFirstPart[3], 2, 0);
            ArrayRequest[4] = CheckRot(ArrayFirstPart[4], ArrayFirstPart[7], 0) && HasPlotInCell(Area, 7, ArrayFirstPart[4], -1, 1)
                && !HasPlotInCell(Area, 7, ArrayFirstPart[4], -1, 0);
            ArrayRequest[5] = CheckRot(ArrayFirstPart[5], ArrayFirstPart[3], 0) && HasPlotInCell(Area, 5, ArrayFirstPart[3], 1, 2);
            ArrayRequest[6] = CheckRot(ArrayFirstPart[6], ArrayFirstPart[4], 0) && HasPlotInCell(Area, 6, ArrayFirstPart[4], 0, 2);
            ArrayRequest[7] = ArrayFirstPart[7] != null;
            ArrayRequest[8] = CheckRot(ArrayFirstPart[8], ArrayFirstPart[7], 0) && HasPlotInCell(Area, 7, ArrayFirstPart[8], 0, -1)
                && HasPlotInCell(Area, 7, ArrayFirstPart[8], 1, -1);
            ArrayRequest[9] = CheckRot(ArrayFirstPart[9], ArrayFirstPart[8], 0) && HasPlotInCell(Area, 9, ArrayFirstPart[8], 0, 1);
            ArrayRequest[10] = CheckRot(ArrayFirstPart[10], ArrayFirstPart[8], 0) && HasPlotInCell(Area, 10, ArrayFirstPart[8], 1, 1);
            ArrayRequest[11] = CheckRot(ArrayFirstPart[11], ArrayFirstPart[9], 0) && HasPlotInCell(Area, 9, ArrayFirstPart[11], 0, -1);
            ArrayRequest[12] = CheckRot(ArrayFirstPart[12], ArrayFirstPart[10], 0) && HasPlotInCell(Area, 10, ArrayFirstPart[12], 0, -1);
            for (int P = 0; P < ArrayConnectorShown.Length; ++P)
            {
                ArrayConnectorShown[P] = ArrayFirstPart[P] != null && ArrayRequest[P] && ArrayFirstPart[P].Position.Y < ConnectorMaximumHeight;
            }
        }

        /// <summary>
        /// CheckPartsRect on GetRectParts' one cell: the plot stands in the cell at Column, Row of the part.
        /// </summary>
        private static bool HasPlotInCell(GeoramaArea Area, int Plot, GeoramaPlacedPart Part, int Column, int Row)
        {
            if (Part == null)
            {
                return false;
            }

            int[] ArrayCell = GetRectCell(Area, Part, Column, Row);
            return Area.HasPlotInRect(Plot, ArrayCell[0], ArrayCell[1], 1, 1);
        }

        /// <summary>
        /// GetRectParts(rect, target, column, row): the cell at Column, Row counted from the corner of the part as if unturned, turned with it
        /// about its centre; a part with an even side has no centre cell, so some turns move the cell back one.
        /// </summary>
        public static int[] GetRectCell(GeoramaArea Area, GeoramaPlacedPart Part, int Column, int Row)
        {
            int GridX = Area.GetColumn(Part.Position);
            int GridZ = Area.GetRow(Part.Position);
            int Turn = Part.Turn;
            int Width = Part.Shape.GetTurnedWidth(0);
            int Height = Part.Shape.GetTurnedHeight(0);
            Column -= Width >> 1;
            Row -= Height >> 1;
            int AdjustX = 0;
            int AdjustZ = 0;
            if (Width % 2 == 1 && Height % 2 == 0)
            {
                if (Turn == -1)
                {
                    AdjustX = -1;
                }

                if (Turn == 2)
                {
                    AdjustZ = -1;
                }
            }

            if (Width % 2 == 0 && Height % 2 == 1)
            {
                if (Turn == 1)
                {
                    AdjustZ = -1;
                }

                if (Turn == 2)
                {
                    AdjustX = -1;
                }
            }

            if (Width % 2 == 0 && Height % 2 == 0)
            {
                if (Turn == -1)
                {
                    AdjustX = -1;
                }

                if (Turn == 1)
                {
                    AdjustZ = -1;
                }

                if (Turn == 2)
                {
                    AdjustX = -1;
                    AdjustZ = -1;
                }
            }

            int OffsetX = Column;
            int OffsetZ = Row;
            if (Turn == 1)
            {
                OffsetX = Row;
                OffsetZ = -Column;
            }
            else if (Turn == 2)
            {
                OffsetX = -Column;
                OffsetZ = -Row;
            }
            else if (Turn == -1)
            {
                OffsetX = -Row;
                OffsetZ = Column;
            }

            return new int[] { GridX + OffsetX + AdjustX, GridZ + OffsetZ + AdjustZ };
        }

        /// <summary>
        /// A house's totem rule: the totem pole's plot stands in the strip in front of the house and the totem is turned as the house plus
        /// TurnOffset.
        /// </summary>
        private bool HasTotemInFront(GeoramaArea Area, GeoramaPlacedPart House, GeoramaPlacedPart Totem, int TotemPlot, int TurnOffset)
        {
            if (House == null || Totem == null)
            {
                return false;
            }

            int[] ArrayRect = GetRectDirParts(Area, House, FrontSide, FrontDepth);
            return Area.HasPlotInRect(TotemPlot, ArrayRect[0], ArrayRect[1], ArrayRect[2], ArrayRect[3]) && CheckRot(House, Totem, TurnOffset);
        }

        /// <summary>
        /// CheckRot: the other part is turned as the part plus TurnOffset quarter turns (from -1 to 2).
        /// </summary>
        public static bool CheckRot(GeoramaPlacedPart Part, GeoramaPlacedPart Other, int TurnOffset)
        {
            if (Part == null || Other == null)
            {
                return false;
            }

            return WrapTurn(TurnOffset + Part.Turn) == Other.Turn;
        }

        /// <summary>
        /// A number of quarter turns brought back between -1 and 2.
        /// </summary>
        public static int WrapTurn(int Turn)
        {
            while (Turn > 2)
            {
                Turn -= 4;
            }

            while (Turn < -1)
            {
                Turn += 4;
            }

            return Turn;
        }

        /// <summary>
        /// GetRectParts: the part's cells and Margin cells around them, as column, row, width and height.
        /// </summary>
        public static int[] GetRectParts(GeoramaArea Area, GeoramaPlacedPart Part, int Margin)
        {
            int Column = Area.GetColumn(Part.Position);
            int Row = Area.GetRow(Part.Position);
            return new int[] { Column - (Part.Width >> 1) - Margin, Row - (Part.Height >> 1) - Margin, Part.Width + Margin * 2, Part.Height + Margin * 2 };
        }

        /// <summary>
        /// GetRectDirParts: the strip Depth cells deep along a side of the part, the side turned with it (0 toward -Z, 1 toward -X, 2 toward
        /// +Z, -1 toward +X), as column, row, width and height.
        /// </summary>
        public static int[] GetRectDirParts(GeoramaArea Area, GeoramaPlacedPart Part, int Side, int Depth)
        {
            int Column = Area.GetColumn(Part.Position);
            int Row = Area.GetRow(Part.Position);
            int Width = Part.Width;
            int Height = Part.Height;
            int Direction = WrapTurn(Side + Part.Turn);
            int Left = Column - (Width >> 1);
            int Top = Row - (Height >> 1);
            if (Direction % 2 != 0)
            {
                if (Direction == 1)
                {
                    return new int[] { Left - Depth, Top, Depth, Height };
                }

                return new int[] { Width + Left, Top, Depth, Height };
            }

            if (Direction == 0)
            {
                return new int[] { Left, Top - Depth, Width, Depth };
            }

            return new int[] { Left, Height + Top, Width, Depth };
        }
    }
}
