using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a monster's script reads besides the monster itself: the player, the floor's walls and ground, the random rolls and the other monsters.
    /// </summary>
    public class MonsterScriptContext
    {
        public const int GlobalIntegerCount = 10;
        private const float KeptTargetRate = 0.7f;

        /// <summary>
        /// The player the monster of the moment is after, and all those on the floor.
        /// </summary>
        public DungeonPlayer Player;
        public readonly List<DungeonPlayer> ListPlayer;
        public readonly DungeonCollision Collision;
        public readonly Random MonsterRandom;
        public readonly List<DungeonMonster> ListMonster;

        /// <summary>
        /// The shot effects of the floor by their number in the game's table, which monsters fire with _SET_SHOT and _SET_SHOT2.
        /// </summary>
        public readonly Dictionary<int, DungeonShotEffect> DicShotEffectByNumber;

        /// <summary>
        /// Integers every monster's script shares through _SET_GLOBAL_INT and _GET_GLOBAL_INT.
        /// </summary>
        public readonly int[] ArrayGlobalInteger;

        /// <summary>
        /// Where the monsters' sounds go: the sounds the player's tick asks for.
        /// </summary>
        public DungeonSounds Sounds
        {
            get
            {
                return Player.Sounds;
            }
        }

        public MonsterScriptContext(DungeonPlayer Player, DungeonCollision Collision, Random MonsterRandom, List<DungeonMonster> ListMonster,
            Dictionary<int, DungeonShotEffect> DicShotEffectByNumber)
        {
            this.Player = Player;
            ListPlayer = new List<DungeonPlayer>();
            ListPlayer.Add(Player);
            this.Collision = Collision;
            this.MonsterRandom = MonsterRandom;
            this.ListMonster = ListMonster;
            this.DicShotEffectByNumber = DicShotEffectByNumber;
            ArrayGlobalInteger = new int[GlobalIntegerCount];
        }

        /// <summary>
        /// The nearest living player, but a monster only leaves the one it is after for another clearly nearer.
        /// </summary>
        public void ChoosePlayer(DungeonMonster ActiveMonster)
        {
            DungeonPlayer NearestPlayer = null;
            float NearestDistance = 0f;
            foreach (DungeonPlayer FloorPlayer in ListPlayer)
            {
                float Distance = Vector3.Distance(FloorPlayer.Position, ActiveMonster.Position);
                if (FloorPlayer == ActiveMonster.TargetPlayer)
                {
                    Distance *= KeptTargetRate;
                }

                if (FloorPlayer.HP > 0 && (NearestPlayer == null || Distance < NearestDistance))
                {
                    NearestPlayer = FloorPlayer;
                    NearestDistance = Distance;
                }
            }

            if (NearestPlayer == null)
            {
                NearestPlayer = ListPlayer[0];
            }

            ActiveMonster.TargetPlayer = NearestPlayer;
            Player = NearestPlayer;
        }
    }
}
