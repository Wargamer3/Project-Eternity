using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Where the squares of a board are drawn, for the rain that splashes on them and the fog that stays under them.
    /// </summary>
    public class BoardWeatherSquares
    {
        public readonly List<Vector3> ListCenter;
        public readonly float LowestHeight;
        public readonly float HighestHeight;

        public BoardWeatherSquares(SorcererStreetMap Map)
        {
            ListCenter = new List<Vector3>();
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet ActiveSquare in ActiveLayer.ArrayTerrain)
                {
                    if (ActiveSquare.TerrainTypeIndex > 0)
                    {
                        Vector3 Center = Map.GetFinalPosition(ActiveSquare.WorldPosition + new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0f));
                        ListCenter.Add(new Vector3(Center.X, Center.Z, Center.Y));
                    }
                }
            }

            if (ListCenter.Count > 0)
            {
                LowestHeight = ListCenter[0].Y;
                HighestHeight = ListCenter[0].Y;
            }
            foreach (Vector3 SquareCenter in ListCenter)
            {
                LowestHeight = Math.Min(LowestHeight, SquareCenter.Y);
                HighestHeight = Math.Max(HighestHeight, SquareCenter.Y);
            }
        }
    }
}
