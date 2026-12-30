using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell carries the words of its user to those it knows, however far they are: the one it chose, or the closest to its heart.
    public sealed class SpellFarWords : SpellDeed
    {
        private readonly SpellWords Words;
        // 0 for the one its user chose.
        private readonly int ListenerCount;

        public SpellFarWords(SpellWords Words, int ListenerCount)
        {
            this.Words = Words;
            this.ListenerCount = ListenerCount;
        }

        private List<PlayerCharacter> GetListeners(PlayerCharacter SpellUser, string Choice)
        {
            List<PlayerCharacter> ListAcquaintance = SpellAcquaintances.GetAcquaintances(SpellUser);
            List<PlayerCharacter> ListListener = new List<PlayerCharacter>();
            if (ListenerCount > 0)
            {
                ListListener.AddRange(ListAcquaintance.GetRange(0, System.Math.Min(ListenerCount, ListAcquaintance.Count)));
                return ListListener;
            }

            int Rank = SpellAcquaintances.GetNames(SpellUser).IndexOf(Choice);
            if (Rank >= 0)
            {
                ListListener.Add(ListAcquaintance[Rank]);
            }

            return ListListener;
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            return GetListeners(SpellUser, Choice).Count > 0;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            foreach (PlayerCharacter Listener in GetListeners(DoingSpell.SpellUser, DoingSpell.Choice))
            {
                Words.Exchange(DoingSpell.SpellUser, Listener);
            }
        }
    }
}
