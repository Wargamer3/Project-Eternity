namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A door a spell keeps shut. Only the user of the spell opens it, which doesn't end the spell.
    public sealed class SpellLockedDoor : SpellTrace
    {
        public readonly PlayerCharacter SpellUser;
        private readonly FurnitureItem Leaf;
        // The other leaf of a double door. Null for a single one.
        private readonly FurnitureItem OtherLeaf;
        private bool IsOpened;

        public SpellLockedDoor(PlayerCharacter SpellUser, FurnitureItem Leaf, FurnitureItem OtherLeaf)
        {
            this.SpellUser = SpellUser;
            this.Leaf = Leaf;
            this.OtherLeaf = OtherLeaf;
            Leaf.SpellLock = this;
            if (OtherLeaf != null)
            {
                OtherLeaf.SpellLock = this;
            }
        }

        // Another spell opens the lock.
        public void Open()
        {
            IsOpened = true;
        }

        public override void Follow()
        {
        }

        public override bool IsLost()
        {
            return IsOpened;
        }

        public override void End()
        {
            Leaf.SpellLock = null;
            if (OtherLeaf != null)
            {
                OtherLeaf.SpellLock = null;
            }
        }
    }
}
