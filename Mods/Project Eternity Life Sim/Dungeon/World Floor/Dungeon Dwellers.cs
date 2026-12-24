using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The people who wait on a floor: captives to free and explorers to talk to.
    public sealed class DungeonDwellers
    {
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
                if (WaitingSpawn.Kind == DungeonPersonKind.Monster || WaitingSpawn.Freed || WaitingSpawn.HP <= 0)
                {
                    continue;
                }

                PlayerCharacter Body = CreateBody(WaitingSpawn);
                Body.SharedMapContex.RootMapContainer = Manager;
                DicSpawnByBody.Add(Body, WaitingSpawn);
                WorldTravel.StandAt(Manager, Body, Place.GetWorldPoint(Floor.At(WaitingSpawn.X, WaitingSpawn.Y)));
                if (GameScreen.GraphicsDevice != null)
                {
                    Body.Animation.LoadSelectedBodyModel(GameScreen.GraphicsDevice);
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
            }

            DicSpawnByBody.Clear();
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
            return ReleasedSpawn;
        }

        // A name and a look of its own, the same each time the floor is built.
        PlayerCharacter CreateBody(DungeonSpawn WaitingSpawn)
        {
            int Hash = Floor.VisualHash(WaitingSpawn.X, WaitingSpawn.Y);
            PlayerCharacter Body = Spellcast.Unlisted(TownBook.NeighborName(Hash));
            Body.Combat.Side = SkirmishSide.Hero;
            Body.MaxHP = WaitingSpawn.Body.MaxHP;
            Body.CurrentHP = WaitingSpawn.HP;
            Body.Model3DPath = ArrayModel[Hash / 32 % ArrayModel.Length];
            return Body;
        }
    }
}
