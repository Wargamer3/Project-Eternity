using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Tells the combatants of a fight that they gained cover, as they end a move behind something or take cover: their traits and feats act then (Life Sim Gains Cover).
    public sealed class EncounterCover
    {
        private readonly Dictionary<PlayerCharacter, CoverPlace> DicPlaceByCreature;

        public EncounterCover()
        {
            DicPlaceByCreature = new Dictionary<PlayerCharacter, CoverPlace>();
        }

        public void Update(OverworldEncounter Encounter)
        {
            // A copy: what a creature does as it gains cover can bring another one to the fight.
            foreach (PlayerCharacter Combatant in new List<PlayerCharacter>(Encounter.Fight.Bodies))
            {
                CoverPlace LastPlace;
                if (!DicPlaceByCreature.TryGetValue(Combatant, out LastPlace))
                {
                    LastPlace = new CoverPlace(Combatant);
                    DicPlaceByCreature.Add(Combatant, LastPlace);
                }

                if (LastPlace.NoteCover(Encounter))
                {
                    TraitMoment.Play(Encounter.Fight, Combatant, Combatant, LifeSimRequirement.GainsCoverRequirementName);
                }
            }
        }
    }
}
