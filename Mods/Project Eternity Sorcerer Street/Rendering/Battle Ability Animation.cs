using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleAbilityAnimation
    {
        public readonly BattleCreatureInfo Creature;
        public readonly string AttackAnimationPath;
        public readonly Card DisplayedCard;
        public readonly BattleCreatureInfo Recipient;
        public readonly bool CardDeath;
        public readonly string Message;
        public readonly int CardArtworkChangeFrame;
        public readonly bool OrientedForSide;
        // Shown when this animation starts if the creature was displaced from the battle.
        public readonly string DisplacementMessage;

        public BattleAbilityAnimation(BattleCreatureInfo Creature, string Path, Card DisplayedCard = null, BattleCreatureInfo Recipient = null, bool CardDeath = false, int CardArtworkChangeFrame = -1,
            bool OrientedForSide = false, string DisplacementMessage = null)
        {
            this.Creature = Creature;
            this.AttackAnimationPath = Path;
            this.DisplayedCard = DisplayedCard;
            this.Recipient = Recipient;
            this.CardDeath = CardDeath;
            this.CardArtworkChangeFrame = CardArtworkChangeFrame;
            this.OrientedForSide = OrientedForSide;
            this.DisplacementMessage = DisplacementMessage;
        }

        public BattleAbilityAnimation(string Message, BattleCreatureInfo Creature)
            : this(Creature, null)
        {
            this.Message = Message;
        }
    }
}
