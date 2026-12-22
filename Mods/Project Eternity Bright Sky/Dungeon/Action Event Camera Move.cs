using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// _SEN_CMR_SEQ: one order of an event's camera, where the eye and the point it looks at go and in how many frames. The easing takes as many
    /// frames as the move (an ease_rate of 1, the only one the treasure box asks for).
    /// </summary>
    public class ActionEventCameraMove
    {
        public enum Kinds { Delay, Linear, EaseInOut, EaseOut }

        public readonly Kinds Kind;
        public readonly Vector3 Position;
        public readonly Vector3 Target;
        public readonly int Frames;

        public ActionEventCameraMove(Kinds Kind, Vector3 Position, Vector3 Target, int Frames)
        {
            this.Kind = Kind;
            this.Position = Position;
            this.Target = Target;
            this.Frames = Frames;
        }
    }
}
