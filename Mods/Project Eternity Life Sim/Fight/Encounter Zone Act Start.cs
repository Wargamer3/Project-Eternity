using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature starts a Strike or a spell in the zones of spells: those that act then, as the panorama that fools it, act on it first, and what it does waits for its
    /// saves. It does nothing more when it falls.
    /// </summary>
    public sealed class EncounterZoneActStart : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Creature;
        private readonly string MomentRequirementName;
        private readonly List<EncounterSequence> ListStartedSequence;
        private bool HasStarted;

        public EncounterZoneActStart(Skirmish Fight, PlayerCharacter Creature, string MomentRequirementName)
        {
            this.Fight = Fight;
            this.Creature = Creature;
            this.MomentRequirementName = MomentRequirementName;
            ListStartedSequence = new List<EncounterSequence>();
        }

        // True once what the zones did to the creature stopped it.
        public bool StopsAct()
        {
            return Creature.CurrentHP <= 0;
        }

        public override void PlayStages()
        {
            if (!HasStarted)
            {
                HasStarted = true;
                Fight.ApplyActStartMoments(Creature, MomentRequirementName, ListStartedSequence);
            }

            foreach (EncounterSequence StartedSequence in ListStartedSequence)
            {
                if (!StartedSequence.IsComplete)
                {
                    return;
                }
            }

            IsComplete = true;
        }
    }
}
