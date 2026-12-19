using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayerMovementHelper
    {
        private const int ThreePlayersOnTerrain = 3;

        private static readonly List<Vector2> ListSharedTerrainOffsetForFourPlayers = new List<Vector2>() { Vector2.Zero, new Vector2(-0.3048f, 0.1524f), new Vector2(-0.3048f, -0.3048f), new Vector2(0.1524f, -0.3048f) };
        private static readonly List<Vector2> ListSharedTerrainOffsetForThreePlayers = new List<Vector2>() { Vector2.Zero, new Vector2(-0.3048f, 0.1524f), new Vector2(0.1524f, -0.3048f) };

        private readonly SorcererStreetMap Map;
        private readonly Dictionary<Player, GamePieceOffset> DicGamePieceOffsetByPlayer;

        public PlayerMovementHelper(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicGamePieceOffsetByPlayer = new Dictionary<Player, GamePieceOffset>();
        }

        public void AddPlayer(Player NewPlayer)
        {
            DicGamePieceOffsetByPlayer.Add(NewPlayer, new GamePieceOffset(Vector3.Zero, false));
        }

        public void StartPlayerWalk(Player ActivePlayer)
        {
            ActivePlayer.GamePiece.SpellReaction = null;
            DicGamePieceOffsetByPlayer[ActivePlayer] = new GamePieceOffset(Vector3.Zero, false);
        }

        public void Update(GameTime gameTime)
        {
            if (Map.ListPlayer.Count == 0)
            {
                return;
            }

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

                ActivePlayerOffset.UpdateDisplayPosition(gameTime);
                OtherPlayer.GamePiece.UpdatePlayerSpellReaction(gameTime);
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
