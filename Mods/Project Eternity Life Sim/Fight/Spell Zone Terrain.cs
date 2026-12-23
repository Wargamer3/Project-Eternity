namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which creatures the difficult terrain of a spell's zone slows, and in which moves: everyone on the ground unless the spell says otherwise, as ash that slows
    // flyers only, or a path of ice its user strides along freely.
    public sealed class SpellZoneTerrain
    {
        // OthersThanAllies: every creature but the spell user and its allies. OthersThanCenter: every creature but the one the zone moves with, as a wind around it.
        // MediumAndLarger: the smaller ones pass between what stands there.
        public enum SlowedCreatures : byte { Everyone, OthersThanSpellUser, OthersThanAllies, OthersThanCenter, MediumAndLarger }

        public enum SlowedMoves : byte { Ground, Flight, GroundAndFlight }

        public readonly SlowedCreatures SlowedCreature;
        public readonly SlowedMoves SlowedMove;

        public SpellZoneTerrain(SlowedCreatures SlowedCreature, SlowedMoves SlowedMove)
        {
            this.SlowedCreature = SlowedCreature;
            this.SlowedMove = SlowedMove;
        }

        // CenterCreature: the creature the zone moves with (SpellZone.CenterCreature).
        public bool Slows(PlayerCharacter SpellUser, PlayerCharacter CenterCreature, PlayerCharacter Mover, bool IsFlying)
        {
            if ((IsFlying && SlowedMove == SlowedMoves.Ground) || (!IsFlying && SlowedMove == SlowedMoves.Flight))
            {
                return false;
            }

            switch (SlowedCreature)
            {
                case SlowedCreatures.OthersThanSpellUser:
                    return Mover != SpellUser;

                case SlowedCreatures.OthersThanAllies:
                    OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
                    return Mover != SpellUser && (Encounter == null || !Encounter.Fight.Relations.IsAlliedForSupport(SpellUser, Mover));

                case SlowedCreatures.OthersThanCenter:
                    return Mover != CenterCreature;

                case SlowedCreatures.MediumAndLarger:
                    return Mover.CreatureSize.GetSize() >= CharacterAncestry.CharacterSizes.Medium;

                default:
                    return true;
            }
        }
    }
}
