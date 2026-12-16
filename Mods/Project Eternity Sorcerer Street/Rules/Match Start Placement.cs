using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Puts a player on the board at the start of a match: their team and starting magic, their spawn, and their first four cards.</summary>
    public static class MatchStartPlacement
    {
        private const int StartingHandCount = 4;

        public static void PlacePlayer(SorcererStreetMap Map, Player StartingPlayer)
        {
            if (!Map.DicTeam.ContainsKey(StartingPlayer.TeamIndex))
            {
                Map.DicTeam.Add(StartingPlayer.TeamIndex, new Team(StartingPlayer.TeamIndex));
                Map.DicTeam[StartingPlayer.TeamIndex].TotalMagic = StartingPlayer.Gold = Map.MagicAtStart;
            }

            List<Vector3> ListSpawnPosition = Map.GetMultiplayerSpawnLocations(StartingPlayer.TeamIndex);
            if (ListSpawnPosition.Count == 0)
            {
                ListSpawnPosition = Map.GetMultiplayerSpawnLocations(0);
            }

            Vector3 SpawnPosition = ListSpawnPosition[0];
            TerrainSorcererStreet SpawnTerrain = Map.GetTerrain(new Vector3(SpawnPosition.X * Map.TileSize.X, SpawnPosition.Y * Map.TileSize.Y, SpawnPosition.Z * Map.LayerHeight));
            Vector3 FinalPosition = SpawnTerrain.WorldPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
            StartingPlayer.GamePiece.SetPosition(Map.GetFinalPosition(FinalPosition));

            for (int C = 0; C < StartingHandCount && StartingPlayer.ListRemainingCardInDeck.Count > 0; ++C)
            {
                int RandomCardIndex = RandomHelper.Next(StartingPlayer.ListRemainingCardInDeck.Count);
                Card DrawnCard = StartingPlayer.ListRemainingCardInDeck[RandomCardIndex];
                StartingPlayer.ListCardInHand.Add(DrawnCard);
                StartingPlayer.ListRemainingCardInDeck.RemoveAt(RandomCardIndex);
            }

            Map.DicTeam[StartingPlayer.TeamIndex].ListPlayer.Add(StartingPlayer);
        }
    }
}
