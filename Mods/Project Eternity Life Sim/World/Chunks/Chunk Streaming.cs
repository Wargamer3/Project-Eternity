using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ChunkStreaming
    {
        public static void KeepEdge(HashSet<MapInfo> Keep, MapInfo Here, float LocalX, float LocalY, float LoadDistance)
        {
            if (Keep == null || Here == null || Here.MapMapContainer == null || Here.ListLink == null)
            {
                return;
            }

            Keep.Add(Here);
            float SpanX = Here.MapMapContainer.SpanX;
            float SpanY = Here.MapMapContainer.SpanY;
            if (SpanX <= 0f || SpanY <= 0f)
            {
                return;
            }

            for (int L = 0; L < Here.ListLink.Count; L++)
            {
                ChunkHop Link = Here.ListLink[L];
                if (Link == null)
                {
                    continue;
                }

                MapInfo Other;
                if (Link.FromChunk == Here)
                {
                    Other = Link.ToChunk;
                }
                else
 if (Link.ToChunk == Here)
                    {
                        Other = Link.FromChunk;
                    }
                    else
                    {
                        Other = null;
                    }
                if (Other == null || Other.MapMapContainer == null)
                {
                    continue;
                }

                float DX = Other.MapMapContainer.OffsetX - Here.MapMapContainer.OffsetX;
                float DY = Other.MapMapContainer.OffsetY - Here.MapMapContainer.OffsetY;
                bool Close = false;
                if (DX > 1f)
                {
                    Close = LocalX >= SpanX - LoadDistance;
                }
                else if (DX < -1f)
                {
                    Close = LocalX <= LoadDistance;
                }
                else if (DY > 1f)
                {
                    Close = LocalY >= SpanY - LoadDistance;
                }
                else if (DY < -1f)
                {
                    Close = LocalY <= LoadDistance;
                }

                if (Close)
                {
                    Keep.Add(Other);
                }
            }
        }

        public static void KeepAround(HashSet<MapInfo> Keep, IList<MapInfo> Maps, float WorldX, float WorldY, float Radius, MapInfo Skip)
        {
            if (Keep == null || Maps == null || Radius < 0f)
            {
                return;
            }

            float RadiusSq = Radius * Radius;
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Map = Maps[M];
                if (Map == null || Map == Skip || Map.MapMapContainer == null)
                {
                    continue;
                }

                float SpanX = Map.MapMapContainer.SpanX;
                float SpanY = Map.MapMapContainer.SpanY;
                if (SpanX <= 0f || SpanY <= 0f)
                {
                    continue;
                }

                float MinX = Map.MapMapContainer.OffsetX;
                float MinY = Map.MapMapContainer.OffsetY;
                float NearX;
                if (WorldX < MinX)
                {
                    NearX = MinX;
                }
                else
 if (WorldX > MinX + SpanX)
                    {
                        NearX = MinX + SpanX;
                    }
                    else
                    {
                        NearX = WorldX;
                    }
                float NearY;
                if (WorldY < MinY)
                {
                    NearY = MinY;
                }
                else
 if (WorldY > MinY + SpanY)
                    {
                        NearY = MinY + SpanY;
                    }
                    else
                    {
                        NearY = WorldY;
                    }
                float DX = WorldX - NearX;
                float DY = WorldY - NearY;
                if (DX * DX + DY * DY <= RadiusSq)
                {
                    Keep.Add(Map);
                }
            }
        }

        public static HashSet<MapInfo> Needed(IList<MapInfo> Cameras, IList<PlayerCharacter> Characters, float LoadDistance)
        {
            HashSet<MapInfo> Keep = new HashSet<MapInfo>();
            if (Cameras != null)
            {
                for (int C = 0; C < Cameras.Count; C++)
                {
                    if (Cameras[C] != null)
                    {
                        Keep.Add(Cameras[C]);
                    }
                }
            }

            if (Characters == null)
            {
                return Keep;
            }

            for (int C = 0; C < Characters.Count; C++)
            {
                PlayerCharacter Character = Characters[C];
                if (Character == null || Character.SharedMapContex == null)
                {
                    continue;
                }

                MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
                if (Here != null)
                {
                    Keep.Add(Here);
                    KeepEdge(Keep, Here, Character.Position.X, Character.Position.Y, LoadDistance);
                }

                ChunkHop Next = Character.Navigation.NextHop();
                if (Next == null)
                {
                    continue;
                }

                MapInfo Destination = Next.ToChunk;
                Vector3 Portal = Next.FromPosition;
                if (Here != null && Next.FromChunk != Here)
                {
                    Destination = Next.FromChunk;
                    Portal = Next.ToPosition;
                }

                if (Destination != null && Vector3.Distance(Character.Position, Portal) <= LoadDistance)
                {
                    Keep.Add(Destination);
                }
            }

            return Keep;
        }
    }
}
