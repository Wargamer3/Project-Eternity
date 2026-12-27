using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CMiniMapSymbol and MinimapVisTest: the floor's mini map, one 16 x 16 tile of the floor's minimap1 picture to each placed part, centred on
    /// Max. A cell shows once Max has stood in it or next to it (unless a wall of its part's MOVE_FLAG is in the way) or inside its room. Monsters
    /// within their clip distance show as red marks over the cells already seen, and Max as an arrow turned his way. Select (here M) cycles
    /// the map off, small at the right and large in the middle (SV_CONFIG_MAP_*, small by default).
    /// </summary>
    public class ActionMiniMap
    {
        public enum MapModes { Off, Small, Large }

        private const int TileSize = 16;
        private const int TilesPerRow = 16;
        private const int OpenDoorTileOffset = 4;

        /// <summary>
        /// CMiniMapSymbol's blink_cnt: counted at each drawing, back to 0 past 30; a blinking mark shows below 16.
        /// </summary>
        private const int BlinkCycle = 30;
        private const int BlinkShownCount = 16;

        /// <summary>
        /// The marks of Spheda, the distortion's a little larger than the ball's.
        /// </summary>
        private const int PinMarkSize = 14;
        private const int MarkSize = 10;

        private readonly List<Vector3> ListTilePosition;
        private readonly List<int> ListTile;
        private readonly List<int> ListTileCell;
        private Texture2D TileSheet;
        private bool[] ArrayVisible;
        private int[] ArrayWall;
        private bool[] ArrayHidden;
        private GridFloor Floor;
        private int GridWidth;
        private int GridHeight;
        private int BlinkCount;

        public MapModes Mode;

        public ActionMiniMap()
        {
            ListTilePosition = new List<Vector3>();
            ListTile = new List<int>();
            ListTileCell = new List<int>();
            TileSheet = null;
            ArrayVisible = new bool[0];
            ArrayWall = new int[0];
            ArrayHidden = new bool[0];
            Floor = null;
            GridWidth = 0;
            GridHeight = 0;
            BlinkCount = 0;
            Mode = MapModes.Small;
        }

        /// <summary>
        /// SetMapInfo for a new floor: every cell unseen, each placed part given its floor's tile, the walls taken from the parts' MOVE_FLAG.
        /// </summary>
        public void SetFloor(GridFloor Floor, string FloorName, Texture2D TileSheet)
        {
            this.Floor = Floor;
            this.TileSheet = TileSheet;
            GridWidth = Floor.Generator.GridWidth;
            GridHeight = Floor.Generator.GridHeight;
            ArrayVisible = new bool[GridWidth * GridHeight];
            ArrayWall = new int[GridWidth * GridHeight];
            ArrayHidden = new bool[GridWidth * GridHeight];
            ListTilePosition.Clear();
            ListTile.Clear();
            ListTileCell.Clear();

            int[] ArrayTile = GridMiniMapTable.GetTiles(FloorName);
            for (int R = 0; R < GridHeight; ++R)
            {
                for (int C = 0; C < GridWidth; ++C)
                {
                    int CellIndex = R * GridWidth + C;
                    GridFloorCell ActiveCell = Floor.Generator.GetCell(C, R);
                    ArrayHidden[CellIndex] = (ActiveCell.Attribute & GridRoomLayout.AttributeHidden) != 0;
                    if (ActiveCell.Part < 0 || ActiveCell.Part >= Floor.Generator.ListPartsInfo.Count)
                    {
                        continue;
                    }

                    GridMapTemplate ActiveTemplate = Floor.Map.GetTemplate(Floor.Generator.ListPartsInfo[ActiveCell.Part].Name);
                    if (ActiveTemplate != null)
                    {
                        ArrayWall[CellIndex] = ActiveTemplate.MoveFlag;
                    }

                    if (ArrayTile == null || ActiveCell.Part >= ArrayTile.Length || ArrayTile[ActiveCell.Part] == GridMiniMapTable.NoTile)
                    {
                        continue;
                    }

                    ListTilePosition.Add(Floor.GetCellCenter(C, R));
                    ListTile.Add(ArrayTile[ActiveCell.Part]);
                    ListTileCell.Add(CellIndex);
                }
            }
        }

        /// <summary>
        /// The Select button: off, small, large and off again.
        /// </summary>
        public void CycleMode()
        {
            Mode = GetNextMode(Mode);
        }

        public static MapModes GetNextMode(MapModes OldMode)
        {
            if (OldMode == MapModes.Off)
            {
                return MapModes.Small;
            }

            if (OldMode == MapModes.Small)
            {
                return MapModes.Large;
            }

            return MapModes.Off;
        }

        /// <summary>
        /// What the other player's map of the same floor already shows.
        /// </summary>
        public void CopySight(ActionMiniMap OtherMap)
        {
            Array.Copy(OtherMap.ArrayVisible, ArrayVisible, ArrayVisible.Length);
        }

        /// <summary>
        /// MINIMAP_REVEAL_ROOMS (the Map picked up): every cell of the floor shown.
        /// </summary>
        public void RevealRooms()
        {
            for (int C = 0; C < ArrayVisible.Length; ++C)
            {
                ArrayVisible[C] = true;
            }
        }

        /// <summary>
        /// MinimapDoorOpen: the locked door's cell takes the tile of its open part (4 before it) and loses the wall on the side its corridor comes
        /// from.
        /// </summary>
        public void OpenDoor(int Column, int Row)
        {
            int CellIndex = Row * GridWidth + Column;
            int TileIndex = ListTileCell.IndexOf(CellIndex);
            if (TileIndex >= 0)
            {
                ListTile[TileIndex] -= OpenDoorTileOffset;
            }

            switch (Floor.Generator.GetCell(Column, Row).Link)
            {
                case GridPartsInfo.SideNegativeZ:
                    ArrayWall[CellIndex] &= ~GridMapTemplate.WallNegativeZ;
                    break;

                case GridPartsInfo.SidePositiveZ:
                    ArrayWall[CellIndex] &= ~GridMapTemplate.WallPositiveZ;
                    break;

                case GridPartsInfo.SidePositiveX:
                    ArrayWall[CellIndex] &= ~GridMapTemplate.WallPositiveX;
                    break;

                case GridPartsInfo.SideNegativeX:
                    ArrayWall[CellIndex] &= ~GridMapTemplate.WallNegativeX;
                    break;
            }
        }

        /// <summary>
        /// MinimapVisTest, each tick at Max's place.
        /// </summary>
        public void CheckSight(Vector3 Position)
        {
            if (Floor == null || ArrayVisible.Length == 0)
            {
                return;
            }

            int X = GetCellX(Position);
            int Z = GetCellZ(Position);
            if (X < 0)
            {
                X = 0;
            }

            if (Z < 0)
            {
                Z = 0;
            }

            if (X >= GridWidth || Z >= GridHeight)
            {
                return;
            }

            int CellIndex = Z * GridWidth + X;
            ArrayVisible[CellIndex] = true;
            if (Z > 0 && (ArrayWall[CellIndex - GridWidth] & GridMapTemplate.WallPositiveZ) == 0)
            {
                ArrayVisible[CellIndex - GridWidth] = true;
            }

            if (Z < GridHeight - 1 && (ArrayWall[CellIndex + GridWidth] & GridMapTemplate.WallNegativeZ) == 0)
            {
                ArrayVisible[CellIndex + GridWidth] = true;
            }

            if (X > 0 && (ArrayWall[CellIndex - 1] & GridMapTemplate.WallPositiveX) == 0)
            {
                ArrayVisible[CellIndex - 1] = true;
            }

            if (X < GridWidth - 1 && (ArrayWall[CellIndex + 1] & GridMapTemplate.WallNegativeX) == 0)
            {
                ArrayVisible[CellIndex + 1] = true;
            }

            if ((Floor.Generator.GenerationFlags & GridFloorGenerator.FlagPresetFloor) != 0)
            {
                return;
            }

            foreach (GridFloorRoom ActiveRoom in Floor.Generator.ListRoom)
            {
                if (X >= ActiveRoom.Column && Z >= ActiveRoom.Row && X < ActiveRoom.Column + ActiveRoom.Width && Z < ActiveRoom.Row + ActiveRoom.Height)
                {
                    for (int R = 0; R < ActiveRoom.Height; ++R)
                    {
                        for (int C = 0; C < ActiveRoom.Width; ++C)
                        {
                            int RoomCell = (ActiveRoom.Row + R) * GridWidth + ActiveRoom.Column + C;
                            if (RoomCell >= 0 && RoomCell < ArrayVisible.Length)
                            {
                                ArrayVisible[RoomCell] = true;
                            }
                        }
                    }
                }
            }
        }

        private int GetCellX(Vector3 Position)
        {
            return (int)((Position.X + 0.5f * Floor.CellWidth) / Floor.CellWidth);
        }

        private int GetCellZ(Vector3 Position)
        {
            return (int)((Position.Z + 0.5f * Floor.CellDepth) / Floor.CellDepth);
        }

        private bool IsCellVisible(Vector3 Position)
        {
            int X = GetCellX(Position);
            int Z = GetCellZ(Position);
            if (X < 0 || Z < 0 || X >= GridWidth || Z >= GridHeight)
            {
                return false;
            }

            return ArrayVisible[Z * GridWidth + X];
        }

        /// <summary>
        /// The map around Center (Max's place), the monsters' marks and Max's arrow turned by Facing. A mark shows on a cell seen, or anywhere
        /// once the Magic Crystal showed the symbols (MINIMAP_REVEAL_SYMBOLS); a blinking one (MINIMAP_SYMBOL_MONSTER_BLINK) shows for 16 of
        /// every 31 drawings (blink_cnt). The brown marks of the unopened treasure boxes (MINIMAP_SYMBOL_TREASURE_BOX) and the random circles'
        /// yellow ones (MINIMAP_SYMBOL_RANDOM_CIRCLE) follow the monsters', then the geostone's pink one.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface, Vector3 Center, float Facing, List<Vector3> ListMonsterPosition,
            List<bool> ListMonsterBlink, List<Vector3> ListBoxPosition, List<Vector3> ListCirclePosition, List<Vector3> ListGeostonePosition,
            List<Vector3> ListPartnerPosition, bool IsSymbolRevealed, StoryEventSpheda Spheda)
        {
            if (Mode == MapModes.Off || Floor == null)
            {
                return;
            }

            int X = 436;
            int Y = 144;
            int Width = 112;
            int Height = 112;
            if (Mode == MapModes.Large)
            {
                X = 336;
                Y = 212;
                Width = 320;
                Height = 280;
            }

            Rectangle Clip = new Rectangle(X - Width / 2, Y - Height / 2, Width, Height);
            Interface.BeginClipped(g, Clip);
            DrawTiles(g, Interface, new Point(X, Y), Center);

            Color MonsterColor = BrightSkyInterface.GetColor(255, 0, 0, 0x80);
            for (int M = 0; M < ListMonsterPosition.Count; ++M)
            {
                Vector3 MonsterPosition = ListMonsterPosition[M];
                if ((!IsCellVisible(MonsterPosition) && !IsSymbolRevealed) || (ListMonsterBlink[M] && BlinkCount >= BlinkShownCount))
                {
                    continue;
                }

                DrawMark(g, Interface, new Point(X, Y), Center, MonsterPosition, MarkSize, MonsterColor);
            }

            DrawMarks(g, Interface, new Point(X, Y), Center, ListBoxPosition, BrightSkyInterface.GetColor(96, 64, 0, 0x80), IsSymbolRevealed);
            DrawMarks(g, Interface, new Point(X, Y), Center, ListCirclePosition, BrightSkyInterface.GetColor(255, 255, 0, 0x80), IsSymbolRevealed);
            DrawMarks(g, Interface, new Point(X, Y), Center, ListGeostonePosition, BrightSkyInterface.GetColor(255, 0, 180, 0x80), IsSymbolRevealed);

            DrawMarks(g, Interface, new Point(X, Y), Center, ListPartnerPosition, BrightSkyInterface.GetColor(64, 128, 255, 0x80), true);

            if (Spheda.IsPlaying)
            {
                DrawSpheda(g, Interface, new Point(X, Y), Center, Spheda);
            }

            DrawArrow(g, Interface, new Vector2(X + 8, Y + 8), Facing);
            g.End();
            StepBlink();
        }

        /// <summary>
        /// The map of a shot of Spheda (CSphida::Draw): around the place the player looks at, with the ball, the distortion, the way the ball would take and
        /// where the character stands.
        /// </summary>
        public void DrawShot(CustomSpriteBatch g, BrightSky2Interface Interface, StoryEventSpheda Spheda, Vector3 PlayerPosition, float Facing)
        {
            if (Spheda.MapMode == MapModes.Off || Floor == null)
            {
                return;
            }

            Point Middle = new Point(420, 160);
            Point Size = new Point(144, 144);
            if (Spheda.MapMode == MapModes.Large)
            {
                Middle = new Point(256, 230);
                Size = new Point(320, 280);
            }

            Interface.BeginClipped(g, new Rectangle(Middle.X - Size.X / 2, Middle.Y - Size.Y / 2, Size.X, Size.Y));
            DrawTiles(g, Interface, Middle, Spheda.MapCenter);
            DrawSpheda(g, Interface, Middle, Spheda.MapCenter, Spheda);
            if (Spheda.IsLineShown)
            {
                foreach (Vector3 LinePoint in Spheda.ListLinePoint)
                {
                    DrawMark(g, Interface, Middle, Spheda.MapCenter, LinePoint, MarkSize, BrightSkyInterface.GetColor(255, 0, 0, 0x80));
                }
            }

            Point PlayerPlace = GetMapPlace(Middle, Spheda.MapCenter, PlayerPosition);
            DrawArrow(g, Interface, new Vector2(PlayerPlace.X, PlayerPlace.Y), Facing);
            g.End();
            StepBlink();
        }

        private void DrawTiles(CustomSpriteBatch g, BrightSky2Interface Interface, Point Middle, Vector3 Center)
        {
            for (int T = 0; T < ListTile.Count; ++T)
            {
                int CellIndex = ListTileCell[T];
                if (ArrayHidden[CellIndex] || !ArrayVisible[CellIndex])
                {
                    continue;
                }

                Vector3 Delta = ListTilePosition[T] - Center;
                int TileX = (int)(Middle.X + TileSize * (Delta.X / Floor.CellWidth));
                int TileY = (int)(Middle.Y + TileSize * (Delta.Z / Floor.CellDepth));
                int Tile = ListTile[T];
                Interface.DrawRect(g, TileSheet, TileX, TileY, TileSize, TileSize, (Tile % TilesPerRow) * TileSize, (Tile / TilesPerRow) * TileSize,
                    BrightSkyInterface.GetAlpha(0x80));
            }
        }

        /// <summary>
        /// The distortion and the ball, each of its colour, on cells seen or not. The ball blinks.
        /// </summary>
        private void DrawSpheda(CustomSpriteBatch g, BrightSky2Interface Interface, Point Middle, Vector3 Center, StoryEventSpheda Spheda)
        {
            Color PinMark = BrightSkyInterface.GetColor(0, 64, 255, 0x80);
            if (Spheda.PinColor == StoryEventSpheda.Red)
            {
                PinMark = BrightSkyInterface.GetColor(255, 0, 0, 0x80);
            }

            DrawMark(g, Interface, Middle, Center, Spheda.PinPosition, PinMarkSize, PinMark);
            if (BlinkCount >= BlinkShownCount)
            {
                return;
            }

            Color BallMark = BrightSkyInterface.GetColor(0, 0, 255, 0x80);
            if (Spheda.BallColor == StoryEventSpheda.Red)
            {
                BallMark = BrightSkyInterface.GetColor(255, 0, 0, 0x80);
            }

            DrawMark(g, Interface, Middle, Center, Spheda.BallPosition, MarkSize, BallMark);
        }

        /// <summary>
        /// Where a place of the floor is on the map centred at Middle.
        /// </summary>
        private Point GetMapPlace(Point Middle, Vector3 Center, Vector3 Position)
        {
            Vector3 Delta = Position - Center;
            return new Point(Middle.X + (int)(TileSize * (Delta.X / Floor.CellWidth)) + TileSize / 2, Middle.Y + (int)(TileSize * (Delta.Z / Floor.CellDepth)) + TileSize / 2);
        }

        private void DrawMark(CustomSpriteBatch g, BrightSky2Interface Interface, Point Middle, Vector3 Center, Vector3 Position, int Size, Color MarkColor)
        {
            Point Place = GetMapPlace(Middle, Center, Position);
            Interface.DrawStretch(g, Interface.FrameSheet, Place.X - Size / 2, Place.Y - Size / 2, Size, Size, 0xBA, 0xF6, 10, 10, MarkColor);
        }

        private static void DrawArrow(CustomSpriteBatch g, BrightSky2Interface Interface, Vector2 Place, float Facing)
        {
            Interface.DrawTurned(g, Interface.FrameSheet, Place, 12f, 14f, new Rectangle(0xC4, 0xF2, 12, 14), Facing, BrightSkyInterface.GetAlpha(0x60));
        }

        private void StepBlink()
        {
            ++BlinkCount;
            if (BlinkCount > BlinkCycle)
            {
                BlinkCount = 0;
            }
        }

        /// <summary>
        /// The marks of one kind over the cells seen, on the map centred at Middle.
        /// </summary>
        private void DrawMarks(CustomSpriteBatch g, BrightSky2Interface Interface, Point Middle, Vector3 Center, List<Vector3> ListPosition, Color MarkColor,
            bool IsSymbolRevealed)
        {
            foreach (Vector3 MarkPosition in ListPosition)
            {
                if (!IsCellVisible(MarkPosition) && !IsSymbolRevealed)
                {
                    continue;
                }

                DrawMark(g, Interface, Middle, Center, MarkPosition, MarkSize, MarkColor);
            }
        }
    }
}
