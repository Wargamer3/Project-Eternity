namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light an item sheds while it is lit, such as a torch: bright light, then dim light beyond it, around its carrier or in a cone toward where it faces.
    public class ItemLight
    {
        public readonly int BrightRadiusFeet;
        // How far the dim light reaches beyond the bright light.
        public readonly int DimRadiusFeet;
        public readonly bool IsCone;
        // How long the light lasts once lit. 0 for a light that never burns out, which is lit from the start.
        public readonly float BurnHours;
        // The item a light that burnt out uses up to be lit again, such as oil for a lantern. Empty for a light that needs none.
        public readonly string FuelItemPath;
        // True when the item is used up as its light burns out, such as a torch.
        public readonly bool ConsumedWhenBurntOut;
        // The rank of a magical light, which magical darkness of a lower rank cannot suppress. 0 for a light that is not magical.
        public readonly int Rank;

        public ItemLight()
            : this(0, 0, false, 0f, string.Empty, false, 0)
        {
        }

        public ItemLight(int BrightRadiusFeet, int DimRadiusFeet, bool IsCone, float BurnHours, string FuelItemPath, bool ConsumedWhenBurntOut, int Rank)
        {
            this.BrightRadiusFeet = BrightRadiusFeet;
            this.DimRadiusFeet = DimRadiusFeet;
            this.IsCone = IsCone;
            this.BurnHours = BurnHours;
            this.FuelItemPath = FuelItemPath;
            this.ConsumedWhenBurntOut = ConsumedWhenBurntOut;
            this.Rank = Rank;
        }

        public bool IsLightSource()
        {
            return BrightRadiusFeet > 0 || DimRadiusFeet > 0;
        }

        public bool BurnsOut()
        {
            return BurnHours > 0f;
        }
    }
}
