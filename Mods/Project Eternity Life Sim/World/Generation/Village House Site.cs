namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A village house put up on its lot. Its gardens wait until the streets and everything around them are in place.
    public class VillageHouseSite
    {
        public readonly Structure Owner;
        public readonly VillageHouseLayout House;
        public readonly string Work;
        public readonly VillageTheme Theme;
        public readonly float Face;
        public readonly int Salt;
        public bool HasFrontGarden;

        public VillageHouseSite(Structure Owner, VillageHouseLayout House, string Work, VillageTheme Theme, float Face, int Salt)
        {
            this.Owner = Owner;
            this.House = House;
            this.Work = Work;
            this.Theme = Theme;
            this.Face = Face;
            this.Salt = Salt;
        }
    }
}
