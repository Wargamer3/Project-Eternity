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

        internal virtual string RestingClip()
        {
            return null;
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
