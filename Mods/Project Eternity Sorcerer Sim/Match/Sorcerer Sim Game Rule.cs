using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The rule of the board, which also notes the favorite creatures that were played as each turn ends.
    /// </summary>
    public sealed class SorcererSimGameRule : IGameRule
    {
        private readonly IGameRule BoardRule;
        private readonly ReadyMatch PlayedMatch;

        public string Name
        {
            get
            {
                return BoardRule.Name;
            }
        }

        public SorcererSimGameRule(IGameRule BoardRule, ReadyMatch PlayedMatch)
        {
            this.BoardRule = BoardRule;
            this.PlayedMatch = PlayedMatch;
        }

        public void Init()
        {
            BoardRule.Init();
        }

        public void Update(GameTime gameTime)
        {
            BoardRule.Update(gameTime);
        }

        public int GetRemainingResapwn(int PlayerIndex)
        {
            return BoardRule.GetRemainingResapwn(PlayerIndex);
        }

        public void OnTurnEnd(int ActivePlayerIndex)
        {
            BoardRule.OnTurnEnd(ActivePlayerIndex);
            PlayedMatch.Favorites.RememberPlayed(PlayedMatch.Board);
        }

        public void OnNewTurn(int ActivePlayerIndex)
        {
            BoardRule.OnNewTurn(ActivePlayerIndex);
        }

        public void OnSquadDefeated(int AttackerSquadPlayerIndex, Squad AttackerSquad, int DefeatedSquadPlayerIndex, Squad DefeatedSquad)
        {
            BoardRule.OnSquadDefeated(AttackerSquadPlayerIndex, AttackerSquad, DefeatedSquadPlayerIndex, DefeatedSquad);
        }

        public void OnManualVictory(int EXP, uint Money)
        {
            BoardRule.OnManualVictory(EXP, Money);
        }

        public void OnManualDefeat(int EXP, uint Money)
        {
            BoardRule.OnManualDefeat(EXP, Money);
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
            BoardRule.BeginDraw(g);
        }

        public void Draw(CustomSpriteBatch g)
        {
            BoardRule.Draw(g);
        }

        public List<GameRuleError> Validate(RoomInformations Room)
        {
            return BoardRule.Validate(Room);
        }
    }
}
