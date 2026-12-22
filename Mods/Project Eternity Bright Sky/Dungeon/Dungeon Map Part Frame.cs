using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a script did to a frame (CFrame) of a map part: its place added to the frame's own (SetPosition), its turn put after the frame's
    /// own (SetRotType(2) and SetRotation: sceVu0RotMatrix turns the frame's matrix in its parent), its scale put before (SetScale), and
    /// whether it is drawn and stands (draw_on, flags).
    /// </summary>
    public class DungeonMapPartFrame
    {
        public Vector3 Offset;
        public Vector3 Rotation;
        public Vector3 Scale;
        public bool IsShown;

        public DungeonMapPartFrame()
        {
            Offset = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
            IsShown = true;
        }

        /// <summary>
        /// CFrame::GetLWMatrix's local matrix: Local scaled along its own axes, turned about X, then Y, then Z where it stands, then moved.
        /// </summary>
        public static Matrix GetLocal(Matrix Local, Vector3 Offset, Vector3 Rotation, Vector3 Scale)
        {
            Vector3 Translation = Local.Translation;
            Local.Translation = Vector3.Zero;
            return Matrix.CreateScale(Scale) * Local * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y)
                * Matrix.CreateRotationZ(Rotation.Z) * Matrix.CreateTranslation(Translation + Offset);
        }

        public Matrix GetLocal(Matrix Local)
        {
            return GetLocal(Local, Offset, Rotation, Scale);
        }
    }
}
