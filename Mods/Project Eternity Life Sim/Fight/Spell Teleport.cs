namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell teleports in an encounter, gathered from the effects of its Spell Cast moment: its user or its target to a space the spell user chooses and sees
    // within range, or its user and its target swapping places.
    public sealed class SpellTeleport
    {
        public enum Movers : byte { None, SpellUser, Target, Swap }

        public Movers Mover;
        // The farthest the destination can be from the spell user. 0 for the spell's range.
        public int RangeFeet;
        // The range is the land Speed of the spell user instead.
        public bool UsesLandSpeed;
        // The companion of the spell user beside it appears beside it again.
        public bool BringsCompanion;

        public bool IsRequested()
        {
            return Mover != Movers.None;
        }

        public void Clear()
        {
            Mover = Movers.None;
            RangeFeet = 0;
            UsesLandSpeed = false;
            BringsCompanion = false;
        }
    }
}
