using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The mini map of a random floor, as CDungeonMap's DrawMiniMap and checkMask, CMonstorUnit's DrawMapSymbol and CRandomItem's MapSymbolDraw
    /// draw it: one 16 x 16 tile of the dungeon's mini map sheet per seen cell from 380, 64 on, Toan's arrow turned with him, and the marks of
    /// the closed treasure boxes, the monsters and the items on the ground. A tenth of a world unit is a pixel.
    /// Every 5 ticks the cell Toan stands on is seen, with the whole room it belongs to the first time he enters it; a new floor shows only
    /// its arrival stair. The Map shows the cells not seen yet, darker; the Magical Crystal shows every box and every monster still asleep.
    /// The game's trap circles and Atla marks are not drawn: Bright Sky has neither yet.
    /// </summary>
    public class DungeonMiniMap
    {
        /// <summary>
        /// The map density of the options (minimap_status, 0 to 2; 3 hides the map, which the screen does not draw): cells only the Map shows
        /// at red_table, seen cells at green_table, both and the box marks at an alpha of blue_table. The game starts on 1 (0x40, 0x80, 0x60).
        /// </summary>
        private static readonly int[] ArrayMappedBrightness = { 0x20, 0x40, 0x60 };
        private static readonly int[] ArraySeenBrightness = { 0x60, 0x80, 0xA2 };
        private static readonly int[] ArrayMapAlpha = { 0x40, 0x60, 0xA2 };

        public int Density;

        public const int MapX = 380;
        public const int MapY = 64;
        public const int TileSize = 16;
        public const int MarkX = 384;
        public const int MarkY = 68;
        public const int MarkSize = 8;
        public const float PixelsPerUnit = 0.1f;
        public const int MaskInterval = 5;

        private const int TilesPerRow = 8;
        private const int ArrowX = 388;
        private const int ArrowY = 72;
        private const int ArrowU = 88;
        private const int ArrowV = 96;
        private const int ArrowSize = 12;
        private const int ArrowPivot = 7;
        private const int BoxU = 80;
        private const int BoxV = 96;
        private const int AtlaU = 72;
        private const int AtlaV = 104;
        private const int MonsterU = 72;
        private const int MonsterV = 96;
        private const int ItemU = 0x50;
        private const int ItemV = 0x68;
        private const float ItemOffset = 80f;
        private const int ItemX = 0x184;
        private const int ItemY = 0x48;

        private readonly bool[] ArrayCellSeen;
        private readonly bool[] ArrayRoomSeen;
        private int MaskTicks;

        public DungeonMiniMap()
        {
            ArrayCellSeen = new bool[DungeonFloorLayout.GridSize * DungeonFloorLayout.GridSize];
            ArrayRoomSeen = new bool[DungeonCell.RoomCount];
            MaskTicks = 0;
        }

        /// <summary>
        /// FlushCheckMask: every cell and room is unseen again, but for the stair Toan arrives by.
        /// </summary>
        public void Reset(DungeonFloorLayout Layout)
        {
            for (int C = 0; C < ArrayCellSeen.Length; ++C)
            {
                ArrayCellSeen[C] = Layout.ArrayCell[C].PartNumber == DungeonPartNumbers.StairDown;
            }

            for (int R = 0; R < ArrayRoomSeen.Length; ++R)
            {
                ArrayRoomSeen[R] = false;
            }
        }

        /// <summary>
        /// One tick of play: the game counts the ticks in a static counter and checks the mask when it reaches 5.
        /// </summary>
        public void Update(DungeonFloorLayout Layout, Vector3 PlayerPosition)
        {
            if (MaskTicks >= MaskInterval)
            {
                CheckMask(Layout, PlayerPosition.X, PlayerPosition.Z);
                MaskTicks = 0;
            }

            ++MaskTicks;
        }

        /// <summary>
        /// checkMask: the cell at PositionX, PositionZ is seen, and the room holding it (the last one in the list) is seen whole the first time.
        /// </summary>
        public void CheckMask(DungeonFloorLayout Layout, float PositionX, float PositionZ)
        {
            int Column = GetCellIndex(PositionX);
            int Row = GetCellIndex(PositionZ);
            int RoomIndex = -1;

            for (int R = 0; R < Layout.ListRoom.Count && R < ArrayRoomSeen.Length; ++R)
            {
                DungeonRoom ActiveRoom = Layout.ListRoom[R];
                if (Column >= ActiveRoom.X && Column < ActiveRoom.X + ActiveRoom.Width && Row >= ActiveRoom.Y && Row < ActiveRoom.Y + ActiveRoom.Height)
                {
                    RoomIndex = R;
                }
            }

            if (RoomIndex != -1 && !ArrayRoomSeen[RoomIndex] && Layout.ListRoom[RoomIndex].Width != 0)
            {
                DungeonRoom SeenRoom = Layout.ListRoom[RoomIndex];
                ArrayRoomSeen[RoomIndex] = true;
                for (int Y = SeenRoom.Y; Y < SeenRoom.Y + SeenRoom.Height; ++Y)
                {
                    for (int X = SeenRoom.X; X < SeenRoom.X + SeenRoom.Width; ++X)
                    {
                        SetSeen(X, Y);
                    }
                }
            }

            SetSeen(Column, Row);
        }

        public bool IsCellSeen(int Column, int Row)
        {
            if (!DungeonFloorLayout.IsInside(Column, Row))
            {
                return false;
            }

            return ArrayCellSeen[Column + Row * DungeonFloorLayout.GridSize];
        }

        /// <summary>
        /// The cell's tile on the mini map sheet: its part's first tile plus its quarter turns, eight tiles to a row.
        /// </summary>
        public static Rectangle GetTileSource(DungeonCell Cell, List<int> ListPartMapTile)
        {
            int Tile = Cell.Direction;
            if (Cell.PartNumber >= 0 && Cell.PartNumber < ListPartMapTile.Count)
            {
                Tile += ListPartMapTile[Cell.PartNumber];
            }

            return new Rectangle(Tile % TilesPerRow * TileSize, Tile / TilesPerRow * TileSize, TileSize, TileSize);
        }

        /// <summary>
        /// A box or monster mark's top left corner: a tenth of the position, from 384, 68.
        /// </summary>
        public static Point GetMarkPosition(Vector3 Position)
        {
            return new Point((int)(PixelsPerUnit * Position.X) + MarkX, (int)(PixelsPerUnit * Position.Z) + MarkY);
        }

        /// <summary>
        /// Whether a monster's mark shows: a living monster out of its box, awake (state 2), or any of them with the Magical Crystal.
        /// </summary>
        public static bool IsMonsterMarked(DungeonMonster MarkedMonster, bool HasMagicalCrystal)
        {
            if (MarkedMonster.IsDead || MarkedMonster.IsHiddenInBox)
            {
                return false;
            }

            return HasMagicalCrystal || MarkedMonster.IsAwake;
        }

        public void Draw(CustomSpriteBatch g, Texture2D TileSheet, Texture2D ItemPackSheet, DungeonFloorLayout Layout, List<int> ListPartMapTile, Vector3 PlayerPosition,
            float PlayerFacing, bool HasMap, bool HasMagicalCrystal, List<DungeonTreasureBox> ListBox, List<DungeonAtlaBall> ListAtlaBall, List<DungeonMonster> ListMonster,
            List<DungeonDrop> ListDrop)
        {
            if (TileSheet != null)
            {
                DrawCells(g, TileSheet, Layout, ListPartMapTile, HasMap);
            }

            if (ItemPackSheet == null)
            {
                return;
            }

            DrawArrow(g, ItemPackSheet, PlayerPosition, PlayerFacing, Color.White);
            DrawBoxes(g, ItemPackSheet, Layout, HasMagicalCrystal, ListBox);
            DrawAtla(g, ItemPackSheet, Layout, HasMagicalCrystal, ListAtlaBall);

            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (IsMonsterMarked(ActiveMonster, HasMagicalCrystal))
                {
                    Point Mark = GetMarkPosition(ActiveMonster.Position);
                    g.Draw(ItemPackSheet, new Rectangle(Mark.X, Mark.Y, MarkSize, MarkSize), new Rectangle(MonsterU, MonsterV, MarkSize, MarkSize), Color.White);
                }
            }

            //MapSymbolDraw: every item on the ground but money, 80 up and left of where the other marks would be, from 0x184, 0x48.
            foreach (DungeonDrop ActiveDrop in ListDrop)
            {
                if (ActiveDrop.Kind == DungeonDrop.DropKinds.Money)
                {
                    continue;
                }

                int X = (int)(PixelsPerUnit * (ActiveDrop.Position.X - ItemOffset)) + ItemX;
                int Y = (int)(PixelsPerUnit * (ActiveDrop.Position.Z - ItemOffset)) + ItemY;
                g.Draw(ItemPackSheet, new Rectangle(X, Y, MarkSize, MarkSize), new Rectangle(ItemU, ItemV, MarkSize, MarkSize), Color.White);
            }
        }

        private int GetDensity()
        {
            return Math.Max(0, Math.Min(ArrayMapAlpha.Length - 1, Density));
        }

        private int GetMapAlpha()
        {
            return ArrayMapAlpha[GetDensity()];
        }

        private void DrawCells(CustomSpriteBatch g, Texture2D TileSheet, DungeonFloorLayout Layout, List<int> ListPartMapTile, bool HasMap)
        {
            int SeenBrightness = ArraySeenBrightness[GetDensity()];
            int MappedBrightness = ArrayMappedBrightness[GetDensity()];
            Color SeenColor = BrightSkyInterface.GetColor(SeenBrightness, SeenBrightness, SeenBrightness, GetMapAlpha());
            Color MappedColor = BrightSkyInterface.GetColor(MappedBrightness, MappedBrightness, MappedBrightness, GetMapAlpha());

            for (int Row = 0; Row < DungeonFloorLayout.GridSize; ++Row)
            {
                for (int Column = 0; Column < DungeonFloorLayout.GridSize; ++Column)
                {
                    DungeonCell ActiveCell = Layout.GetCell(Column, Row);
                    bool IsSeen = ArrayCellSeen[Column + Row * DungeonFloorLayout.GridSize];
                    Color CellColor = SeenColor;
                    if (HasMap && !IsSeen)
                    {
                        IsSeen = true;
                        CellColor = MappedColor;
                    }

                    if (ActiveCell.PartNumber == DungeonCell.NoPart || !IsSeen)
                    {
                        continue;
                    }

                    Rectangle Destination = new Rectangle(Column * TileSize + MapX, Row * TileSize + MapY, TileSize, TileSize);
                    g.Draw(TileSheet, Destination, GetTileSource(ActiveCell, ListPartMapTile), CellColor);
                }
            }
        }

        /// <summary>
        /// The other player on the map, its arrow in another colour.
        /// </summary>
        public void DrawPartner(CustomSpriteBatch g, Texture2D ItemPackSheet, Vector3 PartnerPosition, float PartnerFacing)
        {
            if (ItemPackSheet != null)
            {
                DrawArrow(g, ItemPackSheet, PartnerPosition, PartnerFacing, Color.DeepSkyBlue);
            }
        }

        /// <summary>
        /// Toan's arrow, 12 x 12 drawn over 13 x 13 around its pivot (7, 7) at a tenth of his position from 388, 72. The game turns each corner
        /// to (y cos a + x sin a, x cos a - y sin a), a mirror then a turn of pi / 2 - a: facing +Z (0) the arrow, which points right on the
        /// sheet, points down.
        /// </summary>
        private static void DrawArrow(CustomSpriteBatch g, Texture2D ItemPackSheet, Vector3 PlayerPosition, float PlayerFacing, Color ArrowColor)
        {
            float Scale = (ArrowSize + 1f) / ArrowSize;
            float OriginX = ArrowPivot / Scale;
            Vector2 Origin = new Vector2(OriginX, ArrowSize - OriginX);
            Vector2 Pivot = new Vector2((int)(PlayerPosition.X * PixelsPerUnit + ArrowX), (int)(PlayerPosition.Z * PixelsPerUnit + ArrowY));
            g.Draw(ItemPackSheet, Pivot, new Rectangle(ArrowU, ArrowV, ArrowSize, ArrowSize), ArrowColor, MathHelper.PiOver2 - PlayerFacing, Origin, Scale,
                SpriteEffects.FlipVertically, 0f);
        }

        /// <summary>
        /// Each closed box (a mimic's too) on a cell with a part that is seen, or every one with the Magical Crystal.
        /// </summary>
        private void DrawBoxes(CustomSpriteBatch g, Texture2D ItemPackSheet, DungeonFloorLayout Layout, bool HasMagicalCrystal, List<DungeonTreasureBox> ListBox)
        {
            Color BoxColor = BrightSkyInterface.GetAlpha(GetMapAlpha());

            foreach (DungeonTreasureBox ActiveBox in ListBox)
            {
                if (!ActiveBox.IsUsed || !ActiveBox.IsClosed)
                {
                    continue;
                }

                int Column = GetCellIndex(ActiveBox.Position.X);
                int Row = GetCellIndex(ActiveBox.Position.Z);
                bool IsShown = IsCellSeen(Column, Row) || HasMagicalCrystal;
                if (Layout.GetCell(Column, Row).PartNumber == DungeonCell.NoPart || !IsShown)
                {
                    continue;
                }

                Point Mark = GetMarkPosition(ActiveBox.Position);
                g.Draw(ItemPackSheet, new Rectangle(Mark.X, Mark.Y, MarkSize, MarkSize), new Rectangle(BoxU, BoxV, MarkSize, MarkSize), BoxColor);
            }
        }

        /// <summary>
        /// Each of the first eight Atla balls still there, as the boxes are shown, in their colour.
        /// </summary>
        private void DrawAtla(CustomSpriteBatch g, Texture2D ItemPackSheet, DungeonFloorLayout Layout, bool HasMagicalCrystal, List<DungeonAtlaBall> ListAtlaBall)
        {
            Color AtlaColor = BrightSkyInterface.GetAlpha(GetMapAlpha());

            for (int A = 0; A < ListAtlaBall.Count && A < DungeonAtlaBalls.MiniMapCount; ++A)
            {
                DungeonAtlaBall ActiveBall = ListAtlaBall[A];
                if (!ActiveBall.IsUsed)
                {
                    continue;
                }

                int Column = GetCellIndex(ActiveBall.Position.X);
                int Row = GetCellIndex(ActiveBall.Position.Z);
                bool IsShown = IsCellSeen(Column, Row) || HasMagicalCrystal;
                if (Layout.GetCell(Column, Row).PartNumber == DungeonCell.NoPart || !IsShown)
                {
                    continue;
                }

                Point Mark = GetMarkPosition(ActiveBall.Position);
                g.Draw(ItemPackSheet, new Rectangle(Mark.X, Mark.Y, MarkSize, MarkSize), new Rectangle(AtlaU, AtlaV, MarkSize, MarkSize), AtlaColor);
            }
        }

        private void SetSeen(int Column, int Row)
        {
            if (DungeonFloorLayout.IsInside(Column, Row))
            {
                ArrayCellSeen[Column + Row * DungeonFloorLayout.GridSize] = true;
            }
        }

        /// <summary>
        /// The grid cell of a world coordinate, (80 + it) / 160 cut toward zero as the game casts it.
        /// </summary>
        private static int GetCellIndex(float Coordinate)
        {
            return (int)((DungeonFloorLayout.CellSize / 2f + Coordinate) / DungeonFloorLayout.CellSize);
        }
    }
}
