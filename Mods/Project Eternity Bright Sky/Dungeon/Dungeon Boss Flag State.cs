using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a boss floor's start (program 100) changes on its map once a game flag is set: the objects it moves, shows and hides, the map
    /// characters it shows and the event programs it switches, such as Dran's door standing open once the Horned Key was used.
    /// </summary>
    public class DungeonBossFlagState
    {
        public readonly int GameFlag;
        public readonly Dictionary<string, Vector3> DicObjectOffset;
        public readonly List<string> ListShownObjectName;
        public readonly List<string> ListHiddenObjectName;
        public readonly List<int> ListShownMapNpc;
        public readonly List<int> ListOnProgram;
        public readonly List<int> ListOffProgram;

        public DungeonBossFlagState(int GameFlag)
        {
            this.GameFlag = GameFlag;
            DicObjectOffset = new Dictionary<string, Vector3>();
            ListShownObjectName = new List<string>();
            ListHiddenObjectName = new List<string>();
            ListShownMapNpc = new List<int>();
            ListOnProgram = new List<int>();
            ListOffProgram = new List<int>();
        }
    }
}
