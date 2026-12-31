using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The casts prepared before they have a target, kept while the AI of a combatant decides or while the bar of a player looks whether a spell can be used: nothing changes in between, and
    // both ask many things of the same spell.
    public sealed class KeptSpellCasts
    {
        private readonly Dictionary<CastableSpell, List<LifeSimSpellCastContext>> DicListContextBySpell;
        public bool IsKeeping;

        public KeptSpellCasts()
        {
            DicListContextBySpell = new Dictionary<CastableSpell, List<LifeSimSpellCastContext>>();
        }

        public void StartKeeping()
        {
            DicListContextBySpell.Clear();
            IsKeeping = true;
        }

        public void StopKeeping()
        {
            DicListContextBySpell.Clear();
            IsKeeping = false;
        }

        public void Keep(CastableSpell PreparedSpell, LifeSimSpellCastContext CastContext)
        {
            List<LifeSimSpellCastContext> ListContext;
            if (!DicListContextBySpell.TryGetValue(PreparedSpell, out ListContext))
            {
                ListContext = new List<LifeSimSpellCastContext>();
                DicListContextBySpell.Add(PreparedSpell, ListContext);
            }

            CastContext.IsKept = true;
            ListContext.Add(CastContext);
        }

        // Null when the spell wasn't prepared with this rank and these actions.
        public LifeSimSpellCastContext GetContext(CastableSpell PreparedSpell, int CastRank, int ActionsSpent)
        {
            List<LifeSimSpellCastContext> ListContext;
            if (!DicListContextBySpell.TryGetValue(PreparedSpell, out ListContext))
            {
                return null;
            }

            foreach (LifeSimSpellCastContext KeptContext in ListContext)
            {
                if (KeptContext.CastRank == CastRank && KeptContext.ActionsSpent == ActionsSpent)
                {
                    return KeptContext;
                }
            }

            return null;
        }
    }
}
