namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell works on the lock of a gate or of a door near its user: it opens one that a spell shut, and eases one of a dungeon before its user tries it from afar, trained or not.
    public sealed class SpellLockOpening : SpellDeed
    {
        private const float ReachFeet = 30f;

        private readonly int Bonus;

        // Bonus: what it adds to every check that opens the lock from now on.
        public SpellLockOpening(int Bonus)
        {
            this.Bonus = Bonus;
        }

        private static DungeonGroup GetGroup(PlayerCharacter SpellUser)
        {
            if (WorldStream.DungeonPlaces == null)
            {
                return null;
            }

            return WorldStream.DungeonPlaces.GetGroupOf(SpellUser);
        }

        private static DungeonLock FindGateLock(PlayerCharacter SpellUser)
        {
            DungeonGroup Group = GetGroup(SpellUser);
            if (Group == null)
            {
                return null;
            }

            return Group.Place.GetClosedLockNear(ArenaGround.GetWorldPosition(SpellUser));
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            MapInfo DoorChunk;
            return FindGateLock(SpellUser) != null || NearbyDoors.FindNearest(SpellUser, ReachFeet, true, out DoorChunk) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            PlayerCharacter SpellUser = DoingSpell.SpellUser;
            DungeonLock GateLock = FindGateLock(SpellUser);
            if (GateLock != null)
            {
                GateLock.SpellBonus = Bonus;
                GetGroup(SpellUser).PickLockByMagic(GateLock, SpellUser);
                return;
            }

            MapInfo DoorChunk;
            FurnitureItem Leaf = NearbyDoors.FindNearest(SpellUser, ReachFeet, true, out DoorChunk);
            if (Leaf != null)
            {
                Leaf.SpellLock.Open();
                SpellUser.Logs.AddLog("The lock gives way.");
            }
        }
    }
}
