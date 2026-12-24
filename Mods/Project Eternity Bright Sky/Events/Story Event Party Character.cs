using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The character the player leads, in the hands of a story event (character 0 of the scripts): the event moves the dungeon's own character, which
    /// keeps its clothes, its weapons and the Ridepod's parts.
    /// </summary>
    public class StoryEventPartyCharacter : StoryEventObject
    {
        private readonly ActionCharacter Player;
        private readonly CharacterModel Model;

        public StoryEventPartyCharacter(ActionCharacter Player, CharacterModel Model)
        {
            this.Player = Player;
            this.Model = Model;
        }

        public override Vector3 GetPosition()
        {
            return Player.Position;
        }

        /// <summary>
        /// The place the character was in is forgotten with it, so the move is not taken for a step.
        /// </summary>
        public override void SetPosition(Vector3 NewPosition)
        {
            Player.Position = NewPosition;
            Player.OldPosition = NewPosition;
            Player.Velocity = Vector3.Zero;
        }

        public override float GetBodyHeight()
        {
            return Player.BodyHeight;
        }

        public override Vector3 GetRotation()
        {
            return new Vector3(0f, Player.Facing, 0f);
        }

        public override void SetRotation(Vector3 NewRotation)
        {
            Player.Facing = NewRotation.Y;
        }

        public override void SetMotion(string MotionName, int Flags, float StepRate)
        {
            Player.SetEventMotion(MotionName, Flags, StepRate);
        }

        public override void ResetMotion()
        {
            Player.Motion.ResetMotion();
        }

        public override void DriveMotion()
        {
            Player.Motion.NormalDrive();
        }

        public override void SetMotionBlend(float BlendSpeed)
        {
            Player.Motion.SetBlendSpeed(BlendSpeed);
        }

        public override void SetMotionTime(float Time)
        {
            Player.Motion.SetTime(Time);
        }

        public override void SetMotionStep(float StepRate)
        {
            Player.Motion.StepRate = StepRate;
        }

        public override bool CheckMotionEnd()
        {
            return Player.Motion.CheckMotionEnd();
        }

        public override bool IsMotionOver()
        {
            return Player.Motion.Status == ActionMotion.StatusNone || Player.Motion.Status == ActionMotion.StatusEnd;
        }

        public override float GetMotionProgress()
        {
            return Player.Motion.FrameRatio;
        }

        public override string GetMotionName()
        {
            return Player.Motion.NowMotionName;
        }

        public override void SetFootSound(int FootSound)
        {
            Player.FootSound = FootSound;
        }

        public override Matrix GetNodeWorld(string NodeName)
        {
            Player.PoseModel(Model);
            return Model.GetNodeMatrix(NodeName) * Player.World;
        }

        public override void Step(ActionSounds Sounds)
        {
            Player.StepMotion();
        }
    }
}
