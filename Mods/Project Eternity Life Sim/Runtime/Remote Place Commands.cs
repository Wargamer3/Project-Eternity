using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control server's /place: puts a catalog piece down the way the build cursor commits it in admin mode, with the same size
    // and grid snap, and /place/clear takes back what it put down. Placed pieces belong to the chunk like any other and are saved with it.
    public sealed class RemotePlaceCommands
    {
        readonly List<PlacedFurniture> ListPlaced;

        // A piece /place put down, with the chunk that keeps it.
        sealed class PlacedFurniture
        {
            public readonly MapInfo Chunk;
            public readonly FurnitureItem Piece;

            public PlacedFurniture(MapInfo Chunk, FurnitureItem Piece)
            {
                this.Chunk = Chunk;
                this.Piece = Piece;
            }
        }

        public RemotePlaceCommands()
        {
            ListPlaced = new List<PlacedFurniture>();
        }

        // item=<catalog name>, x and y in feet from the named character (name=, else the controlled or selected one, else the ground at the center
        // of the camera), angle in degrees, grid=0 to place off the tile grid.
        public string Place(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            string Item = Query["item"];
            if (string.IsNullOrEmpty(Item) || BuildCatalog.Find(Item) == null)
            {
                return "Give item=<catalog name>, such as item=Large Couch 1.";
            }

            float OffsetXFeet;
            float OffsetYFeet;
            float AngleDegrees;
            if (!RemoteQuery.ParseFloat(Query["x"], 0f, out OffsetXFeet) || !RemoteQuery.ParseFloat(Query["y"], 0f, out OffsetYFeet)
                || !RemoteQuery.ParseFloat(Query["angle"], 0f, out AngleDegrees))
            {
                return "x and y must be numbers of feet and angle a number of degrees.";
            }

            MapInfo Here;
            Vector3 AnchorPosition;
            if (!RemoteQuery.GetAnchor(Manager, RemoteQuery.GetCharacter(Manager, Query["name"]), out Here, out AnchorPosition))
            {
                return "Nobody to place beside and the center of the camera shows no ground.";
            }

            Vector3 Ground = RemoteQuery.GetFeetOffsetPoint(Here, AnchorPosition, OffsetXFeet, OffsetYFeet, 0);
            if (!RemoteQuery.IsInsideChunk(Here, Ground))
            {
                return "The spot falls outside this chunk. " + RemoteQuery.GetChunkBoundsText(Here, AnchorPosition);
            }

            MapInfo.PieceSelection Selection = Here.SelectPieces(Ground);
            float Tile = MapCursor.TileOf(Here.MapMapContainer.ActiveMap);
            bool Grid = Query["grid"] != "0";
            BuildResult Result = BuildPlan.Commit(Item, Selection.Point, Selection.Point, false, 0, Grid, Tile, Selection.Furniture, Selection.Buildings, MathHelper.ToRadians(AngleDegrees),
                Selection);
            if (!Result.Valid)
            {
                return "Not placed: " + Result.Reason;
            }

            Result.Apply(Selection);
            BuildingZone Zone = BuildingZones.At(Here, Ground.X, Ground.Y);
            StringBuilder Report = new StringBuilder();
            foreach (FurnitureItem AddedPiece in Result.AddFurniture)
            {
                if (Zone != null)
                {
                    LifeKnowledge.SharePlacedFurniture(Zone, Here, AddedPiece, RemoteQuery.GetSession(Manager));
                }

                ListPlaced.Add(new PlacedFurniture(Here, AddedPiece));
                Report.AppendLine("Placed " + AddedPiece.Interaction + " at " + RemoteControlServer.FormatVector(AddedPiece.Position) + ", size " + FormatMeters(AddedPiece.Width) + " x "
                    + FormatMeters(AddedPiece.Length) + " x " + FormatMeters(AddedPiece.Height) + " m, angle " + MathHelper.ToDegrees(AddedPiece.Angle).ToString("0") + ".");
            }

            StatusCode = 200;
            return Report.ToString();
        }

        public string ClearPlaced()
        {
            foreach (PlacedFurniture ActivePlacement in ListPlaced)
            {
                BoxPlace.Drop(ActivePlacement.Chunk, ActivePlacement.Piece);
            }

            int Removed = ListPlaced.Count;
            ListPlaced.Clear();
            return "Removed " + Removed + " placed pieces.";
        }

        static string FormatMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.00");
        }
    }
}
