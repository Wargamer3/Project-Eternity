using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell user flies in a straight line directly away from a creature, as one that flutters away from its attacker: the creatures around react to the move
    /// as it starts, except the one it flies away from when the spell says so, then it flies the distance, stopping at the first creature or solid in its way.
    /// </summary>
    public sealed class EncounterSpellUserFlight : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Flyer;
        private readonly PlayerCharacter Threat;
        private readonly int DistanceFeet;
        private readonly bool IgnoresThreatReactions;
        private bool Started;
        private EncounterMovementReactions OpeningReactions;

        public EncounterSpellUserFlight(OverworldEncounter Encounter, PlayerCharacter Flyer, PlayerCharacter Threat, int DistanceFeet, bool IgnoresThreatReactions)
        {
            this.Encounter = Encounter;
            this.Flyer = Flyer;
            this.Threat = Threat;
            this.DistanceFeet = DistanceFeet;
            this.IgnoresThreatReactions = IgnoresThreatReactions;
        }

        public override void PlayStages()
        {
            if (!Started)
            {
                PlayerCharacter IgnoredReactor = null;
                if (IgnoresThreatReactions)
                {
                    IgnoredReactor = Threat;
                }

                Encounter.WatchMovement(Flyer, true, false, false, IgnoredReactor, out OpeningReactions);
                Started = true;
            }

            if (OpeningReactions != null)
            {
                OpeningReactions.PlayStages();
                if (!OpeningReactions.IsComplete)
                {
                    return;
                }
            }

            Encounter.StopWatchingMovement(Flyer);
            if (Flyer.CurrentHP > 0)
            {
                Vector3 Away = Flyer.Position - CombatFrame.PositionSeenBy(Flyer, Threat);
                Encounter.ForceCombatantMovement(Flyer, Flyer, Away, DistanceFeet / 5, false, null);
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Flyer).AddText(" flies away from ").AddCombatant(Threat).AddText("."));
            }

            IsComplete = true;
        }
    }
}
