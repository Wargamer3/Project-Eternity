using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One event box of a PARTS template (a FUNC_DATA with a FUNC_EVENT_DATA, CFuncPoint): its event number (the script program it runs, such
    /// as 300 for a way on's gate) and its box, a sphere of radius 1 scaled, turned and moved by FUNC_POS as the pieces are.
    /// </summary>
    public class GridMapEvent
    {
        public int EventNumber;
        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;

        public Matrix Local
        {
            get
            {
                return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                    * Matrix.CreateTranslation(Position);
            }
        }

        public GridMapEvent(int EventNumber)
        {
            this.EventNumber = EventNumber;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
        }
    }
}
