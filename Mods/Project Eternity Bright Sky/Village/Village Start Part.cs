using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part a village has from the start (FIX_EPARTS or INIT_EPARTS number, x, y, z, turn).
    /// </summary>
    public class VillageStartPart
    {
        public readonly int PartNumber;
        public readonly Vector3 Position;
        public readonly int Turn;

        public VillageStartPart(GridMapStatement ActiveStatement)
        {
            PartNumber = ActiveStatement.GetInteger(0);
            Position = new Vector3(ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2), ActiveStatement.GetNumber(3));
            Turn = ActiveStatement.GetInteger(4);
        }
    }
}
