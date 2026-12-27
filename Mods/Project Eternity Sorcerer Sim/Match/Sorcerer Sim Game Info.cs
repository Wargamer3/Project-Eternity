using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A match played from the world. It goes like one of the arcade.
    /// </summary>
    public sealed class SorcererSimGameInfo : ArcadeGameInfo
    {
        private readonly ReadyMatch PlayedMatch;

        public SorcererSimGameInfo(ReadyMatch PlayedMatch)
            : base(true, null)
        {
            this.PlayedMatch = PlayedMatch;
        }

        public override IGameRule GetRule(BattleMap Map)
        {
            return new SorcererSimGameRule(base.GetRule(Map), PlayedMatch);
        }
    }
}
