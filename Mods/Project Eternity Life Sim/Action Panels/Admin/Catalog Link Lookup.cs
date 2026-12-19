using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the Catalog placement behind a live piece, and which linked pieces differ from their placement's layout.
    internal static class CatalogLinkLookup
    {
        internal const string LocalEdit = "Local edit";
        internal const string Override = "Override";

        // The placement whose layout the piece belongs to, or null when the piece is not linked.
        internal static CatalogPlacement GetPlacement(PlacedPiece Live)
        {
            if (Live == null || Live.CatalogMemberId == Guid.Empty)
            {
                return null;
            }
            foreach (CatalogPlacement Link in WorldStream.Slot.CatalogPlacements)
            {
                if (Link.HasMember(Live))
                {
                    return Link;
                }
            }
            return null;
        }

        internal static bool IsOverridden(CatalogPlacement Link, PlacedPiece Live)
        {
            return Link.ListOverriddenMember.Contains(Link.GetMemberId(Live));
        }

        // Replaces the dictionary's contents with the overridden and locally edited pieces of every placement whose pieces are loaded.
        internal static void FindLocalChanges(Dictionary<PlacedPiece, string> DicLinkStateByPiece)
        {
            DicLinkStateByPiece.Clear();
            foreach (CatalogPlacement Link in WorldStream.Slot.CatalogPlacements)
            {
                List<PlacedPiece> ListLive = GetLoadedPieces(Link);
                if (ListLive == null)
                {
                    continue;
                }

                Dictionary<Guid, PlacedPiece> DicMemberByKey = new Dictionary<Guid, PlacedPiece>();
                foreach (PlacedPiece Part in CatalogLayout.Pieces(Link.Baseline.AddBuilding, Link.Baseline.AddFurniture))
                {
                    DicMemberByKey.Add(Link.InstanceKey(Part.CatalogMemberId), Part);
                }
                foreach (PlacedPiece Live in ListLive)
                {
                    PlacedPiece Member;
                    if (Live.CatalogMemberId == Guid.Empty || !DicMemberByKey.TryGetValue(Live.CatalogMemberId, out Member))
                    {
                        continue;
                    }
                    if (Link.ListOverriddenMember.Contains(Member.CatalogMemberId))
                    {
                        DicLinkStateByPiece[Live] = Override;
                    }
                    else if (!CatalogLayout.Same(Live, Link.InWorld(Member)))
                    {
                        DicLinkStateByPiece[Live] = LocalEdit;
                    }
                }
            }
        }

        // The pieces of the placement's building or ground chunk, or null while they are not loaded. Unlike Container, it loads nothing.
        static List<PlacedPiece> GetLoadedPieces(CatalogPlacement Link)
        {
            if (Link.HouseId < 0)
            {
                MapInfo Chunk;
                if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Link.ChunkX, Link.ChunkZ), out Chunk))
                {
                    return null;
                }
                return CatalogLayout.Pieces(Chunk.LooseBuildings, Chunk.LooseFurniture);
            }

            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (House.Id == Link.HouseId && House.Alive && House.PiecesLoaded)
                {
                    return CatalogLayout.Pieces(House.Buildings, House.Furniture);
                }
            }
            return null;
        }
    }
}
