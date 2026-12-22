using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A monster of the floor in the hands of a story event, the one Monica's monster form talks with. The floor keeps drawing it.
    /// </summary>
    public class StoryEventMonster : StoryEventObject
    {
        private readonly ActionMonster Talker;

        public StoryEventMonster(ActionMonster Talker)
        {
            this.Talker = Talker;
        }

        public override Vector3 GetPosition()
        {
            return Talker.Position;
        }

        public override void SetPosition(Vector3 NewPosition)
        {
            Talker.Position = NewPosition;
            Talker.Velocity = Vector3.Zero;
        }

        public override Vector3 GetRotation()
        {
            return new Vector3(0f, Talker.Facing, 0f);
        }

        public override void SetRotation(Vector3 NewRotation)
        {
            Talker.Facing = NewRotation.Y;
        }

        public override void SetMotion(string MotionName, int Flags, float StepRate)
        {
            Talker.Motion.SetMotion(MotionName, Flags);
        }

        public override void ResetMotion()
        {
            Talker.Motion.ResetMotion();
        }

        public override void DriveMotion()
        {
            Talker.Motion.NormalDrive();
        }

        public override void SetMotionBlend(float BlendSpeed)
        {
            Talker.Motion.SetBlendSpeed(BlendSpeed);
        }

        public override void SetMotionTime(float Time)
        {
            Talker.Motion.SetTime(Time);
        }

        public override bool CheckMotionEnd()
        {
            return Talker.Motion.CheckMotionEnd();
        }

        public override bool IsMotionOver()
        {
            return Talker.Motion.Status == ActionMotion.StatusNone || Talker.Motion.Status == ActionMotion.StatusEnd;
        }

        public override float GetMotionProgress()
        {
            return Talker.Motion.FrameRatio;
        }

        public override string GetMotionName()
        {
            return Talker.Motion.NowMotionName;
        }

        public override void Step(ActionSounds Sounds)
        {
            Talker.Motion.NormalDrive();
        }
    }
}
