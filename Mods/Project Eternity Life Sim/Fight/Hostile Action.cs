using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A hostile action a creature is about to take, as what answers it sees it (EncounterHostileActionOffer): the foes it acts against, and whether it is an attack. An answer
    // can make the creature waste it.
    public sealed class HostileAction
    {
        public readonly PlayerCharacter ActingCreature;
        public readonly List<PlayerCharacter> ListFoe;
        public readonly bool IsAttack;
        public bool IsWasted;

        public HostileAction(PlayerCharacter ActingCreature, List<PlayerCharacter> ListFoe, bool IsAttack)
        {
            this.ActingCreature = ActingCreature;
            this.ListFoe = ListFoe;
            this.IsAttack = IsAttack;
        }

        // An action against one creature, which no one answers unless that creature is a foe.
        public HostileAction(Skirmish Fight, PlayerCharacter ActingCreature, PlayerCharacter Target, bool IsAttack)
            : this(ActingCreature, new List<PlayerCharacter>(), IsAttack)
        {
            if (Target != null && Target != ActingCreature && Fight.Relations.IsHostile(ActingCreature, Target))
            {
                ListFoe.Add(Target);
            }
        }
    }
}
