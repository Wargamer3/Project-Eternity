using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ApothecaryLayout
    {
        internal const string WorkName = "Apothecary";
        internal const float Front = InnLayout.Front;
        internal static readonly Vector2 PadHalf;

        const float DisplayX = -2.10f;
        const float BenchX = 1.68f;
        const float BenchZ = 1.47f;
        internal readonly InnLayout Shop;

        static ApothecaryLayout()
        {
            PadHalf = new Vector2(InnLayout.HalfWidth + 0.25f, 2.9f);
        }

        internal ApothecaryLayout()
        {
            Shop = new InnLayout();
        }

        internal bool Build()
        {
            if (!Shop.BuildStructure(true)
                || !Shop.AddFurniture("Tavern Bar Counter", DisplayX, -0.66f, MathHelper.PiOver2)
                || !Shop.AddFurniture("Tavern Glass Bottle", DisplayX - 0.08f, -1.46f, 0.26f)
                || !Shop.AddFurniture("Tavern Glass Bottle", DisplayX + 0.13f, -1.18f, 0.15f)
                || !Shop.AddFurniture("Tavern Jug", DisplayX - 0.04f, -0.76f, -0.52f)
                || !Shop.AddFurniture("Tavern Glass Bottle", DisplayX, -0.32f, 0.05f)
                || !Shop.AddFurniture("Tavern Lantern", DisplayX - 0.09f, 0.44f, 0f)
                || !Shop.AddFurniture("Tavern Bar Shelf", -1.30f, 2.12f, MathHelper.Pi)
                || !Shop.AddFurniture("Tavern Small Crate", -2.36f, 1.16f, 0.25f)
                || !Shop.AddFurniture("Tavern Table", BenchX, BenchZ, MathHelper.Pi))
            {
                return false;
            }

            FurnitureItem Bench = Shop.Furniture[Shop.Furniture.Count - 1];
            if (!Shop.AddFurniture("Tavern Serving Bowl", BenchX - 0.26f, BenchZ, 0.3f)
                || !Shop.AddFurniture("Tavern Glass Bottle", BenchX + 0.32f, BenchZ - 0.10f, 0.25f)
                || !Shop.AddFurniture("Tavern Small Bowl", BenchX + 0.10f, BenchZ + 0.15f, -0.15f)
                || !Shop.AddFurniture("Tavern Bench", 2.38f, -0.85f, MathHelper.PiOver2))
            {
                return false;
            }

            // The table supports props during placement, then serves as the existing alchemy station.
            Bench.Interaction = "Alchemy Bench";
            return Shop.AssetsPresent();
        }
    }
}
