using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Looks once at each kind of building the generator puts up, before the first one is placed. A badly made one is left out of the world.
    public class VillageHouseCheck
    {
        private readonly ModelSurfaceShelf Shelf;
        // What is wrong with each kind already looked at. Empty for a well made one.
        private readonly Dictionary<string, string> DicFaultByHouse;
        // The kinds being looked at while the land forms.
        private readonly List<VillageHouseTrial> ListTrialAhead;
        private Task LookingAhead;

        public VillageHouseCheck()
        {
            Shelf = new ModelSurfaceShelf();
            DicFaultByHouse = new Dictionary<string, string>();
            ListTrialAhead = new List<VillageHouseTrial>();
        }

        // Adds a kind to look at ahead. The pieces are still in the frame of the building, with the ground at 0.
        public void AddAhead(string HouseName, List<BuildingItem> ListBuilding, List<FurnitureItem> ListFurniture)
        {
            ListTrialAhead.Add(CreateTrial(HouseName, ListBuilding, ListFurniture));
        }

        public void StartLookingAhead()
        {
            LookingAhead = Task.Run(InspectAhead);
        }

        public bool IsWellMade(string HouseName, List<BuildingItem> ListBuilding, List<FurnitureItem> ListFurniture)
        {
            FinishLookingAhead();
            string Fault;
            if (!DicFaultByHouse.TryGetValue(HouseName, out Fault))
            {
                VillageHouseTrial Trial = CreateTrial(HouseName, ListBuilding, ListFurniture);
                Trial.Inspection.Inspect();
                Fault = AddResult(Trial);
            }

            return Fault.Length == 0;
        }

        private void InspectAhead()
        {
            foreach (VillageHouseTrial ActiveTrial in ListTrialAhead)
            {
                ActiveTrial.Inspection.Inspect();
            }
        }

        private void FinishLookingAhead()
        {
            if (LookingAhead == null)
            {
                return;
            }

            LookingAhead.GetAwaiter().GetResult();
            LookingAhead = null;
            foreach (VillageHouseTrial FinishedTrial in ListTrialAhead)
            {
                AddResult(FinishedTrial);
            }

            ListTrialAhead.Clear();
        }

        private string AddResult(VillageHouseTrial Trial)
        {
            string Fault = Trial.GetFault();
            DicFaultByHouse.Add(Trial.HouseName, Fault);
            if (Fault.Length > 0)
            {
                Trace.TraceWarning(Trial.HouseName + " is left out of the villages: " + Fault + ".");
            }

            return Fault;
        }

        private VillageHouseTrial CreateTrial(string HouseName, List<BuildingItem> ListBuilding, List<FurnitureItem> ListFurniture)
        {
            StructureWorld TrialWorld = new StructureWorld();
            Structure House = TrialWorld.AddUnsaved(0d, 0d, ListBuilding, ListFurniture, HouseName);
            InteriorSurvey Survey = new InteriorSurvey(House, new BuildingZone());
            VillageHouseTrial Trial = new VillageHouseTrial(HouseName, GetWayFault(House, Survey), new BuildingInspection(House, Survey, Shelf));
            // The pieces go to the real world next.
            TrialWorld.Reset();
            return Trial;
        }

        // Whether someone can walk through every door and to every bed and seat.
        private static string GetWayFault(Structure House, InteriorSurvey Survey)
        {
            foreach (InteriorLink ActiveLink in Survey.ListLinks)
            {
                if (ActiveLink.IsBlocked())
                {
                    return "a way is blocked by " + InteriorSurvey.GetPieceName(ActiveLink.Blocker);
                }
            }

            if (Survey.ListUnlinkedClimbs.Count > 0)
            {
                return InteriorSurvey.GetPieceName(Survey.ListUnlinkedClimbs[0]) + " leads into no room";
            }

            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                bool IsUsed = Furnishing.Kind != BoxKind.DoorLeaf && (FurnitureUse.IsSeat(Furnishing) || FurnitureUse.IsBed(Furnishing));
                if (!IsUsed)
                {
                    continue;
                }

                int Storey = Survey.GetStorey(Furnishing.Position.Z);
                int Room = Survey.GetRoomNear(Storey, new Vector2(Furnishing.Position.X, Furnishing.Position.Y), 2);
                if (Room >= 0 && Survey.ListRooms[Room].Access != InteriorRoom.Accesses.Reachable)
                {
                    return "no way leads to " + InteriorSurvey.GetPieceName(Furnishing);
                }
            }

            return string.Empty;
        }
    }
}
