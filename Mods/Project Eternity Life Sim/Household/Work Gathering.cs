using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class GatherNode : ILifeInteractable
    {
        public string Id;
        public string Resource;
        public LifeSkill Skill;
        public int MinRank = 1;
        public int ToolTier = 1;
        public double ReadyAt;
        public double Respawn = 1;
        public Vector3 Place;
        public string Biome = Biomes.Grass;
        public MapInfo Chunk;

        public string InteractionName
        {
            get
            {
                if (string.IsNullOrEmpty(Resource))
                {
                    return "Resource Deposit";
                }
                else
                {
                    return Resource + " Deposit";
                }
            }
        }

        public float InteractionWidth
        {
            get
            {
                return 12f;
            }
        }

        public float InteractionLength
        {
            get
            {
                return 12f;
            }
        }

        public int InteractionFloor
        {
            get
            {
                return BuildFloor.Index(Place.Z);
            }
        }

        public bool TryGetInteractionPosition(MapInfo Area, out Vector3 Position)
        {
            Position = Place;
            if (Chunk == null)
            {
                return true;
            }

            if (Area == null || Chunk.MapMapContainer == null || Area.MapMapContainer == null)
            {
                return false;
            }

            Position = ChunkOrigin.Rebase(Place, Chunk, Area);
            return true;
        }
    }

    public static class Biomes
    {
        public const string Grass = "Grass";
        public const string HighlandName = "Highland";
        internal const int HighlandChunkX = 4;
        public const string Road = "Highland Road";

        public static string Of(MapInfo Chunk)
        {
            if (Chunk == null)
            {
                return Grass;
            }

            if (Chunk.ChunkX == HighlandChunkX && Chunk.ChunkZ == 0)
            {
                return HighlandName;
            }

            if (Chunk.MapMapContainer != null && Chunk.MapMapContainer.AreaName == HighlandName)
            {
                return HighlandName;
            }

            return Grass;
        }

        public static bool Open(HouseholdState Home, string Biome)
        {
            if (string.IsNullOrEmpty(Biome) || Biome == Grass)
            {
                return true;
            }

            return Home != null && Home.RoadOpen && Biome == HighlandName;
        }

        public static int Wing(MapInfo Chunk, HouseholdState Home)
        {
            if (Of(Chunk) == HighlandName && Home != null && Home.RoadOpen)
            {
                return 1;
            }

            return 0;
        }

        public static void AfterBuy(HouseholdState Home, BuildingZone Zone)
        {
            if (Home == null || Zone == null || !OnHighland(Zone))
            {
                return;
            }

            Home.RoadOpen = true;
            Requests.Finish(Home, Road);
        }

        public static bool OnHighland(BuildingZone Zone)
        {
            if (Zone == null)
            {
                return false;
            }

            if (Zone.Name == Road || Of(Zone.EntryChunk) == HighlandName)
            {
                return true;
            }

            for (int F = 0; F < Zone.Footprints.Count; F++)
            {
                ZoneFootprint Foot = Zone.Footprints[F];
                if (Foot != null && Of(Foot.Chunk) == HighlandName)
                {
                    return true;
                }
            }

            return false;
        }

        public static ChunkHop Gate(MapInfo From, MapInfo To, HouseholdState Home)
        {
            if (From == null || To == null)
            {
                return null;
            }

            if (From.ListLink == null)
            {
                From.ListLink = new List<ChunkHop>();
            }

            if (To.ListLink == null)
            {
                To.ListLink = new List<ChunkHop>();
            }

            bool Open = Home != null && Home.RoadOpen;
            ChunkHop Hop = Find(From, To);
            if (Hop == null)
            {
                Hop = new ChunkHop();
                Hop.Name = Road;
                Hop.FromChunk = From;
                Hop.ToChunk = To;
                Hop.FromPosition = new Vector3(8f, 0f, 0f);
                Hop.ToPosition = new Vector3(8f, 0f, 0f);
                From.ListLink.Add(Hop);
            }

            ChunkHop Back = Find(To, From);
            if (Back == null)
            {
                Back = Hop.Reversed();
                Back.Name = Road;
                To.ListLink.Add(Back);
            }

            Hop.IsOpen = Open;
            Back.IsOpen = Open;
            return Hop;
        }

        static ChunkHop Find(MapInfo From, MapInfo To)
        {
            if (From == null || From.ListLink == null)
            {
                return null;
            }

            for (int L = 0; L < From.ListLink.Count; L++)
            {
                ChunkHop Link = From.ListLink[L];
                if (Link != null && Link.Name == Road && Link.Joins(From, To))
                {
                    return Link;
                }
            }

            return null;
        }
    }

    public static class Gather
    {
        public static bool CanMine(LifeSheet Sheet, GatherNode Node, HouseholdState Home, double Now)
        {
            if (Sheet == null || Node == null || Now < Node.ReadyAt)
            {
                return false;
            }

            if (!Biomes.Open(Home, Node.Biome))
            {
                return false;
            }

            if (Sheet.Rank(Node.Skill) < Node.MinRank)
            {
                return false;
            }

            if (Node.Skill == LifeSkill.Mining && Trades.Tier(Sheet.Tool) < Node.ToolTier)
            {
                return false;
            }

            return true;
        }

        public static bool Offers(HouseholdState Home, LifeSheet Sheet)
        {
            if (Home == null || Sheet == null)
            {
                return false;
            }

            for (int N = 0; N < Home.Nodes.Count; N++)
            {
                GatherNode Node = Home.Nodes[N];
                if (Node == null || Node.Skill != LifeSkill.Mining || !Biomes.Open(Home, Node.Biome))
                {
                    continue;
                }

                if (Sheet.Rank(LifeSkill.Mining) >= Node.MinRank && Trades.Tier(Sheet.Tool) >= Node.ToolTier)
                {
                    return true;
                }
            }

            return false;
        }

        public static GatherNode ReadyNode(HouseholdState Home, LifeSheet Sheet, double Now)
        {
            if (Home == null)
            {
                return null;
            }

            GatherNode Best = null;
            for (int N = 0; N < Home.Nodes.Count; N++)
            {
                GatherNode Node = Home.Nodes[N];
                if (!CanMine(Sheet, Node, Home, Now))
                {
                    continue;
                }

                if (Node.Skill != LifeSkill.Mining)
                {
                    continue;
                }

                if (Best == null || Node.MinRank < Best.MinRank)
                {
                    Best = Node;
                }
            }

            return Best;
        }

        public static GatherNode Prop(HouseholdState Home, LifeSkill Skill)
        {
            if (Home == null)
            {
                return null;
            }

            for (int N = 0; N < Home.Nodes.Count; N++)
            {
                GatherNode Node = Home.Nodes[N];
                if (Node != null && Node.Skill == Skill && Biomes.Open(Home, Node.Biome))
                {
                    return Node;
                }
            }

            return null;
        }

        public static bool Produces(HouseholdState Home, string Item)
        {
            if (Home == null || string.IsNullOrEmpty(Item))
            {
                return false;
            }

            for (int N = 0; N < Home.Nodes.Count; N++)
            {
                GatherNode Node = Home.Nodes[N];
                if (Node != null && Node.Resource == Item && Biomes.Open(Home, Node.Biome))
                {
                    return true;
                }
            }

            return false;
        }

        public static string Take(LifeSheet Sheet, GatherNode Node, HouseholdState Home, double Now)
        {
            if (!CanMine(Sheet, Node, Home, Now))
            {
                return null;
            }

            int Amount = 1 + Sheet.Rank(Node.Skill) / 3;
            double ReadyAtAdjustment;

            if (Node.Respawn <= 0)
            {
                ReadyAtAdjustment = 1;
            }
            else
            {
                ReadyAtAdjustment = Node.Respawn;
            }

            Node.ReadyAt = Now + (ReadyAtAdjustment);
            if (Ores.Metal(Node.Resource))
            {
                Stock.Receive(Home, Node.Resource, Amount);
            }
            else
            {
                Work.Add(Home.Pantry, Node.Resource, Amount);
            }

            Sheet.AddRank(Node.Skill);
            return Node.Resource;
        }
    }

    public static class OreField
    {
        public static void Ensure(HouseholdState Home)
        {
            if (Home == null)
            {
                return;
            }

            if (!Has(Home, "Tin"))
            {
                Add(Home, "Tin-0", "Tin", LifeSkill.Mining, 1, 1, Biomes.Grass, new Vector3(40f, 24f, 0f));
                Add(Home, "Tin-1", "Tin", LifeSkill.Mining, 1, 1, Biomes.Grass, new Vector3(72f, 24f, 0f));
                Add(Home, "Tin-2", "Tin", LifeSkill.Mining, 1, 1, Biomes.Grass, new Vector3(40f, 64f, 0f));
            }

            if (!Has(Home, "Iron"))
            {
                Add(Home, "Iron-0", "Iron", LifeSkill.Mining, 4, 2, Biomes.HighlandName, new Vector3(40f, 24f, 0f));
                Add(Home, "Iron-1", "Iron", LifeSkill.Mining, 4, 2, Biomes.HighlandName, new Vector3(72f, 40f, 0f));
            }
        }

        public static void Tend(NavMapGameManager Manager)
        {
            if (Manager == null || Manager.Home == null || WorldStream.Slot == null)
            {
                return;
            }

            Ensure(Manager.Home);
            MapInfo Home = WorldStream.ChunkAt(0, 0, false);
            MapInfo Highland = WorldStream.GetDistantHeader(Biomes.HighlandChunkX, 0);
            Biomes.Gate(Home, Highland, Manager.Home);
            AttachNodes(Home, Manager.Home);
            AttachNodes(Highland, Manager.Home);
        }

        public static void AttachNodes(MapInfo Chunk, HouseholdState Home)
        {
            if (Chunk == null || Home == null)
            {
                return;
            }

            string Biome = Biomes.Of(Chunk);
            for (int N = 0; N < Home.Nodes.Count; N++)
            {
                GatherNode Node = Home.Nodes[N];
                if (Node != null && Node.Biome == Biome)
                {
                    if (Node.Chunk != null && Node.Chunk != Chunk)
                    {
                        Node.Chunk.ResourceNodes.Remove(Node);
                    }

                    Node.Chunk = Chunk;
                    if (!Chunk.ResourceNodes.Contains(Node))
                    {
                        Chunk.ResourceNodes.Add(Node);
                    }
                }
            }
        }

        static bool Has(HouseholdState Home, string Resource)
        {
            for (int N = 0; N < Home.Nodes.Count; N++)
            {
                if (Home.Nodes[N] != null && Home.Nodes[N].Resource == Resource)
                {
                    return true;
                }
            }

            return false;
        }

        static void Add(HouseholdState Home, string Id, string Resource, LifeSkill Skill, int Rank, int Tier, string Biome, Vector3 Place)
        {
            GatherNode Node = new GatherNode();
            Node.Id = Id;
            Node.Resource = Resource;
            Node.Skill = Skill;
            Node.MinRank = Rank;
            Node.ToolTier = Tier;
            Node.Biome = Biome;
            Node.Place = Place;
            Home.Nodes.Add(Node);
        }
    }

}
