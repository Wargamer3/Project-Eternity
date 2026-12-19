using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class BrewhouseLayout
    {
        internal const string Name = "Brewhouse";
        internal const float Front = InnLayout.Front;
        internal static readonly Vector2 LotHalf;

        const float FloorTop = 0.02f;
        const float StandDeck = 0.48f;
        const string CaskStand = "Tavern Cask Stand";
        const string TapCask = "Tavern Tap Cask";

        static readonly BoundingBox StandBounds;
        static readonly BoundingBox CaskBounds;

        internal readonly InnLayout Room;

        static BrewhouseLayout()
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            LotHalf = new Vector2(InnLayout.HalfWidth + 0.32f, 2.9f) * Meter;
            StandBounds = new BoundingBox(new Vector3(-0.71642f, 0f, -0.93092f), new Vector3(0.71642f, 0.66407f, 0.93092f));
            CaskBounds = new BoundingBox(new Vector3(-0.68869f, 0f, -0.86057f), new Vector3(0.68869f, 1.37990f, 0.86057f));
        }

        internal BrewhouseLayout()
        {
            Room = new InnLayout();
        }

        internal bool Build()
        {
            if (!Room.BuildStructure(false)
                || !Room.AddFurniture("Tavern Barrel", 2.28f, -1.72f, 0f)
                || !Room.AddFurniture("Tavern Barrel", 1.63f, -1.43f, 0f)
                || !Room.AddFurniture("Tavern Sack", 2.44f, 1.71f, 0.12f)
                || !Room.AddFurniture("Tavern Sack", 1.86f, 1.98f, -0.34f)
                || !Room.AddFurniture("Tavern Table", 2.18f, 0.19f, MathHelper.PiOver2)
                || !Room.AddFurniture("Tavern Jug", 2.24f, -0.10f, -0.63f)
                || !Room.AddFurniture("Tavern Lantern", 2.18f, 0.65f, 0f)
                || !Room.AddFurniture("Tavern Serving Bowl", 2.18f, 0.36f, 0.1f))
            {
                return false;
            }

            foreach (FurnitureItem Fixture in Room.Furniture)
            {
                if (Fixture.Kind == BoxKind.DoorLeaf)
                {
                    Fixture.Open = true;
                }
            }

            AddCask(-1.86f, -1.23f);
            AddCask(-1.86f, 0.55f);
            return Room.AssetsPresent();
        }

        void AddCask(float X, float Z)
        {
            const float FacesAisle = -MathHelper.PiOver2;
            AddFixture(CaskStand, StandBounds, new Vector3(X, FloorTop, Z), FacesAisle);
            AddFixture(TapCask, CaskBounds, new Vector3(X, FloorTop + StandDeck, Z), FacesAisle);
        }

        void AddFixture(string Name, BoundingBox Bounds, Vector3 Origin, float Angle)
        {
            CatalogItem Card = BuildCatalog.Find(Name);
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Interaction = Name;
            Fixture.Kind = BoxKind.SmallCube;
            Fixture.FitModel(Card.Model, Origin, Bounds.Min, Bounds.Max, Angle, Card.Swatch);
            Room.Furniture.Add(Fixture);
        }
    }
}
