using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class RoadEdit : WorldEdit
    {
        sealed class Section
        {
            internal readonly List<BuildingItem> ListTiles;
            internal readonly MapInfo Chunk;
            internal Structure Placed;

            internal Section(MapInfo Chunk)
            {
                this.Chunk = Chunk;
                ListTiles = new List<BuildingItem>();
            }
        }

        readonly WorldSlot Slot;
        readonly Dictionary<MapInfo, Section> DicSections;
        readonly Vector2[][] Before;
        readonly Vector2[][] After;
        readonly SavedRoad Original;
        bool Applied;

        internal RoadEdit(List<Vector3> ListSamples, List<BuildingItem> ListTiles, List<MapInfo> ListChunks, SavedRoad Original = null, string Label = "draw road")
            : base(Label)
        {
            this.Original = Original;
            Slot = WorldStream.Slot;
            DicSections = new Dictionary<MapInfo, Section>();
            for (int T = 0; T < ListTiles.Count; T++)
            {
                AddTile(ListChunks[T], ListTiles[T]);
            }
            if (Original != null)
            {
                foreach (SavedRoad.Strip RoadStrip in Original.ListStrips)
                {
                    if (RoadStrip.Shared)
                    {
                        continue;
                    }
                    if (RoadStrip.Support || RoadStrip.Tile.Interaction == "Bridge" || RoadStrip.Tile.Interaction == "Ford")
                    {
                        continue;
                    }
                    KeepSpan(RoadStrip, 0f, RoadStrip.From);
                    KeepSpan(RoadStrip, RoadStrip.To, RoadStrip.Length);
                }
            }
            Before = RoadRibbon.Routes;
            List<Vector2[]> ListRoutes = new List<Vector2[]>(Before);
            Vector2[] ArrayRoad = new Vector2[ListSamples.Count];
            for (int S = 0; S < ListSamples.Count; S++)
            {
                ArrayRoad[S] = new Vector2(ListSamples[S].X, ListSamples[S].Y);
            }
            if (Original != null && !Original.Standalone)
            {
                KeepApproaches(ListRoutes, Original.Source, Original.First, Original.Last);
                if (Original.Crossing != RoadCrossing.CrossingKinds.Automatic)
                {
                    // Several town itineraries may use one physical crossing in either direction.
                    foreach (Vector2[] Other in Before)
                    {
                        if (Other != Original.Source && FindSpan(Other, Original.Line[0], Original.Line[Original.Line.Length - 1], out int First, out int Last))
                        {
                            KeepApproaches(ListRoutes, Other, First, Last);
                        }
                    }
                }
                JoinRemainingArms(ListRoutes, Original.Line[0]);
                JoinRemainingArms(ListRoutes, Original.Line[Original.Line.Length - 1]);
            }
            if (ArrayRoad.Length >= 2)
            {
                SplitJunction(ListRoutes, ArrayRoad[0]);
                SplitJunction(ListRoutes, ArrayRoad[ArrayRoad.Length - 1]);
                ListRoutes.Add(ArrayRoad);
            }
            After = ListRoutes.ToArray();
        }

        static bool FindSpan(Vector2[] Route, Vector2 A, Vector2 B, out int First, out int Last)
        {
            First = -1;
            Last = -1;
            for (int P = 0; P < Route.Length; P++)
            {
                if (First >= 0 && Vector2.DistanceSquared(Route[P], Closest(A, B, Route[P])) > .01f)
                {
                    First = -1;
                }
                if (Route[P] == A || Route[P] == B)
                {
                    if (First >= 0 && Route[P] != Route[First])
                    {
                        Last = P;
                        return true;
                    }
                    First = P;
                }
            }
            return false;
        }

        static void KeepApproaches(List<Vector2[]> ListRoutes, Vector2[] Source, int First, int Last)
        {
            ListRoutes.Remove(Source);
            if (First > 0)
            {
                Vector2[] Prefix = new Vector2[First + 1];
                Array.Copy(Source, Prefix, Prefix.Length);
                ListRoutes.Add(Prefix);
            }
            if (Last + 1 < Source.Length)
            {
                Vector2[] Suffix = new Vector2[Source.Length - Last];
                Array.Copy(Source, Last, Suffix, 0, Suffix.Length);
                ListRoutes.Add(Suffix);
            }
        }

        void AddTile(MapInfo Chunk, BuildingItem Tile)
        {
            if (!DicSections.TryGetValue(Chunk, out Section Storage))
            {
                Storage = new Section(Chunk);
                DicSections.Add(Chunk, Storage);
            }
            Storage.ListTiles.Add(Tile);
        }

        void KeepSpan(SavedRoad.Strip RoadStrip, float From, float To)
        {
            if (To - From < .025f)
            {
                return;
            }
            Vector2 Center = RoadStrip.Start + RoadStrip.Direction * ((From + To) * .5f);
            MapInfo Chunk = RoadStrip.Chunk;
            BuildingItem OriginalTile = RoadStrip.Tile;
            BuildingItem Tile = RoadTile.Create(Center - StructureWorld.OriginOf(Chunk), RoadStrip.Direction * (To - From), OriginalTile.Interaction == "Paved Road", RoadTile.ThemeOf(OriginalTile));
            if (RoadTile.IsCartTrack(OriginalTile))
            {
                Tile.Model = RoadTile.CartTrackModel;
            }

            Tile.Position = new Vector3(Tile.Position.X, Tile.Position.Y, OriginalTile.Position.Z);
            AddTile(Chunk, Tile);
        }

        static void JoinRemainingArms(List<Vector2[]> ListRoutes, Vector2 Junction)
        {
            List<Vector2[]> ListArms = new List<Vector2[]>();
            foreach (Vector2[] Line in ListRoutes)
            {
                if (Line.Length >= 2 && (Line[0] == Junction || Line[Line.Length - 1] == Junction))
                {
                    ListArms.Add(Line);
                }
            }
            if (ListArms.Count != 2)
            {
                return;
            }
            List<Vector2> ListJoined = new List<Vector2>(ListArms[0]);
            List<Vector2> ListSecond = new List<Vector2>(ListArms[1]);
            if (ListJoined[0] == Junction)
            {
                ListJoined.Reverse();
            }
            if (ListSecond[0] != Junction)
            {
                ListSecond.Reverse();
            }
            if (ListJoined[0] == ListSecond[ListSecond.Count - 1])
            {
                return;
            }
            int Last = ListJoined.Count - 1;
            if (Vector2.DistanceSquared(Junction, Closest(ListJoined[Last - 1], ListSecond[1], Junction)) < .000001f)
            {
                ListJoined.RemoveAt(Last);
            }
            for (int P = 1; P < ListSecond.Count; P++)
            {
                ListJoined.Add(ListSecond[P]);
            }
            ListRoutes[ListRoutes.IndexOf(ListArms[0])] = ListJoined.ToArray();
            ListRoutes.Remove(ListArms[1]);
        }

        internal static Vector2 Closest(Vector2 Start, Vector2 End, Vector2 Site)
        {
            Vector2 Delta = End - Start;
            if (Delta.LengthSquared() < .0001f)
            {
                return Start;
            }
            return Start + Delta * Math.Clamp(Vector2.Dot(Site - Start, Delta) / Delta.LengthSquared(), 0f, 1f);
        }

        static void SplitJunction(List<Vector2[]> ListRoutes, Vector2 Site)
        {
            for (int R = ListRoutes.Count - 1; R >= 0; R--)
            {
                Vector2[] ArrayRoute = ListRoutes[R];
                if (ArrayRoute.Length < 2 || Vector2.DistanceSquared(Site, ArrayRoute[0]) < .01f || Vector2.DistanceSquared(Site, ArrayRoute[ArrayRoute.Length - 1]) < .01f)
                {
                    continue;
                }
                for (int P = 1; P < ArrayRoute.Length; P++)
                {
                    if (Vector2.DistanceSquared(Site, Closest(ArrayRoute[P - 1], ArrayRoute[P], Site)) > .01f)
                    {
                        continue;
                    }
                    List<Vector2> ListStart = new List<Vector2>();
                    List<Vector2> ListEnd = new List<Vector2> { Site };
                    for (int S = 0; S < P; S++)
                    {
                        ListStart.Add(ArrayRoute[S]);
                    }
                    if (Vector2.DistanceSquared(ListStart[ListStart.Count - 1], Site) > .0001f)
                    {
                        ListStart.Add(Site);
                    }
                    for (int E = P; E < ArrayRoute.Length; E++)
                    {
                        if (Vector2.DistanceSquared(ListEnd[ListEnd.Count - 1], ArrayRoute[E]) > .0001f)
                        {
                            ListEnd.Add(ArrayRoute[E]);
                        }
                    }
                    ListRoutes[R] = ListStart.ToArray();
                    ListRoutes.Insert(R + 1, ListEnd.ToArray());
                    break;
                }
            }
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot || (DicSections.Count == 0 && Original == null))
            {
                return false;
            }
            Vector2[][] Expected = Before;
            if (Applied)
            {
                Expected = After;
            }
            if (RoadRibbon.Routes != Expected)
            {
                return false;
            }
            foreach (Section Storage in DicSections.Values)
            {
                MapInfo Chunk = Storage.Chunk;
                if (WorldStream.ChunkAt(Chunk.ChunkX, Chunk.ChunkZ, true) != Chunk)
                {
                    return false;
                }
                if (Applied)
                {
                    Structure Owner = Storage.ListTiles[0].Structure;
                    if (Owner == null || Owner.Id != Storage.Placed.Id || Owner.Count != Storage.ListTiles.Count)
                    {
                        return false;
                    }
                    foreach (BuildingItem Tile in Storage.ListTiles)
                    {
                        if (Tile.Structure != Owner)
                        {
                            return false;
                        }
                    }
                }
            }
            if (Original != null)
            {
                foreach (SavedRoad.Strip RoadStrip in Original.ListStrips)
                {
                    if (RoadStrip.Shared)
                    {
                        continue;
                    }
                    MapInfo Chunk = RoadStrip.Chunk;
                    if (WorldStream.ChunkAt(Chunk.ChunkX, Chunk.ChunkZ, true) != Chunk)
                    {
                        return false;
                    }
                    if (!Applied && RoadStrip.House != null && (RoadStrip.Tile.Structure == null || RoadStrip.Tile.Structure.Id != RoadStrip.House.Id))
                    {
                        return false;
                    }
                    if (RoadStrip.House == null && Chunk.LooseBuildings.Contains(RoadStrip.Tile) == Applied)
                    {
                        return false;
                    }
                }
                foreach (SavedRoad.Strip RoadStrip in Original.ListStrips)
                {
                    if (RoadStrip.Shared)
                    {
                        continue;
                    }
                    Structure House = RoadStrip.House;
                    MapInfo Chunk = RoadStrip.Chunk;
                    if (House == null)
                    {
                        if (Applied)
                        {
                            Chunk.LooseBuildings.Add(RoadStrip.Tile);
                        }
                        else
                        {
                            Chunk.LooseBuildings.Remove(RoadStrip.Tile);
                        }
                    }
                    else if (Applied)
                    {
                        Structure Owner = WorldStream.Structures.RestoreWild(House.Id, Chunk, House.OriginX, House.OriginY, new List<BuildingItem>(), new List<FurnitureItem>());
                        WorldStream.Structures.Add(Owner, RoadStrip.Tile);
                    }
                    else
                    {
                        WorldStream.Structures.Remove(RoadStrip.Tile);
                    }
                    WorldStream.QueueChunkSave(Chunk);
                }
            }
            foreach (Section Storage in DicSections.Values)
            {
                if (Applied)
                {
                    foreach (BuildingItem Tile in Storage.ListTiles)
                    {
                        WorldStream.Structures.Remove(Tile);
                    }
                }
                else
                {
                    MapInfo Chunk = Storage.Chunk;
                    int Id = WorldStream.Structures.NextId;
                    if (Storage.Placed != null)
                    {
                        Id = Storage.Placed.Id;
                    }
                    Storage.Placed = WorldStream.Structures.RestoreWild(Id, Chunk, Chunk.MapMapContainer.OffsetX, Chunk.MapMapContainer.OffsetY, Storage.ListTiles, new List<FurnitureItem>());
                }
                WorldStream.QueueChunkSave(Storage.Chunk);
            }
            if (Applied)
            {
                RoadRibbon.EditRoutes(Before);
            }
            else
            {
                RoadRibbon.EditRoutes(After);
            }
            Slot.RoadsNeedSave = true;
            Applied = !Applied;
            return true;
        }
    }
}
