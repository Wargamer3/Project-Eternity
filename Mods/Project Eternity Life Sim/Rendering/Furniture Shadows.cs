using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The furniture and the doors of the houses around the camera in the maps of the sun, which comes in through the windows and the open doors. TownMass
    // casts the walls alone.
    public sealed class FurnitureShadows
    {
        // As far as the finest map of the sun reaches.
        private const float Reach = 12f * PracticeMath.UnitsPerMeter;

        private readonly Dictionary<Structure, HouseFurniture> DicFurnitureByHouse;
        private readonly List<Structure> ListNearHouse;
        private readonly List<Structure> ListReleased;

        public FurnitureShadows()
        {
            DicFurnitureByHouse = new Dictionary<Structure, HouseFurniture>();
            ListNearHouse = new List<Structure>();
            ListReleased = new List<Structure>();
        }

        // Keeps the furniture of the houses near Eye. A house shows its furniture once all its models are loaded, so it casts none before.
        public void Gather(GraphicsDevice Device, Vector3 Eye)
        {
            ListNearHouse.Clear();
            if (WorldStream.Structures != null)
            {
                Vector3 WorldEye = WorldAnchor.Absolute(Eye);
                WorldStream.Structures.Overlapping(WorldEye.X - Reach, WorldEye.Z - Reach, WorldEye.X + Reach, WorldEye.Z + Reach, ListNearHouse);
            }

            ListReleased.Clear();
            foreach (KeyValuePair<Structure, HouseFurniture> HeldFurniture in DicFurnitureByHouse)
            {
                Structure HeldHouse = HeldFurniture.Key;
                if (!HeldHouse.Alive || !HeldHouse.PiecesLoaded || HeldHouse.Revision != HeldFurniture.Value.Revision || !ListNearHouse.Contains(HeldHouse))
                {
                    ListReleased.Add(HeldHouse);
                }
            }

            foreach (Structure ReleasedHouse in ListReleased)
            {
                DicFurnitureByHouse.Remove(ReleasedHouse);
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            foreach (Structure NearHouse in ListNearHouse)
            {
                HouseFurniture Furniture;
                if (DicFurnitureByHouse.TryGetValue(NearHouse, out Furniture))
                {
                    Furniture.FollowMovedPieces(Resources);
                }
                else if (NearHouse.Alive && NearHouse.PiecesLoaded && NearHouse.Furniture.Count > 0 && PlacedBoxDraw.GetPendingFurnishing(Resources, NearHouse) == null)
                {
                    DicFurnitureByHouse.Add(NearHouse, new HouseFurniture(Resources, NearHouse));
                }
            }
        }

        public void DrawDepth(GraphicsDevice Device, Effect Depth, Matrix ViewProjection)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            foreach (KeyValuePair<Structure, HouseFurniture> HeldFurniture in DicFurnitureByHouse)
            {
                Structure House = HeldFurniture.Key;
                HeldFurniture.Value.DrawDepth(Resources, Depth, Matrix.CreateTranslation(ChunkOrigin.Near(House.OriginX, House.OriginY)) * ViewProjection);
            }
        }
    }
}
