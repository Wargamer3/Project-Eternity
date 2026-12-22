namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One thing the future needs of the village (CONDITION of geo1.cfg). A condition with a request holds once that request is met.
    /// </summary>
    public class VillageCondition
    {
        public const int NoRequest = -1;

        public readonly string Name;

        /// <summary>
        /// The geostone that tells of it, 0 when it is always known.
        /// </summary>
        public readonly int Geostone;
        public readonly int Request;
        public bool IsMet;

        public VillageCondition(string Name, int Geostone, int Request)
        {
            this.Name = Name;
            this.Geostone = Geostone;
            this.Request = Request;
            IsMet = false;
        }
    }
}
