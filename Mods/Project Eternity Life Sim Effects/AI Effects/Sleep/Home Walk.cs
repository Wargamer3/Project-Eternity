using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way of a resident of a town to the side of their own bed, through the front door, which they close behind them.
    public static class HomeWalk
    {
        // How close to the bed counts as being home.
        private const float HomeReach = 160f;

        public static bool HasHome(PlayerCharacter Person)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Person);
            if (Resident == null || Resident.HomeLotId == 0 || Resident.Traveling)
            {
                return false;
            }

            BuildingZone HomeLot = WorldStream.Lots.Find(Resident.HomeLotId);
            return HomeLot != null && HomeLot.Town == Resident.Town && HomeLot.Structure != null;
        }

        public static bool IsHome(PlayerCharacter Person)
        {
            BelievedObject HomeBed = GetHomeBed(Person);
            if (HomeBed == null)
            {
                return false;
            }

            Vector3 Here = ChunkOrigin.Rebase(Person.Position, Person.SharedMapContex.CurrentMapInfo, HomeBed.Chunk);
            return Vector2.Distance(new Vector2(Here.X, Here.Y), new Vector2(HomeBed.ApproachPosition.X, HomeBed.ApproachPosition.Y)) <= HomeReach;
        }

        // Null while the home is not loaded, or when the bed is gone.
        public static BelievedObject GetHomeBed(PlayerCharacter Person)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Person);
            Structure HomeStructure = WorldStream.Lots.Find(Resident.HomeLotId).Structure;
            if (HomeStructure == null)
            {
                return null;
            }

            Vector2 HomeOrigin = HomeStructure.Origin;
            if (!HomeStructure.PiecesLoaded)
            {
                MapInfo BedChunk = ChunkCross.At(HomeOrigin.X + Resident.HomeBedPosition.X, HomeOrigin.Y + Resident.HomeBedPosition.Y);
                if (BedChunk == null || BedChunk.Heights == null)
                {
                    return null;
                }

                StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, HomeStructure);
            }

            FurnitureItem HomeBedFurniture = Resident.GetHomeBed(WorldStream.Lots);
            if (HomeBedFurniture == null)
            {
                return null;
            }

            Vector3 ApproachPosition = BedMotion.Approach(Person, HomeBedFurniture);
            MapInfo ApproachChunk = ChunkCross.At(HomeOrigin.X + ApproachPosition.X, HomeOrigin.Y + ApproachPosition.Y);
            if (ApproachChunk == null)
            {
                return null;
            }

            BelievedObject HomeBed = new BelievedObject();
            HomeBed.Furniture = HomeBedFurniture;
            HomeBed.Tag = HomeBedFurniture.Interaction;
            HomeBed.Chunk = ApproachChunk;
            HomeBed.Width = HomeBedFurniture.Width;
            HomeBed.Length = HomeBedFurniture.Length;
            HomeBed.Angle = HomeBedFurniture.Angle;
            HomeBed.Floor = HomeBedFurniture.Floor;
            HomeBed.LocalPosition = ChunkOrigin.PieceToChunk(ApproachChunk, HomeBedFurniture, HomeBedFurniture.Position);
            HomeBed.ApproachPosition = ChunkOrigin.PieceToChunk(ApproachChunk, HomeBedFurniture, ApproachPosition);
            HomeBed.Kind = WorldMarkerKind.Object;

            return HomeBed;
        }

        // Adds nothing when the bed can't be reached.
        public static void AppendSteps(PlayerCharacter Person, List<AutomatedAction> ListStep)
        {
            BelievedObject HomeBed = GetHomeBed(Person);
            if (HomeBed != null)
            {
                AppendStepsToBed(Person, HomeBed, ListStep);
            }
        }

        // Returns false, without a step, when the bed can't be reached.
        public static bool AppendStepsToBed(PlayerCharacter Person, BelievedObject HomeBed, List<AutomatedAction> ListStep)
        {
            Structure HomeStructure = HomeBed.Furniture.Structure;
            Vector3 HomeEntrance = HomeStructure.Lot.Door;
            Vector3 PersonPosition = ChunkOrigin.Rebase(Person.Position, Person.SharedMapContex.CurrentMapInfo, HomeBed.Chunk);
            FurnitureItem FrontDoor = null;
            float NearestDoorDistanceSquared = float.MaxValue;
            foreach (FurnitureItem HomeFurniture in HomeStructure.Furniture)
            {
                if (HomeFurniture.Kind == BoxKind.DoorLeaf && Vector3.DistanceSquared(HomeFurniture.Position, HomeEntrance) < NearestDoorDistanceSquared)
                {
                    NearestDoorDistanceSquared = Vector3.DistanceSquared(HomeFurniture.Position, HomeEntrance);
                    FrontDoor = HomeFurniture;
                }
            }

            List<NavCut> ListBedNavigationCut = FurnitureUse.GetFurnitureNavigationCuts(HomeBed.Furniture, HomeBed.Chunk);
            if (FrontDoor != null && BuiltDoor.Separates(FrontDoor, HomeBed.Chunk, PersonPosition, HomeBed.ApproachPosition))
            {
                return BuiltDoor.AppendEntranceWalk(Person, FrontDoor, HomeBed.Chunk, PersonPosition, HomeBed.ApproachPosition, ListBedNavigationCut, ListStep);
            }

            if (!CharacterJourney.AppendTravelSteps(Person, HomeBed.Chunk, HomeBed.ApproachPosition, ListStep, ListBedNavigationCut))
            {
                ListStep.Clear();
                return false;
            }

            return true;
        }
    }
}
