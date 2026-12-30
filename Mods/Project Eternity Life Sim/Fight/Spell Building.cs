namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell raises something in the nearest free place.
    public sealed class SpellBuilding : SpellDeed
    {
        // Cabin: one room with beds. Manor: a great house. Pottery: a pot of clay.
        public enum Buildings : byte { Cabin, Manor, Pottery }

        private readonly string BuildingName;
        private readonly Buildings Building;
        private readonly float RangeFeet;
        private readonly bool EndsWhenLeft;

        public SpellBuilding(string BuildingName, Buildings Building, float RangeFeet, bool EndsWhenLeft)
        {
            this.BuildingName = BuildingName;
            this.Building = Building;
            this.RangeFeet = RangeFeet;
            this.EndsWhenLeft = EndsWhenLeft;
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            return WorldStream.Structures != null && ChunkCross.Maps != null && SpellUser.SharedMapContex.CurrentMapInfo.Heights != null
                && WorldStream.DungeonPlaces.GetGroupOf(SpellUser) == null && SpellBuildingSite.Find(SpellUser, SpellBuildingPlan.GetHalf(Building), RangeFeet) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            SpellBuildingPlan Plan = SpellBuildingPlan.Create(Building);
            if (Plan == null)
            {
                return;
            }

            SpellBuildingSite Site = SpellBuildingSite.Find(DoingSpell.SpellUser, Plan.Half, RangeFeet);
            if (Site == null)
            {
                DoingSpell.SpellUser.Logs.AddLog("There is no flat and empty place for it here.");
                return;
            }

            DoingSpell.AddTrace(new RaisedBuilding(DoingSpell.SpellUser, BuildingName, Plan, Site, EndsWhenLeft));
        }
    }
}
