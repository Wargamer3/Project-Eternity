using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a spell Points Out the creatures it reaches to its allies.
    public sealed class SpellPointOut : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellName;
        private readonly List<PlayerCharacter> ListCreature;

        public SpellPointOut(Skirmish Fight, PlayerCharacter SpellUser, string SpellName, List<PlayerCharacter> ListCreature)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.ListCreature = new List<PlayerCharacter>(ListCreature);
        }

        public override void PlayStages()
        {
            foreach (PlayerCharacter PointedCreature in ListCreature)
            {
                EncounterPointOut.InformAllies(Fight, SpellUser, SpellName, PointedCreature);
            }

            IsComplete = true;
        }
    }
}
