using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The class actions a character uses as reactions, as a blow back at whoever strikes it. The passive bonuses grant them (PlayerCharacter.RefreshPassiveBonuses), and
    // the fight offers them with its reaction spells when their triggers happen.
    public sealed class GrantedReactions
    {
        public readonly List<Spell> ListReaction;

        public GrantedReactions()
        {
            ListReaction = new List<Spell>();
        }

        public void BeginRefresh()
        {
            ListReaction.Clear();
        }

        // Several feats can grant the same one.
        public void Grant(Spell ReactionAction)
        {
            foreach (Spell GrantedReaction in ListReaction)
            {
                if (GrantedReaction.RelativePath == ReactionAction.RelativePath)
                {
                    return;
                }
            }

            ListReaction.Add(ReactionAction);
        }
    }
}
