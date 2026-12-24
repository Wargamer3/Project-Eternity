using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Uses a piece of furniture of a dungeon floor, once the character stands beside it.
    public abstract class DungeonFurnitureStep : LifeSimStep
    {
        private const float Reach = 4f;

        protected readonly MapInfo Area;
        protected readonly FurnitureItem Furniture;

        protected DungeonFurnitureStep(string StepName, PlayerCharacter Owner, MapInfo Area, FurnitureItem Furniture)
            : base(StepName, Owner, 0d)
        {
            this.Area = Area;
            this.Furniture = Furniture;
        }

        public static bool IsBeside(PlayerCharacter User, MapInfo Area, FurnitureItem Furniture)
        {
            Vector3 UsePosition = ArenaGround.GetWorldPosition(Area, ChunkOrigin.PieceToChunk(Area, Furniture, Furniture.Beside()));
            return Vector3.Distance(ArenaGround.GetWorldPosition(User), UsePosition) <= Reach;
        }

        public override bool Update(GameTime Time)
        {
            DungeonGroup Group = WorldStream.DungeonPlaces.GetGroupOf(Owner);
            if (Group == null || Owner.Combat.Incapacitated || !IsBeside(Owner, Area, Furniture))
            {
                Owner.Logs.AddLog("The character did not get there.");
                return false;
            }

            UseFurniture(Group);
            return false;
        }

        protected abstract void UseFurniture(DungeonGroup Group);
    }
}
