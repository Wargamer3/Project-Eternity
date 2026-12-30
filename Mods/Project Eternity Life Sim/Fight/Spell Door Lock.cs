namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell locks the nearest shut door beside its user.
    public sealed class SpellDoorLock : SpellDeed
    {
        private const float ReachFeet = 10f;

        private static FurnitureItem FindDoor(PlayerCharacter SpellUser, out MapInfo DoorChunk)
        {
            FurnitureItem Leaf = NearbyDoors.FindNearest(SpellUser, ReachFeet, false, out DoorChunk);
            if (Leaf == null || Leaf.Open || Leaf.DoorSwing >= 0f)
            {
                return null;
            }

            return Leaf;
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            MapInfo DoorChunk;
            return FindDoor(SpellUser, out DoorChunk) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            MapInfo DoorChunk;
            FurnitureItem Leaf = FindDoor(DoingSpell.SpellUser, out DoorChunk);
            if (Leaf != null)
            {
                DoingSpell.AddTrace(new SpellLockedDoor(DoingSpell.SpellUser, Leaf, BuiltDoor.FindPartner(DoorChunk, Leaf)));
                DoingSpell.SpellUser.Logs.AddLog("The door locks itself.");
            }
        }
    }
}
