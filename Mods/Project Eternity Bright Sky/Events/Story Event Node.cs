using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One order in the sequence of a story event's object (_SEN_OBJ_SEQ) or of its camera (_SEN_CMR_SEQ).
    /// </summary>
    public class StoryEventNode
    {
        public enum NodeKinds
        {
            Delay, SetPosition, Move, MoveEased, ClearPath, SetPathTicks, AddPathPoint, StartPath, Jump, SetRotation, Rotate, SetMotion, NextMotion,
            WaitMotion, ResetMotion, DriveMotion, SetMotionBlend, SetMotionTime, SetMotionStep, SetTextureAnimation, SetColor, SetScale, PlaySound, SetReference,
            TurnToward,
            FollowObject, ReleaseObject, Orbit, OrbitEased, FadeIn, FadeOut, Quake, AttachObject, Slow,
            QuakeReference, SetFramePosition, AddPosition, RotateEased, MoveReference
        }

        /// <summary>
        /// The easing of a MoveEased (SCENE_SEQ_EASE): slow at both ends, at the start or at the end.
        /// </summary>
        public const int EaseBoth = 0;
        public const int EaseStart = 1;
        public const int EaseEnd = 2;

        /// <summary>
        /// The Move of an object kept on the ground.
        /// </summary>
        public const int GroundedMove = 1;

        public readonly NodeKinds NodeKind;

        public Vector4 Value;

        /// <summary>
        /// The point a camera move goes to look at, or its place from the object it follows.
        /// </summary>
        public Vector4 Reference;

        /// <summary>
        /// The object the camera follows, or carries in front of it, or the one an object is kept at a frame of.
        /// </summary>
        public StoryEventObject Target;
        public int TickCount;

        /// <summary>
        /// The easing, the grounded move or the motion's flags.
        /// </summary>
        public int Mode;

        /// <summary>
        /// The part of the move eased, a jump's gravity, a motion's step, blend or time, or how far in front of the camera an object stands.
        /// </summary>
        public float Rate;

        /// <summary>
        /// A motion's, a texture animation's, a sound bank's or a frame's name.
        /// </summary>
        public string Name;
        public bool IsStarted;

        public StoryEventNode(NodeKinds NodeKind)
        {
            this.NodeKind = NodeKind;
            Value = Vector4.Zero;
            Reference = Vector4.Zero;
            Target = null;
            TickCount = 0;
            Mode = 0;
            Rate = 0f;
            Name = string.Empty;
            IsStarted = false;
        }

        public Vector3 GetVector()
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }
    }
}
