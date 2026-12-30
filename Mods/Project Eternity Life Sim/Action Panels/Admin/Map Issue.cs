using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One problem the map validation found: what is wrong, the building or loose chunk it is in, the piece to select for it, and the
    // world point to look at.
    sealed class MapIssue
    {
        public enum Kinds
        {
            BlockedDoor,
            BlockedStairs,
            UnreachableSeat,
            CutOffRoom,
            NoEntrance,
            HoleInWalls,
            MissingFloor,
            TouchingBuildings,
            MissingClimbLink,
            UnsupportedProp,
            MissingModel,
            MissingEffect,
            MissingSound,
            UnknownCatalog,
            LogicArea,
            LogicReference,
            LogicUnlinked
        }

        public readonly Kinds Kind;
        public readonly string Text;
        // The building the issue is in, or null for a loose prop.
        public readonly Structure House;
        // The other building it touches, or null.
        public Structure Neighbor;
        // The chunk holding the loose prop, or null inside a building.
        public readonly MapInfo Chunk;
        // The piece to select, or null when the issue is a place, such as a cut-off room without props.
        public readonly PlacedPiece Piece;
        // The loose prop, for checking that it is still in its chunk. Null inside a building.
        public readonly FurnitureItem LooseProp;
        // World X and Y on the ground, absolute height.
        public readonly Vector3 WorldPoint;
        public readonly int Floor;
        // The world logic node the issue is about, or -1 for a place in the world.
        public readonly int LogicNode;

        public MapIssue(Kinds Kind, string Text, Structure House, MapInfo Chunk, PlacedPiece Piece, FurnitureItem LooseProp, Vector3 WorldPoint, int Floor)
        {
            this.Kind = Kind;
            this.Text = Text;
            this.House = House;
            this.Chunk = Chunk;
            this.Piece = Piece;
            this.LooseProp = LooseProp;
            this.WorldPoint = WorldPoint;
            this.Floor = Floor;
            LogicNode = -1;
        }

        // An issue of a world logic node. It has no place in the world; picking it opens the node on the Logic page.
        public MapIssue(Kinds Kind, string Text, int LogicNode)
        {
            this.Kind = Kind;
            this.Text = Text;
            House = null;
            Chunk = null;
            Piece = null;
            LooseProp = null;
            WorldPoint = Vector3.Zero;
            Floor = -1;
            this.LogicNode = LogicNode;
        }

        // Whether the piece to select is still where the scan found it.
        public bool HasPiece()
        {
            if (Piece == null)
            {
                return false;
            }
            if (House != null)
            {
                return House.Alive && Piece.Structure == House;
            }
            return Chunk.LooseFurniture.Contains(LooseProp);
        }

        public static string GetKindName(Kinds Kind)
        {
            switch (Kind)
            {
                case Kinds.BlockedDoor:
                    return "Blocked door";

                case Kinds.BlockedStairs:
                    return "Blocked stairs";

                case Kinds.UnreachableSeat:
                    return "Unreachable seat";

                case Kinds.CutOffRoom:
                    return "Cut-off room";

                case Kinds.NoEntrance:
                    return "No entrance";

                case Kinds.HoleInWalls:
                    return "Hole in the walls";

                case Kinds.MissingFloor:
                    return "Missing floor";

                case Kinds.TouchingBuildings:
                    return "Touching buildings";

                case Kinds.MissingClimbLink:
                    return "Missing stair or ladder link";

                case Kinds.UnsupportedProp:
                    return "Unsupported prop";

                case Kinds.MissingModel:
                    return "Missing model";

                case Kinds.MissingEffect:
                    return "Missing effect";

                case Kinds.MissingSound:
                    return "Missing sound";

                case Kinds.LogicArea:
                    return "Logic area";

                case Kinds.LogicReference:
                    return "Logic setting";

                case Kinds.LogicUnlinked:
                    return "Unlinked logic node";

                default:
                    return "Unknown catalog item";
            }
        }
    }
}
