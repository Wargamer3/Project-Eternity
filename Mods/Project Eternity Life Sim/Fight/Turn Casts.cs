using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells a character cast during the turn in progress, its own turn or another creature's.
    public sealed class TurnCasts
    {
        private readonly List<Spell> ListCastSpell;
        private int TurnRound;
        private PlayerCharacter TurnTaker;

        public TurnCasts()
        {
            ListCastSpell = new List<Spell>();
        }

        public void Note(Skirmish Fight, Spell CastSpell)
        {
            if (!IsTurnInProgress(Fight))
            {
                ListCastSpell.Clear();
                TurnRound = Fight.Round;
                TurnTaker = Fight.Active;
            }

            ListCastSpell.Add(CastSpell);
        }

        public bool HasTrait(Skirmish Fight, string TraitPath)
        {
            if (!IsTurnInProgress(Fight))
            {
                return false;
            }

            foreach (Spell CastSpell in ListCastSpell)
            {
                if (CastSpell.HasTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasAny(Skirmish Fight)
        {
            return IsTurnInProgress(Fight) && ListCastSpell.Count > 0;
        }

        private bool IsTurnInProgress(Skirmish Fight)
        {
            return TurnRound == Fight.Round && TurnTaker == Fight.Active;
        }
    }
}
