using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A MOTION_PARTS line of a town map's or an interior's cfg (EDIT_MOTION_PARTS_INFO): a character file whose info.cfg motion 0 loops where it
    /// stands, such as Brownboo's pat.chr in its mds.pak, or s06's crystal ball (gedit/s04/chara/s0602.chr), at a tenth of its size.
    /// </summary>
    public class DungeonMotionPart
    {
        /// <summary>
        /// The character file, a member of the map's mds.pak or, in an interior, a path of the game's data.
        /// </summary>
        public readonly string CharacterFile;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;
        public readonly Vector3 Scale;

        /// <summary>
        /// The character the screen loads for it, null while missing.
        /// </summary>
        public DungeonEventCharacter Character;

        public DungeonMotionPart(string CharacterFile, Vector3 Position, Vector3 Rotation, Vector3 Scale)
        {
            this.CharacterFile = CharacterFile;
            this.Position = Position;
            this.Rotation = Rotation;
            this.Scale = Scale;
            Character = null;
        }

        /// <summary>
        /// Whether its file is a path of its own, as the interiors' are, not a member of the map's pack.
        /// </summary>
        public bool IsOwnPack
        {
            get
            {
                return CharacterFile.Contains("/");
            }
        }
    }
}
