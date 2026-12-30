using System.Text;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class AutomatedAction
    {
        public readonly string ActionName;
        public readonly PlayerCharacter Owner;

        public virtual Pose PoseNeeded => Pose.Stand;

        public virtual Pose PoseLeft => Pose.Stand;

        public virtual bool HitStaysInPose => false;

        protected AutomatedAction(string ActionName, PlayerCharacter Owner)
        {
            this.ActionName = ActionName;
            this.Owner = Owner;
        }

        internal virtual SeatMotion.Target GetSeatTarget()
        {
            return null;
        }

        // The clip the step holds the body in while it runs, such as a ladder climb or sleeping, or null to show the body's state.
        internal virtual string HeldClip()
        {
            return null;
        }

        // Starts reading, in the background, the clips the step will play, once it is planned and the body is worn, so it finds them ready.
        // A seated step needs nothing here: the plan reads the sitting clip from its pose.
        internal virtual void PrepareClips()
        {
        }

        // Lines Remote Control's /inspect adds under the step, such as the points a path still has to walk.
        internal virtual void WriteInspection(StringBuilder Report)
        {
        }

        // The step is done as fast as its owner can, as a walk that becomes a run.
        public virtual void Hurry()
        {
        }

        public abstract void OnStarted();

        public abstract void OnCancel();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="gameTime"></param>
        /// <returns>Returns true if running, ruturns false if ended</returns>
        public abstract bool Update(GameTime gameTime);

        public abstract void DoRead(ByteReader BR);

        public abstract void DoWrite(ByteWriter BW);

        protected abstract AutomatedAction Copy();

        public abstract void Draw(CustomSpriteBatch g);

        public abstract void DrawIcon(CustomSpriteBatch g, Vector2 Position);
    }
}
