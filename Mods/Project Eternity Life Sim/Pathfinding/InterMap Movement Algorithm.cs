using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class InterMapMovementAlgorithm
    {
        public const float PortalCost = 16f;

        public List<ChunkHop> FindHops(MapInfo Start, string DestinationName, CharacterBelief Belief)
        {
            List<ChunkHop> ListEmpty = new List<ChunkHop>();
            if (Start == null || Belief == null || string.IsNullOrEmpty(DestinationName))
            {
                return ListEmpty;
            }

            if (AreaName(Start) == DestinationName)
            {
                return ListEmpty;
            }

            Dictionary<MapInfo, float> DicCost = new Dictionary<MapInfo, float>();
            Dictionary<MapInfo, MapInfo> DicParent = new Dictionary<MapInfo, MapInfo>();
            Dictionary<MapInfo, ChunkHop> DicEnteredBy = new Dictionary<MapInfo, ChunkHop>();
            List<MapInfo> ListOpen = new List<MapInfo>();
            List<MapInfo> ListClosed = new List<MapInfo>();

            DicCost.Add(Start, 0);
            ListOpen.Add(Start);

            MapInfo Found = null;
            while (ListOpen.Count > 0)
            {
                MapInfo Current = TakeLowest(ListOpen, DicCost);
                if (ListClosed.Contains(Current))
                {
                    continue;
                }

                ListClosed.Add(Current);
                if (AreaName(Current) == DestinationName)
                {
                    Found = Current;
                    break;
                }

                foreach (MapInfo NextChunk in Successors(Current))
                {
                    ChunkHop Door = Belief.RouteLink(Current, NextChunk);
                    if (Door == null || ListClosed.Contains(NextChunk))
                    {
                        continue;
                    }

                    float NextCostAdjustment;

                    if (Door.IsPortal)
                    {
                        NextCostAdjustment = PortalCost;
                    }
                    else
                    {
                        NextCostAdjustment = 1f;
                    }

                    float NextCost = DicCost[Current] + (NextCostAdjustment);
                    float KnownCost;
                    if (DicCost.TryGetValue(NextChunk, out KnownCost) && NextCost >= KnownCost)
                    {
                        continue;
                    }

                    DicCost[NextChunk] = NextCost;
                    DicParent[NextChunk] = Current;
                    DicEnteredBy[NextChunk] = Door;
                    if (!ListOpen.Contains(NextChunk))
                    {
                        ListOpen.Add(NextChunk);
                    }
                }
            }

            if (Found == null)
            {
                return ListEmpty;
            }

            List<ChunkHop> ListPath = new List<ChunkHop>();
            MapInfo Step = Found;
            while (DicParent.ContainsKey(Step))
            {
                ListPath.Add(DicEnteredBy[Step]);
                Step = DicParent[Step];
            }

            ListPath.Reverse();
            return ListPath;
        }

        public List<ChunkHop> FindOpenBorders(MapInfo Start, MapInfo Goal)
        {
            List<ChunkHop> ListEmpty = new List<ChunkHop>();
            if (Start == null || Goal == null || Start == Goal)
            {
                return ListEmpty;
            }

            Dictionary<MapInfo, MapInfo> DicParent = new Dictionary<MapInfo, MapInfo>();
            Dictionary<MapInfo, ChunkHop> DicEnteredBy = new Dictionary<MapInfo, ChunkHop>();
            List<MapInfo> ListOpen = new List<MapInfo>();
            List<MapInfo> ListClosed = new List<MapInfo>();
            ListOpen.Add(Start);
            MapInfo Found = null;
            while (ListOpen.Count > 0)
            {
                MapInfo Current = ListOpen[0];
                ListOpen.RemoveAt(0);
                if (ListClosed.Contains(Current))
                {
                    continue;
                }

                ListClosed.Add(Current);
                if (Current == Goal)
                {
                    Found = Current;
                    break;
                }

                if (Current.ListLink == null)
                {
                    continue;
                }

                for (int L = 0; L < Current.ListLink.Count; L++)
                {
                    ChunkHop Link = Current.ListLink[L];
                    if (Link == null || !Link.IsOpen)
                    {
                        continue;
                    }

                    ChunkHop Forward = null;
                    if (Link.FromChunk == Current)
                    {
                        Forward = Link;
                    }
                    else if (Link.ToChunk == Current)
                    {
                        Forward = Link.Reversed();
                    }

                    if (Forward == null || Forward.ToChunk == null || ListClosed.Contains(Forward.ToChunk) || DicEnteredBy.ContainsKey(Forward.ToChunk))
                    {
                        continue;
                    }

                    DicEnteredBy[Forward.ToChunk] = Forward;
                    DicParent[Forward.ToChunk] = Current;
                    ListOpen.Add(Forward.ToChunk);
                }
            }

            if (Found == null)
            {
                return ListEmpty;
            }

            List<ChunkHop> ListPath = new List<ChunkHop>();
            MapInfo Step = Found;
            while (DicParent.ContainsKey(Step))
            {
                ListPath.Add(DicEnteredBy[Step]);
                Step = DicParent[Step];
            }

            ListPath.Reverse();
            return ListPath;
        }

        static string AreaName(MapInfo Chunk)
        {
            if (Chunk.MapMapContainer == null)
            {
                return string.Empty;
            }

            return Chunk.MapMapContainer.AreaName;
        }

        static MapInfo TakeLowest(List<MapInfo> Open, Dictionary<MapInfo, float> Cost)
        {
            int LowestIndex = 0;
            float LowestCost = Cost[Open[0]];
            for (int O = 1; O < Open.Count; O++)
            {
                float CandidateCost = Cost[Open[O]];
                if (CandidateCost < LowestCost)
                {
                    LowestCost = CandidateCost;
                    LowestIndex = O;
                }
            }

            MapInfo Chosen = Open[LowestIndex];
            Open.RemoveAt(LowestIndex);
            return Chosen;
        }

        static List<MapInfo> Successors(MapInfo Node)
        {
            List<MapInfo> ListNext = new List<MapInfo>();
            foreach (MapInfo NestedChunk in Node.DicNestedMapByName.Values)
            {
                ListNext.Add(NestedChunk);
            }

            foreach (MapInfo Neighbour in Node.DicNeighbourByName.Values)
            {
                ListNext.Add(Neighbour);
            }

            if (Node.HierarchicParent != null)
            {
                ListNext.Add(Node.HierarchicParent);
            }

            return ListNext;
        }
    }
}
