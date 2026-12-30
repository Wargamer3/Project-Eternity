using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Where a board stands in a world, so its matches are played there. The file of the places is in the folder of the world.
    /// </summary>
    public sealed class BoardPlace
    {
        private const string PlacesFileName = "Boards.ini";
        // Someone this close to a board would show through its edge.
        private const float CoveredMargin = 0.6f * PracticeMath.UnitsPerMeter;

        // In the space of the world: X and Y on the ground, then the height. The corner of the first tile of the board.
        public readonly Vector3 Position;
        // The length of a tile in the world.
        public readonly float TileLength;
        // The name of the building that shows the board in the world. Empty for a board that is only there during its duels.
        private readonly string StructureName;

        // Has a header for each board of the world, named after its path.
        public BoardPlace(IniFile IniPlaces, string BoardPath)
        {
            Position = new Vector3(ReadNumber(IniPlaces, BoardPath, "X"), ReadNumber(IniPlaces, BoardPath, "Y"), ReadNumber(IniPlaces, BoardPath, "Height"));
            TileLength = ReadNumber(IniPlaces, BoardPath, "Tile Length");
            StructureName = IniPlaces.ReadField(BoardPath, "Building");
        }

        // The corner of the first tile where the world is drawn now.
        public Vector3 GetDrawnCorner()
        {
            return WorldAnchor.Render(new Vector3(Position.X, Position.Z, Position.Y));
        }

        // Point: in the world. BoardSize: in tiles.
        public bool Covers(Vector3 Point, Point BoardSize)
        {
            return Point.X >= Position.X - CoveredMargin && Point.X <= Position.X + BoardSize.X * TileLength + CoveredMargin && Point.Y >= Position.Y - CoveredMargin
                && Point.Y <= Position.Y + BoardSize.Y * TileLength + CoveredMargin;
        }

        public Structure GetStructure()
        {
            foreach (Structure WorldStructure in WorldStream.Structures.Structures)
            {
                if (WorldStructure.DisplayName == StructureName)
                {
                    return WorldStructure;
                }
            }

            return null;
        }

        private static float ReadNumber(IniFile IniPlaces, string BoardPath, string Field)
        {
            return float.Parse(IniPlaces.ReadField(BoardPath, Field), CultureInfo.InvariantCulture);
        }

        // Only the boards that stand there to be seen. Empty when there is none.
        public static string GetNearestBoardPath(IniFile IniPlaces, Vector3 Position)
        {
            string NearestBoardPath = string.Empty;
            float NearestDistance = float.MaxValue;
            foreach (string PlacedBoardPath in IniPlaces.ReadAllKeys())
            {
                BoardPlace PlacedBoard = new BoardPlace(IniPlaces, PlacedBoardPath);
                float Distance = Vector3.Distance(PlacedBoard.Position, Position);
                if (PlacedBoard.StructureName.Length > 0 && Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestBoardPath = PlacedBoardPath;
                }
            }

            return NearestBoardPath;
        }

        public static IniFile ReadPlaces(WorldSlot World)
        {
            string PlacesPath = World.GetReadPath(Path.Combine(World.Folder, PlacesFileName));
            if (File.Exists(PlacesPath))
            {
                return IniFile.ReadFromFile(PlacesPath);
            }

            return new IniFile();
        }
    }
}
