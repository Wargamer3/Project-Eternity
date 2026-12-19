namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A damage entry of an action character or monster (ACTION_DAMAGE, _SET_DMG2): the capsule from frame A to frame B of the given radius hurts
    /// with the named hit while the motion's frame stands between StartFrame and EndFrame. RunScript (the player) and ThinkHost (a monster) open
    /// its hit the first tick the frame is inside and delete it once the frame leaves.
    /// </summary>
    public class ActionDamage
    {
        public readonly string FrameA;
        public readonly string FrameB;
        public readonly string HitName;
        public readonly float Radius;
        public readonly float StartFrame;
        public readonly float EndFrame;
        public float PowerRate;

        /// <summary>
        /// The chain part whose motion times the window (ACTION_DAMAGE::chara), or null for the character's own.
        /// </summary>
        public string PartName;

        /// <summary>
        /// The open hit, or null while the frame is outside the window.
        /// </summary>
        public ActionCollisionPrimitive Primitive;

        public ActionDamage(string FrameA, string FrameB, string HitName, float Radius, float StartFrame, float EndFrame)
        {
            this.FrameA = FrameA;
            this.FrameB = FrameB;
            this.HitName = HitName;
            this.Radius = Radius;
            this.StartFrame = StartFrame;
            this.EndFrame = EndFrame;
            PowerRate = 1f;
            PartName = null;
            Primitive = null;
        }
    }
}
