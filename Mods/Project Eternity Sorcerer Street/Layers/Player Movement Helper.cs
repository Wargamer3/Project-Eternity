using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Places the players that share a land the way the original board does. The active player stays in the middle at full size.
    /// The others move to a corner of the land and shrink to 80% in a third of a second. A player that walks is left out while it goes from one land to the next.</summary>
    public sealed class PlayerMovementHelper
    {
        // A place is the player's rank on its land in turn order.
        private const int ThreePlayersOnTerrain = 3;

        // Offsets by rank on the land in turn order, in tiles.
        private static readonly List<Vector2> ListSharedTerrainOffsetForFourPlayers = new List<Vector2>() { Vector2.Zero, new Vector2(-0.3048f, 0.1524f), new Vector2(-0.3048f, -0.3048f), new Vector2(0.1524f, -0.3048f) };
        private static readonly List<Vector2> ListSharedTerrainOffsetForThreePlayers = new List<Vector2>() { Vector2.Zero, new Vector2(-0.3048f, 0.1524f), new Vector2(0.1524f, -0.3048f) };

        private readonly SorcererStreetMap Map;
        private readonly Dictionary<Player, GamePieceOffset> DicGamePieceOffsetByPlayer;

        public PlayerMovementHelper(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicGamePieceOffsetByPlayer = new Dictionary<Player, GamePieceOffset>();
        }

        /// <summary>Every player added to the map starts in the middle of its land at full size, then moves to its place on the first update.</summary>
        public void AddPlayer(Player NewPlayer)
        {
            DicGamePieceOffsetByPlayer.Add(NewPlayer, new GamePieceOffset(Vector3.Zero, false));
        }

        /// <summary>The walking piece heads for the middle of the next land from wherever it stands, so its offset ends here.</summary>
        public void StartPlayerWalk(Player ActivePlayer)
        {
            ActivePlayer.GamePiece.SpellReaction = null;
            DicGamePieceOffsetByPlayer[ActivePlayer] = new GamePieceOffset(Vector3.Zero, false);
        }

        public void Update(GameTime Time)
        {
            if (Map.ListPlayer.Count == 0)
            {
                return;
            }

            // The walking player is left out only while it goes from one land to the next.
            // On each land it reaches, it takes the middle again and the others move to the corners.
            bool ActivePlayerWalks = Map.MovementAnimation.Contains(Map.ListPlayer[Map.ActivePlayerIndex].GamePiece);
            List<Player> ListPlayerInTurnOrder = GetPlayersInTurnOrder(ActivePlayerWalks);

            Dictionary<TerrainSorcererStreet, int> DicPlayerCountByTerrain = new Dictionary<TerrainSorcererStreet, int>();
            foreach (Player OrderedPlayer in ListPlayerInTurnOrder)
            {
                TerrainSorcererStreet PlayerTerrain = Map.GetTerrain(OrderedPlayer.GamePiece.Position);
                int PlayerCount;
                DicPlayerCountByTerrain.TryGetValue(PlayerTerrain, out PlayerCount);
                DicPlayerCountByTerrain[PlayerTerrain] = PlayerCount + 1;
            }

            // The first player of a land in turn order takes its middle, the next ones its corners. The active player comes first, so it always takes the middle.
            Dictionary<TerrainSorcererStreet, int> DicPlacedPlayerCountByTerrain = new Dictionary<TerrainSorcererStreet, int>();
            foreach (Player OtherPlayer in ListPlayerInTurnOrder)
            {
                TerrainSorcererStreet PlayerTerrain = Map.GetTerrain(OtherPlayer.GamePiece.Position);
                int RankOnTerrain;
                DicPlacedPlayerCountByTerrain.TryGetValue(PlayerTerrain, out RankOnTerrain);
                DicPlacedPlayerCountByTerrain[PlayerTerrain] = RankOnTerrain + 1;
                Vector3 TargetOffset = GetPlayerOffset(RankOnTerrain, DicPlayerCountByTerrain[PlayerTerrain]);

                GamePieceOffset ActivePlayerOffset = DicGamePieceOffsetByPlayer[OtherPlayer];
                if (ActivePlayerOffset.NextOffset != TargetOffset)
                {
                    ActivePlayerOffset.ReadyNextOffsetChange(TargetOffset, RankOnTerrain > 0);
                }

                ActivePlayerOffset.UpdateDisplayPosition(Time);
                OtherPlayer.GamePiece.UpdatePlayerSpellReaction(Time);
            }
        }

        public Vector3 GetDisplayOffset(Player DisplayedPlayer)
        {
            return DicGamePieceOffsetByPlayer[DisplayedPlayer].CurrentOffset;
        }

        public float GetDisplayScale(Player DisplayedPlayer)
        {
            return DicGamePieceOffsetByPlayer[DisplayedPlayer].Scale;
        }

        /// <summary>The players to arrange, starting from the active player, or from the next one while the active player walks.</summary>
        private List<Player> GetPlayersInTurnOrder(bool ActivePlayerWalks)
        {
            List<Player> ListPlayerInTurnOrder = new List<Player>();
            for (int P = 0; P < Map.ListPlayer.Count; ++P)
            {
                Player OrderedPlayer = Map.ListPlayer[(Map.ActivePlayerIndex + P) % Map.ListPlayer.Count];
                if (OrderedPlayer.GamePiece == null || (P == 0 && ActivePlayerWalks))
                {
                    continue;
                }

                ListPlayerInTurnOrder.Add(OrderedPlayer);
            }

            return ListPlayerInTurnOrder;
        }

        private Vector3 GetPlayerOffset(int RankOnTerrain, int PlayerCount)
        {
            Vector2 TileOffset = ListSharedTerrainOffsetForFourPlayers[RankOnTerrain];
            if (PlayerCount == ThreePlayersOnTerrain)
            {
                TileOffset = ListSharedTerrainOffsetForThreePlayers[RankOnTerrain];
            }

            return new Vector3(TileOffset.X * Map.TileSize.X, TileOffset.Y * Map.TileSize.Y, 0);
        }
    }
}
