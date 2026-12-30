using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The tavern by the road: a hall open up to the rafters with a hearth, a bar under a gallery, and two rooms of beds upstairs.
    public sealed class TavernLayout : VillageHouseLayout
    {
        // Half the ground it takes around its middle, with its eaves and its chimney.
        public const float HalfWidth = 5.4f * PracticeMath.UnitsPerMeter;
        public const float HalfDepth = 5.9f * PracticeMath.UnitsPerMeter;
        // From its middle to that of the road its flagstones lead to.
        public const float RoadSetback = 9f * PracticeMath.UnitsPerMeter;
        // From its middle to the ground in front of its porch.
        public const float PorchDistance = 7.6f * PracticeMath.UnitsPerMeter;

        public TavernLayout()
            : base("Timber Tavern", Vector2.Zero, new Vector2(4.8f, 5.75f), new Vector2(0f, -7.6f), 5.4f)
        {
            BuildShell();
            AddFrontDoor(-0.484f, -5.3f);
            FurnishHall();
            FurnishBar();
            FurnishRooms();
        }

        private void BuildShell()
        {
            AddPiece("Ground Floor", BuildingKind.Floor, 0, 0f);
            AddPiece("Front Wall", BuildingKind.Door, 0, 0f);
            AddPiece("Back Wall", BuildingKind.Wall, 0, 0f);
            AddPiece("Left Wall", BuildingKind.Wall, 0, MathHelper.PiOver2);
            AddPiece("Right Wall", BuildingKind.Wall, 0, -MathHelper.PiOver2);
            AddPiece("Hearth", BuildingKind.Wall, 0, 0f);
            AddPiece("Chimney", BuildingKind.Wall, 0, 0f);
            AddPiece("Porch", BuildingKind.Beam, 0, 0f);
            AddPiece("Stairs", BuildingKind.Stairs, 0, 0f);
            AddPiece("Upper Floor", BuildingKind.Floor, 1, 0f);
            AddPiece("Front Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Back Gable", BuildingKind.Wall, 1, 0f);
            AddPiece("Left Upper Wall", BuildingKind.Wall, 1, MathHelper.PiOver2);
            AddPiece("Right Upper Wall", BuildingKind.Wall, 1, -MathHelper.PiOver2);
            AddPiece("Upper Partition", BuildingKind.Door, 1, 0f);
            AddPiece("Room Wall", BuildingKind.Wall, 1, 0f);
            AddPiece("Roof", BuildingKind.Roof, 2, 0f);
            AddPiece("Front Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Back Windows", BuildingKind.Window, 0, 0f);
            AddPiece("Left Windows", BuildingKind.Window, 0, MathHelper.PiOver2);
            AddPiece("Right Windows", BuildingKind.Window, 0, -MathHelper.PiOver2);
            AddPiece("Front Gable Windows", BuildingKind.Window, 1, 0f);
            AddPiece("Back Gable Windows", BuildingKind.Window, 1, 0f);
            AddPiece("Left Upper Windows", BuildingKind.Window, 1, MathHelper.PiOver2);
            AddPiece("Right Upper Windows", BuildingKind.Window, 1, -MathHelper.PiOver2);
        }

        private void FurnishHall()
        {
            AddHearthFire(-3.98f, -1.75f, MathHelper.PiOver2);
            AddChandelier("Chandelier");
            AddFixture("Hearthvale Table with Tablecloth A", -2.4f, -4.2f, 0f, 0);
            AddFixture("Hearthvale Bench with Cover A", -2.4f, -4.88f, 0f, 0);
            AddFixture("Hearthvale Bench", -2.4f, -3.52f, MathHelper.Pi, 0);
            AddCandle("Hearthvale Candle Stand", -2.4f, -4.2f, 0);
            AddFixture("Hearthvale Wooden Tankard A", -2.9f, -4.1f, 0f, 0);
            AddFixture("Hearthvale Plate", -1.95f, -4.16f, 0f, 0);
            AddFixture("Hearthvale Table", 2.5f, -4.2f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.5f, -4.88f, 0f, 0);
            AddFixture("Hearthvale Bench", 2.5f, -3.52f, MathHelper.Pi, 0);
            AddCandle("Hearthvale Candle Stand", 2.5f, -4.2f, 0);
            AddFixture("Hearthvale Wooden Tankard C", 3f, -4.1f, 0f, 0);
            AddFixture("Hearthvale Table", 1.3f, -1.45f, 0f, 0);
            AddFixture("Hearthvale Chair", 0.85f, -2.25f, 0f, 0);
            AddFixture("Hearthvale Chair", 1.75f, -2.25f, 0f, 0);
            AddFixture("Hearthvale Chair", 0.85f, -0.65f, MathHelper.Pi, 0);
            AddFixture("Hearthvale Chair", 1.75f, -0.65f, MathHelper.Pi, 0);
            AddCandle("Hearthvale Candle Stand", 1.3f, -1.45f, 0);
            AddFixture("Hearthvale Wooden Cup B", 0.9f, -1.35f, 0f, 0);
            AddFixture("Hearthvale Chair", -1.7f, -2.3f, MathHelper.PiOver2, 0);
            AddFixture("Hearthvale Chair", -1.7f, -1.15f, MathHelper.PiOver2, 0);
            AddFixture("Hearthvale Bucket", -3.95f, 0f, 0f, 0);
        }

        private void FurnishBar()
        {
            // Its back is toward the casks, where the innkeeper stands.
            AddFixture("Hearthvale Bar Counter", -1.36f, 2.3f, MathHelper.Pi, 0);
            AddCandle("Hearthvale Candle Stand", -3.2f, 1.75f, 0);
            AddLamp(-2.7f, 1.45f, 2.12f);
            AddLamp(0.2f, 1.45f, 2.12f);
            AddFixture("Hearthvale Stocked Barrel Rack", -3.15f, 4.55f, MathHelper.Pi, 0);
            AddFixture("Hearthvale Heavy Cask", -1.25f, 4.6f, 0f, 0);
            AddFixture("Hearthvale Tapped Cask", -0.3f, 4.58f, MathHelper.Pi, 0);
            AddFixture("Hearthvale Barrel", 0.75f, 4.62f, 0f, 0);
            AddFixture("Hearthvale Table with Tablecloth B", 3.1f, 3.6f, 0f, 0);
            AddFixture("Hearthvale Bench", 3.1f, 2.92f, 0f, 0);
            AddFixture("Hearthvale Bench", 3.1f, 4.28f, MathHelper.Pi, 0);
            AddCandle("Hearthvale Candle Stand", 3.1f, 3.6f, 0);
            AddFixture("Hearthvale Wooden Tankard A", 2.6f, 3.7f, 0f, 0);
            AddLamp(3.1f, 2.2f, 2.12f);
        }

        private void FurnishRooms()
        {
            FurnishRoom(-1f);
            FurnishRoom(1f);
            AddFixture("Hearthvale Bench", 0f, 2.17f, MathHelper.Pi, 1);
        }

        // Two beds along the walls and a dresser under the window. Side is -1 for the left room and 1 for the right one.
        private void FurnishRoom(float Side)
        {
            AddBed(Side * 2.2f - 1.48f, 3.95f, MathHelper.Pi, 1);
            AddBed(Side * 2.2f + 1.48f, 3.95f, 0f, 1);
            AddFixture("Hearthvale Dresser", Side * 2.2f, 4.68f, MathHelper.Pi, 1);
            AddCandle("Hearthvale Tall Candle", Side * 2.2f, 4.68f, 1);
            AddFixture("Hearthvale Round Rug", Side * 2.2f, 3.4f, 0f, 1);
        }
    }
}
