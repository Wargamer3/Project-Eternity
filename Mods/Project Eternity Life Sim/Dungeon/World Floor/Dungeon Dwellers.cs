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

        static readonly string[] ArrayModel = new string[]
        {
            "Amelia.glb", "Edna.glb", "Elyza.glb", "Megumi.glb", "Mia.glb", "Monica.glb", "Nicole.glb",
        };

        readonly DungeonFloor Floor;
        readonly Dictionary<PlayerCharacter, DungeonSpawn> DicSpawnByBody;

        public DungeonDwellers(DungeonFloor Floor)
        {
            this.Floor = Floor;
            DicSpawnByBody = new Dictionary<PlayerCharacter, DungeonSpawn>();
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
