using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A setting that names one built door leaf, saved the way playtest stops save their furniture: the chunk, the house and the
    // leaf's furniture id. The world editor sets it by picking a door in the world.
    public sealed class WorldDoorReference
    {
        public const string NoDoorText = "(no door)";

        readonly PlaytestStop Stop;

        public WorldDoorReference()
        {
            Stop = null;
        }

        WorldDoorReference(PlaytestStop Stop)
        {
            this.Stop = Stop;
        }

        public WorldDoorReference(BinaryReader BR)
        {
            Stop = null;
            if (BR.ReadBoolean())
            {
                Stop = PlaytestStop.Read(BR);
            }
        }

        internal static WorldDoorReference From(FurnitureItem Leaf, MapInfo Map)
        {
            Vector3 WorldPoint = ChunkOrigin.ModelWorld(ChunkOrigin.PieceToChunk(Map, Leaf, Leaf.Position), ChunkOrigin.Shift(Map));
            PlaytestStop NewStop = PlaytestStop.From("Door", Leaf, Map, WorldPoint);
            NewStop.BindFurniture(Leaf, Map);
            return new WorldDoorReference(NewStop);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Stop != null);
            if (Stop != null)
            {
                Stop.Write(BW);
            }
        }

        public bool HasDoor()
        {
            return Stop != null;
        }

        // Whether the leaf is still in the world, loading its chunk and its house when they are not loaded.
        public bool IsLeafPresent()
        {
            MapInfo Map = WorldStream.ChunkAt(Stop.ChunkX, Stop.ChunkZ, true);
            return Map != null && Stop.FindFurniture(Map) != null;
        }

        // The leaf when its chunk is loaded, or null.
        public FurnitureItem FindLoadedLeaf(out MapInfo Map)
        {
            if (Stop == null || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(Stop.ChunkX, Stop.ChunkZ), out Map))
            {
                Map = null;
                return null;
            }
            return Stop.FindFurniture(Map);
        }

        public bool IsLeaf(FurnitureItem Leaf)
        {
            return Stop != null && Leaf.PlaytestId == Stop.FurnitureId;
        }

        // Opens or closes the leaf and its partner at once. Refuses when the door's chunk is not loaded, the leaf is gone, a
        // character is swinging it or someone stands where it swings. The change fires Door opened or Door closed on the next frame,
        // with the character of the running event.
        public bool SetOpen(WorldLogic Logic, bool Open, out string Refusal)
        {
            Refusal = string.Empty;
            MapInfo Map;
            if (Stop == null || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(Stop.ChunkX, Stop.ChunkZ), out Map))
            {
                Refusal = "The door is not loaded.";
                return false;
            }
            FurnitureItem Leaf = Stop.FindFurniture(Map);
            if (Leaf == null)
            {
                Refusal = "The door no longer exists.";
                return false;
            }
            if (Leaf.Open == Open)
            {
                return true;
            }
            FurnitureItem OtherLeaf;
            if (!BuiltDoor.CanResetClosed(Map, Leaf, out OtherLeaf) || (Open && IsSwingBlocked(Map, Leaf, OtherLeaf)))
            {
                Refusal = "Someone is in the door's way.";
                return false;
            }
            Logic.KeepDoorForTest(Map, Leaf);
            SetLeaf(Leaf, Open);
            if (OtherLeaf != null)
            {
                Logic.KeepDoorForTest(Map, OtherLeaf);
                SetLeaf(OtherLeaf, Open);
            }
            BuildingZones.Refresh(Map);
            LifeKnowledge.ShareFurnitureState(null, Map, Leaf);
            Logic.QueueDoorChange(Logic.EventCharacter, Map, Leaf, OtherLeaf, Open);
            return true;
        }

        // Locks or unlocks the leaf and its partner. A locked shut door keeps people out; logic can still open it. Refuses when the
        // door's chunk is not loaded or the leaf is gone.
        public bool SetLocked(WorldLogic Logic, bool Locked, out string Refusal)
        {
            Refusal = string.Empty;
            MapInfo Map;
            FurnitureItem Leaf = FindLoadedLeaf(out Map);
            if (Map == null)
            {
                Refusal = "The door is not loaded.";
                return false;
            }
            if (Leaf == null)
            {
                Refusal = "The door no longer exists.";
                return false;
            }
            Logic.KeepDoorForTest(Map, Leaf);
            Leaf.Locked = Locked;
            FurnitureItem OtherLeaf = BuiltDoor.FindPartner(Map, Leaf);
            if (OtherLeaf != null)
            {
                Logic.KeepDoorForTest(Map, OtherLeaf);
                OtherLeaf.Locked = Locked;
            }
            return true;
        }

        static bool IsSwingBlocked(MapInfo Map, FurnitureItem Leaf, FurnitureItem OtherLeaf)
        {
            for (int S = 0; S <= 12; S++)
            {
                float Swing = S / 12f;
                if (BuiltDoor.Obstructed(Map, Leaf, Swing) || (OtherLeaf != null && BuiltDoor.Obstructed(Map, OtherLeaf, Swing)))
                {
                    return true;
                }
            }
            return false;
        }

        static void SetLeaf(FurnitureItem Leaf, bool Open)
        {
            Leaf.Open = Open;
            Leaf.Moved();
        }

        public override string ToString()
        {
            if (Stop == null)
            {
                return NoDoorText;
            }
            return Stop.Label + " at " + Stop.ChunkX + ", " + Stop.ChunkZ;
        }
    }
}
