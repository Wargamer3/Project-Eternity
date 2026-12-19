using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a monster's script reads besides the monster itself: the player, the floor's walls and ground, the random rolls and the other monsters.
    /// </summary>
    public class MonsterScriptContext
    {
        public const int GlobalIntegerCount = 10;

        public readonly DungeonPlayer Player;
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
            this.Collision = Collision;
            this.MonsterRandom = MonsterRandom;
            this.ListMonster = ListMonster;
            this.DicShotEffectByNumber = DicShotEffectByNumber;
            ArrayGlobalInteger = new int[GlobalIntegerCount];
        }
    }
}
