using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CAfterWire: the ring of the last 16 places a weapon's experience orb passed (AFTER_WIRE_POINT_MAX), from which a smooth line is drawn
    /// behind it.
    /// </summary>
    public class ActionAfterWire
    {
        public const int PointCount = 16;

        public bool IsOn;
        public int ShownCount;
        private readonly Vector3[] ArrayPoint;
        private int WriteIndex;
        private int Newest;

        public ActionAfterWire()
        {
            ArrayPoint = new Vector3[PointCount];
            IsOn = false;
            ShownCount = 0;
            WriteIndex = 0;
            Newest = 0;
        }

        /// <summary>
        /// CAfterWire::SetMode: on or off, the ring emptied.
        /// </summary>
        public void SetMode(bool IsOn)
        {
            this.IsOn = IsOn;
            WriteIndex = 0;
            Newest = 0;
            ShownCount = 0;
        }

        /// <summary>
        /// CAfterWire::SetPos: the orb's place written over the oldest.
        /// </summary>
        public void SetPosition(Vector3 Position)
        {
            ArrayPoint[WriteIndex] = Position;
            Newest = WriteIndex;
            ++WriteIndex;
            if (WriteIndex > PointCount - 1)
            {
                WriteIndex = 0;
            }

            if (ShownCount < PointCount)
            {
                ++ShownCount;
            }
        }

        /// <summary>
        /// The ring's places from the oldest to the newest, into ArrayOrdered; returns how many.
        /// </summary>
        public int GetOrderedPoints(Vector3[] ArrayOrdered)
        {
            int Oldest = 0;
            if (ShownCount >= PointCount)
            {
                Oldest = (Newest + 1) % PointCount;
            }

            for (int P = 0; P < ShownCount; ++P)
            {
                ArrayOrdered[P] = ArrayPoint[(Oldest + P) % PointCount];
            }

            return ShownCount;
        }
    }
}
