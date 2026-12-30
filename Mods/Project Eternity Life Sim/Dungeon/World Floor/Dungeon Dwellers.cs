using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those who wait on a floor: creatures that guard it, captives to free and explorers to talk to.
    public sealed class DungeonDwellers
    {
        // No side of a fight: the captives and the explorers stay out of those around them.
        const string BystanderFaction = "Dungeon Bystander";
        // How long a way a creature goes for a noise.
        const float HearingDistance = 36f * PracticeMath.UnitsPerMeter;
        // One this close to its place is home.
        const float HomeDistance = 2f * DungeonKit.CellSize;

        static readonly string[] ArrayModel = new string[]
        {
            "Amelia.glb", "Edna.glb", "Elyza.glb", "Megumi.glb", "Mia.glb", "Monica.glb", "Nicole.glb",
        };

        readonly DungeonFloor Floor;
        readonly Dictionary<PlayerCharacter, DungeonSpawn> DicSpawnByBody;
        // Those that go around instead of waiting somewhere.
        readonly List<DungeonPatrol> ListPatrol;

        public DungeonDwellers(DungeonFloor Floor)
        {
            this.Floor = Floor;
            DicSpawnByBody = new Dictionary<PlayerCharacter, DungeonSpawn>();
            ListPatrol = new List<DungeonPatrol>();
        }

        public void Enter(NavMapGameManager Manager, DungeonPlace Place)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (WaitingSpawn.Freed || WaitingSpawn.HP <= 0)
                {
                    continue;
                }

                PlayerCharacter Body;
                if (WaitingSpawn.Kind == DungeonPersonKind.Monster)
                {
                    Body = CreateCreature(WaitingSpawn, Manager);
                }
                else
                {
                    Body = CreateBystander(WaitingSpawn);
                    Body.SharedMapContex.RootMapContainer = Manager;
                }

                DicSpawnByBody.Add(Body, WaitingSpawn);
                WorldTravel.StandAt(Manager, Body, Place.GetWorldPoint(Floor.At(WaitingSpawn.X, WaitingSpawn.Y)));
                if (GameScreen.GraphicsDevice != null)
                {
                    Body.Animation.LoadSelectedBodyModel(GameScreen.GraphicsDevice);
                }

                if (WaitingSpawn.Kind == DungeonPersonKind.Monster)
                {
                    Body.AI.AIControlled = true;
                    Body.AI.SeedBelief();
                    Body.Init();
                }
            }

            FormPatrols(Place);
        }

        // Those who wait at the first stop of a round walk it.
        void FormPatrols(DungeonPlace Place)
        {
            foreach (PatrolRoute Route in Floor.GetPatrolRoutes())
            {
                DungeonPatrol Patrol = new DungeonPatrol(Place, Route);
                foreach (KeyValuePair<PlayerCharacter, DungeonSpawn> WaitingDweller in DicSpawnByBody)
                {
                    if (WaitingDweller.Value.Kind == DungeonPersonKind.Monster && Route.StartsAt(Floor.At(WaitingDweller.Value.X, WaitingDweller.Value.Y)))
                    {
                        Patrol.Join(WaitingDweller.Key);
                    }
                }

                ListPatrol.Add(Patrol);
            }
        }

        public void Update(double ElapsedSeconds)
        {
            foreach (DungeonPatrol Patrol in ListPatrol)
            {
                Patrol.Update(ElapsedSeconds);
            }
        }

        bool IsOnPatrol(PlayerCharacter Body)
        {
            foreach (DungeonPatrol Patrol in ListPatrol)
            {
                if (Patrol.Contains(Body))
                {
                    return true;
                }
            }

            return false;
        }

        // The floor keeps who is left and how they are, for the next time it is built.
        public void Leave()
        {
            foreach (KeyValuePair<PlayerCharacter, DungeonSpawn> WaitingDweller in DicSpawnByBody)
            {
                WaitingDweller.Value.HP = WaitingDweller.Key.CurrentHP;
                WaitingDweller.Value.Body.CurrentHP = WaitingDweller.Key.CurrentHP;
                WaitingDweller.Key.Movement.ResidentChunk.Drop(WaitingDweller.Key);
                if (WaitingDweller.Key.Movement.BodyPhysics != null)
                {
                    WaitingDweller.Key.Movement.BodyPhysics.Release(WaitingDweller.Key);
                }
            }

            DicSpawnByBody.Clear();
            ListPatrol.Clear();
        }

        public bool Contains(PlayerCharacter Body)
        {
            return DicSpawnByBody.ContainsKey(Body);
        }

        public List<PlayerCharacter> GetBodies()
        {
            return new List<PlayerCharacter>(DicSpawnByBody.Keys);
        }

        public bool IsFighting()
        {
            foreach (PlayerCharacter Dweller in DicSpawnByBody.Keys)
            {
                if (Dweller.Combat.CombatEncounter != null)
                {
                    return true;
                }
            }

            return false;
        }

        // The household gets what the fallen creatures had on them, once for each. Finder is the one told about it.
        public void CollectPurses(HouseholdState Home, PlayerCharacter Finder)
        {
            foreach (KeyValuePair<PlayerCharacter, DungeonSpawn> WaitingDweller in DicSpawnByBody)
            {
                DungeonSpawn FallenSpawn = WaitingDweller.Value;
                if (WaitingDweller.Key.CurrentHP <= 0 && FallenSpawn.Kind == DungeonPersonKind.Monster && !FallenSpawn.Paid)
                {
                    FallenSpawn.HP = WaitingDweller.Key.CurrentHP;
                    DungeonPay.Claim(Home, FallenSpawn);
                    Finder.Logs.AddLog("Found " + FallenSpawn.Purse + " gold on " + FallenSpawn.Name + ".");
                    if (FallenSpawn.HoldsKey)
                    {
                        Floor.KeyCount++;
                        Finder.Logs.AddLog("Found an iron key on " + FallenSpawn.Name + ": it opens a gate of this floor.");
                    }
                }
            }
        }

        // Whether the two are creatures that guard the same room, or that go the same round.
        public bool GuardTogether(PlayerCharacter First, PlayerCharacter Second)
        {
            foreach (DungeonPatrol Patrol in ListPatrol)
            {
                if (Patrol.Contains(First))
                {
                    return Patrol.Contains(Second);
                }
            }

            int GuardedRoom = GetGuardedRoom(First);
            return GuardedRoom >= 0 && GuardedRoom == GetGuardedRoom(Second);
        }

        bool GuardsLair(PlayerCharacter Body)
        {
            int GuardedRoom = GetGuardedRoom(Body);
            return GuardedRoom >= 0 && Floor.RoomDetails[GuardedRoom].Purpose == DungeonPurpose.Lair;
        }

        // -1 for one that guards none, as one in the halls between the rooms, or that isn't of this floor.
        int GetGuardedRoom(PlayerCharacter Body)
        {
            DungeonSpawn WaitingSpawn;
            if (!DicSpawnByBody.TryGetValue(Body, out WaitingSpawn) || WaitingSpawn.Kind != DungeonPersonKind.Monster)
            {
                return -1;
            }

            return Floor.At(WaitingSpawn.X, WaitingSpawn.Y).RoomId;
        }

        // The creatures of the nearest room, by the way they have to go, that hear something from this far, in units, and are in no fight. Empty when nobody does.
        public List<PlayerCharacter> GetListeners(DungeonPlace Place, Vector3 NoisePoint, float Distance)
        {
            List<PlayerCharacter> ListNearestListener = new List<PlayerCharacter>();
            float ShortestWay = Distance;
            List<List<PlayerCharacter>> ListRoomGuard = GetFreeGuards();
            // The closest as the crow flies first: no way is shorter than that, and each way takes time to find.
            ListRoomGuard.Sort(delegate (List<PlayerCharacter> ListFirst, List<PlayerCharacter> ListSecond)
            {
                float FirstDistance = Vector3.Distance(ArenaGround.GetWorldPosition(ListFirst[0]), NoisePoint);
                return FirstDistance.CompareTo(Vector3.Distance(ArenaGround.GetWorldPosition(ListSecond[0]), NoisePoint));
            });

            foreach (List<PlayerCharacter> ListGuard in ListRoomGuard)
            {
                Vector3 GuardPoint = ArenaGround.GetWorldPosition(ListGuard[0]);
                if (Vector3.Distance(GuardPoint, NoisePoint) > ShortestWay)
                {
                    break;
                }

                List<Vector3> ListWay = Place.GetWay(GuardPoint, NoisePoint);
                if (ListWay.Count > 0 && GetLength(ListWay) <= ShortestWay)
                {
                    ShortestWay = GetLength(ListWay);
                    ListNearestListener = ListGuard;
                }
            }

            return ListNearestListener;
        }

        // Those on their feet in no fight, by the room they guard. The ones in the halls stay by themselves, and the master of the floor waits in its lair with its own.
        List<List<PlayerCharacter>> GetFreeGuards()
        {
            List<List<PlayerCharacter>> ListRoomGuard = new List<List<PlayerCharacter>>();
            foreach (KeyValuePair<PlayerCharacter, DungeonSpawn> WaitingDweller in DicSpawnByBody)
            {
                PlayerCharacter Guard = WaitingDweller.Key;
                if (WaitingDweller.Value.Kind != DungeonPersonKind.Monster || Guard.CurrentHP <= 0 || Guard.Combat.CombatEncounter != null || GuardsLair(Guard))
                {
                    continue;
                }

                int RoomIndex = 0;
                while (RoomIndex < ListRoomGuard.Count && !GuardTogether(ListRoomGuard[RoomIndex][0], Guard))
                {
                    RoomIndex++;
                }

                if (RoomIndex == ListRoomGuard.Count)
                {
                    ListRoomGuard.Add(new List<PlayerCharacter>());
                }

                ListRoomGuard[RoomIndex].Add(Guard);
            }

            return ListRoomGuard;
        }

        // One of the creatures that a fight or a noise took away walks back to its place, once nobody would see it there. The others follow at the next call. Those on patrol have no place.
        public void SendOneHome(DungeonPlace Place, List<PlayerCharacter> ListVisitor)
        {
            foreach (KeyValuePair<PlayerCharacter, DungeonSpawn> WaitingDweller in DicSpawnByBody)
            {
                PlayerCharacter Stray = WaitingDweller.Key;
                if (WaitingDweller.Value.Kind != DungeonPersonKind.Monster || Stray.CurrentHP <= 0 || Stray.Combat.CombatEncounter != null || Stray.Orders.TopObjective() != null
                    || IsOnPatrol(Stray))
                {
                    continue;
                }

                Vector3 HomePoint = Place.GetWorldPoint(Floor.At(WaitingDweller.Value.X, WaitingDweller.Value.Y));
                if (Vector3.Distance(ArenaGround.GetWorldPosition(Stray), HomePoint) > HomeDistance && !IsWatched(Place, HomePoint, ListVisitor)
                    && CharacterJourney.QueueWalk(Stray, ArenaGround.GetLocalPosition(Stray, HomePoint), Stray.SharedMapContex.CurrentMapInfo))
                {
                    return;
                }
            }
        }

        static bool IsWatched(DungeonPlace Place, Vector3 WorldPoint, List<PlayerCharacter> ListVisitor)
        {
            foreach (PlayerCharacter Visitor in ListVisitor)
            {
                Vector3 VisitorPoint = ArenaGround.GetWorldPosition(Visitor);
                if (Vector3.Distance(VisitorPoint, WorldPoint) <= DungeonSight.GetRange() && Place.IsInSight(VisitorPoint, WorldPoint))
                {
                    return true;
                }
            }

            return false;
        }

        // The creatures that hear someone and can get to them come and look.
        public void HearNoise(DungeonPlace Place, PlayerCharacter NoiseMaker)
        {
            Vector3 NoisePoint = ArenaGround.GetWorldPosition(NoiseMaker);
            foreach (KeyValuePair<PlayerCharacter, DungeonSpawn> WaitingDweller in DicSpawnByBody)
            {
                PlayerCharacter Listener = WaitingDweller.Key;
                if (WaitingDweller.Value.Kind != DungeonPersonKind.Monster || Listener.CurrentHP <= 0 || Listener.Combat.CombatEncounter != null)
                {
                    continue;
                }

                List<Vector3> ListWay = Place.GetWay(ArenaGround.GetWorldPosition(Listener), NoisePoint);
                if (ListWay.Count > 0 && GetLength(ListWay) <= HearingDistance)
                {
                    CharacterJourney.QueueWalk(Listener, NoiseMaker.Position, NoiseMaker.SharedMapContex.CurrentMapInfo);
                }
            }
        }

        static float GetLength(List<Vector3> ListWay)
        {
            float Length = 0f;
            for (int W = 1; W < ListWay.Count; W++)
            {
                Length += Vector3.Distance(ListWay[W - 1], ListWay[W]);
            }

            return Length;
        }

        // Whether the character is a captive who waits here.
        public bool HoldsCaptive(PlayerCharacter Body)
        {
            DungeonSpawn WaitingSpawn;
            return DicSpawnByBody.TryGetValue(Body, out WaitingSpawn) && WaitingSpawn.Kind == DungeonPersonKind.Captive;
        }

        // The captive stops waiting: from then on it goes with the group that frees it.
        public DungeonSpawn Release(PlayerCharacter Captive)
        {
            DungeonSpawn ReleasedSpawn = DicSpawnByBody[Captive];
            DicSpawnByBody.Remove(Captive);
            ReleasedSpawn.Body = Captive;
            Captive.Combat.CombatFactionId = string.Empty;
            return ReleasedSpawn;
        }

        // Without the content manager it reads no model: the one of its sheet is read next.
        static PlayerCharacter CreateCreature(DungeonSpawn WaitingSpawn, NavMapGameManager Manager)
        {
            PlayerCharacter Body = new PlayerCharacter(DungeonMonsters.GetCreature(WaitingSpawn.Name), null, Manager, null);
            Body.CurrentHP = WaitingSpawn.HP;
            return Body;
        }

        // A name and a look of its own, the same each time the floor is built.
        PlayerCharacter CreateBystander(DungeonSpawn WaitingSpawn)
        {
            int Hash = Floor.VisualHash(WaitingSpawn.X, WaitingSpawn.Y);
            PlayerCharacter Body = Spellcast.Unlisted(TownBook.NeighborName(Hash));
            Body.Combat.Side = SkirmishSide.Hero;
            Body.Combat.CombatFactionId = BystanderFaction;
            Body.MaxHP = WaitingSpawn.Body.MaxHP;
            Body.CurrentHP = WaitingSpawn.HP;
            Body.Model3DPath = ArrayModel[Hash / 32 % ArrayModel.Length];
            return Body;
        }
    }
}
