namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ScreenPowerAction : LifeSimStep
    {
        protected override bool ReservesFurniture => false;
        readonly FurnitureItem Box;
        readonly bool Open;
        readonly MapInfo Chunk;

        public ScreenPowerAction(PlayerCharacter Owner, FurnitureItem Box, bool Open, MapInfo Chunk = null)
            : base(GetActionName(Open), Owner, 0.3)
        {
            this.Box = Box;
            this.Open = Open;
            this.Chunk = Chunk;
        }

        private static string GetActionName(bool Open)
        {
            if (Open)
            {
                return "Open TV";
            }
            return "Close TV";
        }

        protected override void OnFinished()
        {
            if (Box != null)
            {
                Box.Open = Open;
                LifeKnowledge.ShareFurnitureState(Owner, Chunk, Box);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new ScreenPowerAction(Owner, Box, Open, Chunk);
        }
    }
}
