using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An Atla ball an interlude floor's start places (program 100's _SET_ATRA) once a story flag is set and while the town lacks the Atla of
    /// its line (_CHK_ATRA_HAVE), such as the Stray Cat the Divine Beast Cave leaves on floor 8 after Seda.
    /// </summary>
    public class DungeonStartAtla
    {
        public readonly Vector3 Position;
        public readonly int AtlaNumber;
        public readonly int GameFlag;

        public DungeonStartAtla(Vector3 Position, int AtlaNumber, int GameFlag)
        {
            this.Position = Position;
            this.AtlaNumber = AtlaNumber;
            this.GameFlag = GameFlag;
        }
    }
}
