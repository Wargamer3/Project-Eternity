using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The map of a dungeon (menu/dngmap/dmap0.cfg, CDngFloorManager): its floors and the passages between them, which give each floor its ways on.
    /// </summary>
    public class GridDungeonMap
    {
        public const int Up = 0;
        public const int Down = 1;
        public const int Left = 2;
        public const int Right = 3;

        /// <summary>
        /// GetNextGlid: from a floor the passage lies on the side of the linked floor, or else on one of the two sides beside it.
        /// </summary>
        private static readonly int[][] ArrayUsualSearchSide =
        {
            new int[] { Up, Left, Right },
            new int[] { Down, Left, Right },
            new int[] { Left, Up, Down },
            new int[] { Right, Up, Down },
        };

        /// <summary>
        /// The canyon and the cave look at the two sides beside it in another order.
        /// </summary>
        private static readonly int[][] ArrayCanyonSearchSide =
        {
            new int[] { Up, Left, Right },
            new int[] { Down, Right, Left },
            new int[] { Left, Down, Up },
            new int[] { Right, Up, Down },
        };
        private static readonly int[][] ArrayCaveSearchSide =
        {
            new int[] { Up, Left, Right },
            new int[] { Down, Right, Left },
            new int[] { Left, Up, Down },
            new int[] { Right, Up, Down },
        };

        /// <summary>
        /// The kinds of floors by their names in RI_OP.
        /// </summary>
        private static readonly string[] ArrayFloorKindName = { string.Empty, "start", "exit", "boss", "sub" };

        /// <summary>
        /// GetDngMapNextFloorID's answer for a way on that leads nowhere.
        /// </summary>
        public const int NoNextFloor = 0;

        public readonly List<GridDungeonMapCell> ListCell;
        private readonly int[][] ArraySearchSide;

        public GridDungeonMap(int DungeonNumber, string MapPath, List<string> ListLoadError)
        {
            ListCell = new List<GridDungeonMapCell>();
            ArraySearchSide = ArrayUsualSearchSide;
            if (DungeonNumber == GridDungeon.StarlightCanyon)
            {
                ArraySearchSide = ArrayCanyonSearchSide;
            }
            else if (DungeonNumber == GridDungeon.OceanCave)
            {
                ArraySearchSide = ArrayCaveSearchSide;
            }

            if (!File.Exists(MapPath))
            {
                ListLoadError.Add("Missing " + MapPath);
                return;
            }

            GridDungeonMapCell ActiveCell = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(LatinText.Encoding.GetString(File.ReadAllBytes(MapPath))))
            {
                switch (ActiveStatement.Tag)
                {
                    case "GI":
                        ActiveCell = new GridDungeonMapCell(ActiveStatement.GetInteger(0) != 0, ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2));
                        ListCell.Add(ActiveCell);
                        break;

                    case "RI":
                        ActiveCell.FloorNumber = ActiveStatement.GetInteger(0);
                        ActiveCell.Order = ActiveStatement.GetInteger(1);
                        break;

                    case "RI_LINK":
                        for (int S = 0; S < GridDungeonMapCell.SideCount; ++S)
                        {
                            ActiveCell.ArrayLinkedFloor[S] = ActiveStatement.GetInteger(S);
                        }

                        break;

                    case "RI_KEYROOM":
                        for (int S = 0; S < GridDungeonMapCell.SideCount; ++S)
                        {
                            ActiveCell.ArrayKeyFloor[S] = ActiveStatement.GetInteger(S);
                        }

                        break;

                    case "RI_TEX":
                        ActiveCell.PictureNumber = ActiveStatement.GetInteger(0);
                        break;

                    case "RI_OP":
                        ActiveCell.FloorKind = (GridDungeonMapCell.FloorKinds)Array.IndexOf(ArrayFloorKindName, ActiveStatement.GetText(0));
                        break;

                    case "RT":
                        ActiveCell.Route = ActiveStatement.GetInteger(0);
                        ActiveCell.Shape = ActiveStatement.GetInteger(1);
                        ActiveCell.IsMarkShown = ActiveStatement.GetInteger(2) != 0;
                        break;
                }
            }
        }

        public GridDungeonMapCell GetFloorCell(int FloorNumber)
        {
            foreach (GridDungeonMapCell ActiveCell in ListCell)
            {
                if (ActiveCell.IsFloor && ActiveCell.FloorNumber == FloorNumber)
                {
                    return ActiveCell;
                }
            }

            return null;
        }

        private GridDungeonMapCell GetCell(int Column, int Row)
        {
            foreach (GridDungeonMapCell ActiveCell in ListCell)
            {
                if (ActiveCell.Column == Column && ActiveCell.Row == Row)
                {
                    return ActiveCell;
                }
            }

            return null;
        }

        private GridDungeonMapCell GetCellBeside(GridDungeonMapCell ActiveCell, int Side)
        {
            switch (Side)
            {
                case Up:
                    return GetCell(ActiveCell.Column, ActiveCell.Row - 1);

                case Down:
                    return GetCell(ActiveCell.Column, ActiveCell.Row + 1);

                case Left:
                    return GetCell(ActiveCell.Column - 1, ActiveCell.Row);

                default:
                    return GetCell(ActiveCell.Column + 1, ActiveCell.Row);
            }
        }

        /// <summary>
        /// The passage from a floor toward the one linked on a side, or null when that floor does not come after it.
        /// </summary>
        private GridDungeonMapCell GetPassage(GridDungeonMapCell FloorCell, int Side)
        {
            GridDungeonMapCell LinkedCell = GetFloorCell(FloorCell.ArrayLinkedFloor[Side]);
            if (LinkedCell == null || LinkedCell.Order <= FloorCell.Order)
            {
                return null;
            }

            foreach (int SearchSide in ArraySearchSide[Side])
            {
                GridDungeonMapCell PassageCell = GetCellBeside(FloorCell, SearchSide);
                if (PassageCell != null)
                {
                    if (PassageCell.IsFloor)
                    {
                        return null;
                    }

                    return PassageCell;
                }
            }

            return null;
        }

        /// <summary>
        /// The passages from a floor to the one linked on a side, one after the other.
        /// </summary>
        public List<GridDungeonMapCell> GetPassages(GridDungeonMapCell FloorCell, int Side)
        {
            List<GridDungeonMapCell> ListPassage = new List<GridDungeonMapCell>();
            GridDungeonMapCell ActiveCell = FloorCell;
            int ActiveSide = Side;
            while (ActiveCell != null)
            {
                GridDungeonMapCell NextCell = null;
                foreach (int SearchSide in ArraySearchSide[ActiveSide])
                {
                    NextCell = GetCellBeside(ActiveCell, SearchSide);
                    if (NextCell != null)
                    {
                        ActiveSide = SearchSide;
                        break;
                    }
                }

                ActiveCell = null;
                if (NextCell != null && !NextCell.IsFloor && !ListPassage.Contains(NextCell))
                {
                    ListPassage.Add(NextCell);
                    ActiveCell = NextCell;
                }
            }

            return ListPassage;
        }

        /// <summary>
        /// GetDngMapNextFloorID: the floor a way on leads to, or NoNextFloor.
        /// </summary>
        public int GetNextFloor(int FloorNumber, int Route)
        {
            GridDungeonMapCell FloorCell = GetFloorCell(FloorNumber);
            if (FloorCell == null)
            {
                return NoNextFloor;
            }

            for (int S = 0; S < GridDungeonMapCell.SideCount; ++S)
            {
                GridDungeonMapCell PassageCell = GetPassage(FloorCell, S);
                if (PassageCell != null && PassageCell.Route == Route)
                {
                    return FloorCell.ArrayLinkedFloor[S];
                }
            }

            return NoNextFloor;
        }

        /// <summary>
        /// GetDngMapNextRoot: the ways on of a floor, one bit to each.
        /// </summary>
        public int GetRouteBits(int FloorNumber)
        {
            GridDungeonMapCell FloorCell = GetFloorCell(FloorNumber);
            int RouteBits = 0;
            if (FloorCell == null)
            {
                return RouteBits;
            }

            for (int S = 0; S < GridDungeonMapCell.SideCount; ++S)
            {
                GridDungeonMapCell PassageCell = GetPassage(FloorCell, S);
                if (PassageCell != null)
                {
                    RouteBits |= 1 << PassageCell.Route;
                }
            }

            return RouteBits;
        }
    }
}
