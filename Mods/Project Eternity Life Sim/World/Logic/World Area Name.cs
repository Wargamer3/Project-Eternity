namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A setting that names a logic area. The world editor offers the map's areas for it.
    public sealed class WorldAreaName
    {
        public const string NoAreaText = "(no area)";

        public readonly string Name;

        public WorldAreaName(string Name)
        {
            this.Name = Name;
        }

        public override string ToString()
        {
            if (Name.Length == 0)
            {
                return NoAreaText;
            }
            return Name;
        }
    }
}
