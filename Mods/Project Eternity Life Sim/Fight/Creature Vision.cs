namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How well a creature sees where the light is low. Low-light vision sees in dim light as in bright light, darkvision sees in darkness too,
    // and greater darkvision also sees through the magical darkness that conceals from darkvision.
    public static class CreatureVision
    {
        public enum Visions : byte { Normal, LowLightVision, Darkvision, GreaterDarkvision }

        // The best of the vision its traits and feats give the creature and the vision its spells give it.
        public static Visions GetVision(PlayerCharacter Creature)
        {
            Visions SpellVision = Creature.ActiveSpells.GetVision();
            if (SpellVision > Creature.Combat.Vision)
            {
                return SpellVision;
            }

            return Creature.Combat.Vision;
        }
    }
}
