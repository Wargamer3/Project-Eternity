using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    internal sealed class BattleAbilityAnimation
    {
        public readonly BattleCreatureInfo Creature;
        public readonly string AttackAnimationPath;
        public readonly Card DisplayedCard;
        public readonly BattleCreatureInfo Recipient;

        public BattleAbilityAnimation(BattleCreatureInfo Creature, string Path, Card DisplayedCard = null, BattleCreatureInfo Recipient = null)
        {
            this.Creature = Creature;
            this.AttackAnimationPath = Path;
            this.DisplayedCard = DisplayedCard;
            this.Recipient = Recipient;
        }
    }
}
