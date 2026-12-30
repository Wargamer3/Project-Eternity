namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something a spell does once as it is cast that isn't done to a creature, as locking a door or raising a cabin.
    public abstract class SpellDeed
    {
        /// <summary>True when there is something to do it to now. Choice: the option of the cast.</summary>
        public abstract bool CanAct(PlayerCharacter SpellUser, string Choice);

        /// <summary>Does it. DoingSpell: the spell, which can hold what it leaves in the world (SpellTrace).</summary>
        public abstract void Act(ActiveSpell DoingSpell);
    }
}
