using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A zone that is hard to see, as a scattering of explosive dust: only its user, its allies and the creatures that noticed it with a Seek against the DC of the
    // spell know where it is.
    public sealed class SpellZoneSecrecy
    {
        public readonly int DifficultyClass;
        private readonly List<PlayerCharacter> ListObserver;

        public SpellZoneSecrecy(int DifficultyClass)
        {
            this.DifficultyClass = DifficultyClass;
            ListObserver = new List<PlayerCharacter>();
        }

        // What a creature notices, its whole side knows, as it does the creatures it finds.
        public bool IsKnownTo(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            if (Creature == SpellUser || Fight.Relations.IsAlliedForSupport(SpellUser, Creature) || ListObserver.Contains(Creature))
            {
                return true;
            }

            foreach (PlayerCharacter Observer in ListObserver)
            {
                if (Fight.Relations.IsAlliedForSupport(Observer, Creature))
                {
                    return true;
                }
            }

            return false;
        }

        public void NoteObserver(PlayerCharacter Creature)
        {
            ListObserver.Add(Creature);
        }
    }
}
