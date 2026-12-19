using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character of the map's own (a PT_NPC line, CDungeonMap::SetNPC): the character file of the map pack it loads (its info.cfg), its number
    /// (0 to 3, the first line of a number kept), the part it stands in, its place from that part in world units (not turned with the part),
    /// its turn in radians (from the cfg's degrees, brought within half a turn), whether it shows and the motion it plays. Such as the
    /// Shipwreck's anglerfish (d03v01.chr), the forest's vines and owl and the cave's waterfall.
    /// </summary>
    public class DungeonPartNpc
    {
        public const int NpcCount = 4;

        public readonly string CharacterFile;
        public readonly int NpcNumber;
        public readonly int PartNumber;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;
        public readonly bool IsVisible;
        public readonly int Motion;

        public DungeonPartNpc(string CharacterFile, int NpcNumber, int PartNumber, Vector3 Position, Vector3 Rotation, bool IsVisible, int Motion)
        {
            this.CharacterFile = CharacterFile;
            this.NpcNumber = NpcNumber;
            this.PartNumber = PartNumber;
            this.Position = Position;
            this.Rotation = Rotation;
            this.IsVisible = IsVisible;
            this.Motion = Motion;
        }

        /// <summary>
        /// The cfg's degrees as SetNPC turns them: radians, brought within -Pi to Pi.
        /// </summary>
        public static float GetTurn(float Degrees)
        {
            float Turn = MathHelper.Pi / 180f * Degrees;
            if (Turn > MathHelper.Pi)
            {
                Turn -= MathHelper.TwoPi;
            }

            if (Turn < -MathHelper.Pi)
            {
                Turn += MathHelper.TwoPi;
            }

            return Turn;
        }

        /// <summary>
        /// DrawNPCDraw: where a cell of the part puts it (the cell's place plus its own) and its turn there, a quarter turn back for each of the
        /// cell's turns (direction 3 counted as one forward).
        /// </summary>
        public float GetCellTurn(int CellDirection)
        {
            int Direction = CellDirection;
            if (Direction > 3)
            {
                Direction -= 3;
            }

            if (Direction == 3)
            {
                Direction = -1;
            }

            float Turn = Rotation.Y - MathHelper.PiOver2 * Direction;
            if (Turn > MathHelper.Pi)
            {
                Turn -= MathHelper.TwoPi;
            }

            if (Turn < -MathHelper.Pi)
            {
                Turn += MathHelper.TwoPi;
            }

            return Turn;
        }
    }
}
