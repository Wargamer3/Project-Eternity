using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The kind of object and the floor the Scene tab works with. The hierarchy lists only matching pieces, box selection picks only
    // them, and the selection can be narrowed to them.
    sealed class SceneSelectionFilter
    {
        public enum Types { Any, Furniture, Props, Lights, DoorsAndWindows, Walls, FloorsAndRoofs, Beams }

        public const int AnyFloor = -1;

        public Types Type;
        // A floor number, or AnyFloor.
        public int Floor = AnyFloor;

        public bool IsActive()
        {
            return Type != Types.Any || Floor != AnyFloor;
        }

        public void Clear()
        {
            Type = Types.Any;
            Floor = AnyFloor;
        }

        public void ChangeType(int Step)
        {
            Types[] ArrayTypes = Enum.GetValues<Types>();
            Type = ArrayTypes[(Convert.ToInt32(Type) + Step + ArrayTypes.Length) % ArrayTypes.Length];
        }

        public void ChangeFloor(int Step)
        {
            int Count = BuildFloor.Highest + 2;
            Floor = (Floor + 1 + Step + Count) % Count - 1;
        }

        public bool IncludesFurniture(FurnitureItem Furnishing)
        {
            return (Floor == AnyFloor || Furnishing.Floor == Floor) && IncludesFurnitureType(Furnishing);
        }

        public bool IncludesBuilding(BuildingItem Part)
        {
            return (Floor == AnyFloor || Part.Floor == Floor) && IncludesBuildingType(Part);
        }

        public bool IncludesFurnitureType(FurnitureItem Furnishing)
        {
            if (Type == Types.Any)
            {
                return true;
            }
            if (Type == Types.DoorsAndWindows)
            {
                return Furnishing.Kind == BoxKind.DoorLeaf;
            }
            if (Type == Types.Lights)
            {
                Vector4 Light;
                return LampGlow.HasLampLight(Furnishing, Vector3.Zero, out Light);
            }
            if (Furnishing.Kind == BoxKind.DoorLeaf)
            {
                return false;
            }
            CatalogItem Card = BuildCatalog.Find(Furnishing.Interaction);
            bool StandsOnFloor = Card == null || Card.Rule == PlaceRule.Floor || Card.Rule == PlaceRule.Ladder;
            if (Type == Types.Furniture)
            {
                return StandsOnFloor;
            }
            return Type == Types.Props && !StandsOnFloor;
        }

        public bool IncludesBuildingType(BuildingItem Part)
        {
            switch (Type)
            {
                case Types.Any:
                    return true;

                case Types.DoorsAndWindows:
                    return Part.Kind == BuildingKind.Door || Part.Kind == BuildingKind.Window;

                case Types.Walls:
                    return Part.Kind == BuildingKind.Wall || Part.Kind == BuildingKind.FlimsyWall || Part.Kind == BuildingKind.Railing;

                case Types.FloorsAndRoofs:
                    return Part.Kind == BuildingKind.Floor || Part.Kind == BuildingKind.FlimsyFloor || Part.Kind == BuildingKind.Stairs || Part.Kind == BuildingKind.Roof;

                case Types.Beams:
                    return Part.Kind == BuildingKind.Beam || Part.Kind == BuildingKind.OverheadBeam;

                default:
                    return false;
            }
        }

        // Drops the selected pieces the filter leaves out. Returns how many were dropped.
        public int KeepIncluded(SceneGroup Group)
        {
            HashSet<Structure> SetHouses = new HashSet<Structure>();
            HashSet<MapInfo> SetChunks = new HashSet<MapInfo>();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                if (Entry.Key.Structure != null)
                {
                    SetHouses.Add(Entry.Key.Structure);
                }
                else
                {
                    SetChunks.Add(Entry.Value);
                }
            }
            List<PlacedPiece> ListLeftOut = new List<PlacedPiece>();
            foreach (Structure House in SetHouses)
            {
                AddLeftOut(House.Furniture, House.Buildings, Group, ListLeftOut);
            }
            foreach (MapInfo Chunk in SetChunks)
            {
                AddLeftOut(Chunk.LooseFurniture, Chunk.LooseBuildings, Group, ListLeftOut);
            }
            foreach (PlacedPiece LeftOut in ListLeftOut)
            {
                Group.Deselect(LeftOut);
            }
            return ListLeftOut.Count;
        }

        void AddLeftOut(IList<FurnitureItem> ListFurniture, IList<BuildingItem> ListBuildings, SceneGroup Group, List<PlacedPiece> ListLeftOut)
        {
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (Group.DicSelected.ContainsKey(Furnishing) && !IncludesFurniture(Furnishing))
                {
                    ListLeftOut.Add(Furnishing);
                }
            }
            foreach (BuildingItem Part in ListBuildings)
            {
                if (Group.DicSelected.ContainsKey(Part) && !IncludesBuilding(Part))
                {
                    ListLeftOut.Add(Part);
                }
            }
        }

        public string GetTypeLabel()
        {
            switch (Type)
            {
                case Types.Furniture:
                    return "Furniture";

                case Types.Props:
                    return "Props";

                case Types.Lights:
                    return "Lights";

                case Types.DoorsAndWindows:
                    return "Doors and windows";

                case Types.Walls:
                    return "Walls and railings";

                case Types.FloorsAndRoofs:
                    return "Floors, stairs, roofs";

                case Types.Beams:
                    return "Beams";

                default:
                    return "All types";
            }
        }

        public string GetFloorLabel()
        {
            if (Floor == AnyFloor)
            {
                return "All floors";
            }
            return SceneHierarchy.GetFloorName(Floor);
        }
    }
}
