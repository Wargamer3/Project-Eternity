using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A monster an interlude floor's start places (program 100's _SET_MONSTOR_ID with a program) while its story flag is not set: the floor's
    /// monster of that model number at the place, in the dungeon's own coordinates, which starts Program when it falls, and that program sets the
    /// flag. Such as the three pirates of the Shipwreck's floor 9.
    /// </summary>
    public class DungeonStartMonster
    {
        public readonly int ModelNumber;
        public readonly Vector3 Position;
        public readonly int Program;
        public readonly int GameFlag;

        public DungeonStartMonster(int ModelNumber, Vector3 Position, int Program, int GameFlag)
        {
            this.ModelNumber = ModelNumber;
            this.Position = Position;
            this.Program = Program;
            this.GameFlag = GameFlag;
        }
    }
}
