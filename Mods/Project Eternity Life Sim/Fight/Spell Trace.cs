namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something a lasting spell leaves in the world that goes away with it, as a cabin or a lock on a door.
    public abstract class SpellTrace
    {
        /// <summary>Called every frame.</summary>
        public abstract void Follow();

        /// <summary>True once it is no more, which ends its spell.</summary>
        public abstract bool IsLost();

        /// <summary>The spell is over.</summary>
        public abstract void End();
    }
}
