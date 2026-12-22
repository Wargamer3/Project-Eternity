using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A frame of a scenery model that turns a little each tick (OBJ_ROT, the windmills' sails): the angles it has and what a tick adds, in degrees.
    /// </summary>
    public class OpeningNodeTurn
    {
        public readonly string NodeName;
        public Vector3 Angles;
        public Vector3 Step;

        public OpeningNodeTurn(string NodeName, Vector3 Angles, Vector3 Step)
        {
            this.NodeName = NodeName;
            this.Angles = Angles;
            this.Step = Step;
        }

        public Vector3 Radians
        {
            get
            {
                return Angles * (MathHelper.Pi / 180f);
            }
        }
    }
}
