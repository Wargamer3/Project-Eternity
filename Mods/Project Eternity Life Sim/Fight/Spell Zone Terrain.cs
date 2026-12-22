namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which creatures the difficult terrain of a spell's zone slows, and in which moves: everyone on the ground unless the spell says otherwise, as ash that slows
    // flyers only, or a path of ice its user strides along freely.
    public sealed class SpellZoneTerrain
    {
        // OthersThanAllies: every creature but the spell user and its allies.
        public enum SlowedCreatures : byte { Everyone, OthersThanSpellUser, OthersThanAllies }

        public enum SlowedMoves : byte { Ground, Flight, GroundAndFlight }

        public readonly SlowedCreatures SlowedCreature;
        public readonly SlowedMoves SlowedMove;

        public SpellZoneTerrain(SlowedCreatures SlowedCreature, SlowedMoves SlowedMove)
        {
            this.SlowedCreature = SlowedCreature;
            this.SlowedMove = SlowedMove;
        }

        public bool Slows(PlayerCharacter SpellUser, PlayerCharacter Mover, bool IsFlying)
        {
            if ((IsFlying && SlowedMove == SlowedMoves.Ground) || (!IsFlying && SlowedMove == SlowedMoves.Flight))
            {
                return false;
            }

            if (SlowedCreature == SlowedCreatures.Everyone)
            {
                return true;
            }

            if (Mover == SpellUser)
            {
                return false;
            }

            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            return SlowedCreature == SlowedCreatures.OthersThanSpellUser || Encounter == null || !Encounter.Fight.Relations.IsAlliedForSupport(SpellUser, Mover);
        }
    }
}
