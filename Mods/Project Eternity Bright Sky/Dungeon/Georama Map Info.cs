using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a town's mapinfo.cfg says of its georama (LoadEditMapData): the EDITAREA grids and EDITAREA_RECT, the part of each of the 24 plots
    /// (BLD_PARTS, GRD_PARTS, LAKE_PARTS, ROAD_PARTS...) and what kind of ground it is, a plot's own PARTS_INFO cells, the road pieces (ROAD)
    /// and the BUILD lines, the fixed buildings such as Muska Racka's e04h09. A MAPJUMP after a plot's line or a BUILD names the house's
    /// interior (gedit/e04/in/i04h01 for Chief Bonga's). The villagers are its PEOPLE2 lines (with their TALK_EVENT) and PEOPLE_LIST the ones
    /// that may walk outside.
    /// </summary>
    public class GeoramaMapInfo
    {
        /// <summary>
        /// MapPartsSubtype: what ground a plot's part is.
        /// </summary>
        public enum PartSubtypes { None, Road, River, Bridge, Lake, OnRiver }

        public const int PlotCount = 24;

        /// <summary>
        /// The RIVER lines 0 to 7 (parts_work.rivers): pieces 0 to 5 by shape (corner, straight, three ways, four ways, alone, end, as the
        /// roads' order), 6 the bridge and 7 the water cell DrawWater lays on every river, bridge and pond cell.
        /// </summary>
        public const int RiverPieceCount = 8;
        public const int StraightRiverPiece = 1;
        public const int BridgePiece = 6;
        public const int WaterCellPiece = 7;
        public const int AreaCount = 4;

        public readonly List<GeoramaAreaInfo> ListArea;

        /// <summary>
        /// The part each plot places, without ".pts"; empty for a plot with none or one built from its PARTS_INFO alone, as Muska Racka's roads.
        /// </summary>
        public readonly string[] ArrayPlotName;
        public readonly PartSubtypes[] ArrayPlotSubtype;
        public readonly bool[] ArrayPlotDefined;

        /// <summary>
        /// A plot's PARTS_INFO cells, null when the part's own cells stand.
        /// </summary>
        public readonly GeoramaShape[] ArrayPlotShape;

        /// <summary>
        /// The road pieces by how a road cell meets its neighbours (ROAD 0 to 5): corner, straight, three ways, four ways, alone, end.
        /// </summary>
        public readonly string[] ArrayRoadPieceName;
        public readonly List<DungeonGroundPlace> ListBuild;
        public readonly string[] ArrayRiverPieceName;

        /// <summary>
        /// The interior a plot's house opens on (MAPJUMP after its line), empty for none, as Muska Racka's jail (plot 6).
        /// </summary>
        public readonly string[] ArrayPlotInterior;

        /// <summary>
        /// The interior of each BUILD, in their order, empty for none.
        /// </summary>
        public readonly List<string> ListBuildInterior;

        /// <summary>
        /// Every MAPJUMP of each plot's house and of each BUILD (a house may have two doors, as Toan's: i01h01 and i01h011), with the ENTRANCE
        /// that places a door its scene records lack.
        /// </summary>
        public readonly List<DungeonMapJump>[] ArrayPlotMapJump;
        public readonly List<List<DungeonMapJump>> ListBuildMapJump;

        /// <summary>
        /// The villagers by their number (PEOPLE2, at most 16).
        /// </summary>
        public readonly List<GeoramaVillagerInfo> ListVillager;

        /// <summary>
        /// The villagers that may be out in the town, in the cfg's order (PEOPLE_LIST without its -1s).
        /// </summary>
        public readonly List<int> ListPeople;

        /// <summary>
        /// The TIME_TABLE rows of TIME_TABLE_NO 0: who may be out in each part of the day, in order. PEOPLE_LIST's shuffle replaces them; Brownboo,
        /// Yellow Drops and the Moon Factory have only these.
        /// </summary>
        public const int PeriodCount = 4;
        public readonly List<int>[] ArrayTimeTable;

        /// <summary>
        /// The EDITAREA_RECT boxes the building cursor is kept in (up to 8, min and max sorted), as Matataki's three that join its grids.
        /// </summary>
        public readonly List<BoundingBox> ListCursorRect;
        public const int CursorRectLimit = 8;

        public GeoramaMapInfo()
        {
            ListArea = new List<GeoramaAreaInfo>();
            ArrayPlotName = new string[PlotCount];
            ArrayPlotSubtype = new PartSubtypes[PlotCount];
            ArrayPlotDefined = new bool[PlotCount];
            ArrayPlotShape = new GeoramaShape[PlotCount];
            for (int P = 0; P < PlotCount; ++P)
            {
                ArrayPlotName[P] = string.Empty;
            }

            ArrayRoadPieceName = new string[GeoramaArea.RoadPieceCount];
            for (int R = 0; R < ArrayRoadPieceName.Length; ++R)
            {
                ArrayRoadPieceName[R] = string.Empty;
            }

            ListBuild = new List<DungeonGroundPlace>();
            ArrayRiverPieceName = new string[RiverPieceCount];
            for (int R = 0; R < RiverPieceCount; ++R)
            {
                ArrayRiverPieceName[R] = string.Empty;
            }

            ArrayPlotInterior = new string[PlotCount];
            for (int P = 0; P < PlotCount; ++P)
            {
                ArrayPlotInterior[P] = string.Empty;
            }

            ListBuildInterior = new List<string>();
            ArrayPlotMapJump = new List<DungeonMapJump>[PlotCount];
            for (int P = 0; P < PlotCount; ++P)
            {
                ArrayPlotMapJump[P] = new List<DungeonMapJump>();
            }

            ListBuildMapJump = new List<List<DungeonMapJump>>();
            ListVillager = new List<GeoramaVillagerInfo>();
            ListPeople = new List<int>();
            ArrayTimeTable = new List<int>[PeriodCount];
            for (int P = 0; P < PeriodCount; ++P)
            {
                ArrayTimeTable[P] = new List<int>();
            }

            ListCursorRect = new List<BoundingBox>();
        }

        public bool IsTown
        {
            get
            {
                return ListArea.Count > 0;
            }
        }

        /// <summary>
        /// A BLD_PARTS (or GRD_PARTS...) line: the plot and its part, the ".pts" taken off.
        /// </summary>
        public void DefinePlot(int Plot, string PartName, PartSubtypes Subtype)
        {
            if (Plot < 0 || Plot >= PlotCount)
            {
                return;
            }

            int DotIndex = PartName.IndexOf('.');
            if (DotIndex >= 0)
            {
                PartName = PartName.Substring(0, DotIndex);
            }

            ArrayPlotName[Plot] = PartName;
            ArrayPlotSubtype[Plot] = Subtype;
            ArrayPlotDefined[Plot] = true;
        }

        public void SetRoadPiece(int Piece, string PartName)
        {
            if (Piece < 0 || Piece >= ArrayRoadPieceName.Length)
            {
                return;
            }

            int DotIndex = PartName.IndexOf('.');
            if (DotIndex >= 0)
            {
                PartName = PartName.Substring(0, DotIndex);
            }

            ArrayRoadPieceName[Piece] = PartName;
        }

        /// <summary>
        /// CommandRIVER: piece 0 to 7, the ".pts" taken off; the line's last name (the ripple model) is the archive's own extra chunk here.
        /// </summary>
        public void SetRiverPiece(int Piece, string PartName)
        {
            if (Piece < 0 || Piece >= RiverPieceCount)
            {
                return;
            }

            int DotIndex = PartName.IndexOf('.');
            if (DotIndex >= 0)
            {
                PartName = PartName.Substring(0, DotIndex);
            }

            ArrayRiverPieceName[Piece] = PartName;
        }

        /// <summary>
        /// The first plot whose part is a river (the game's search for the river under a bridge), or -1.
        /// </summary>
        public int GetRiverPlot()
        {
            for (int P = 0; P < PlotCount; ++P)
            {
                if (ArrayPlotDefined[P] && ArrayPlotSubtype[P] == PartSubtypes.River)
                {
                    return P;
                }
            }

            return -1;
        }

        /// <summary>
        /// The interior of the plot's house (its first MAPJUMP's), or empty.
        /// </summary>
        public string GetPlotInterior(int Plot)
        {
            if (Plot < 0 || Plot >= PlotCount)
            {
                return string.Empty;
            }

            return ArrayPlotInterior[Plot];
        }

        /// <summary>
        /// The plot whose house opens on the interior, or -1 (a BUILD's or none).
        /// </summary>
        public int GetInteriorPlot(string InteriorName)
        {
            for (int P = 0; P < PlotCount; ++P)
            {
                foreach (DungeonMapJump ActiveMapJump in ArrayPlotMapJump[P])
                {
                    if (ActiveMapJump.MapName == InteriorName)
                    {
                        return P;
                    }
                }
            }

            return -1;
        }
    }
}
