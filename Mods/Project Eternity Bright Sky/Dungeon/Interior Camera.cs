using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// SetCameraPos: a house's fixed cameras (its CAMERA records). A numbered one watches its own box, in its marker's space; number 0 has no
    /// box and watches the rest of the house, as Queens' i03h05 from its door (camera 0) and from its far half (camera 1).
    /// </summary>
    public class InteriorCamera
    {
        /// <summary>
        /// The camera that watches wherever no other does.
        /// </summary>
        private const int FallbackLink = 0;
        private const int NoCamera = -1;

        /// <summary>
        /// The frames the player stands before another camera takes over.
        /// </summary>
        private const int ChangeDelay = 20;
        private const int MaxCameraCount = 8;

        private readonly List<DungeonSceneFunction> ListCamera;
        private readonly List<Matrix> ListInverseTransform;
        private int ActiveCamera;
        private int ChangeCount;

        public InteriorCamera()
        {
            ListCamera = new List<DungeonSceneFunction>();
            ListInverseTransform = new List<Matrix>();
            ActiveCamera = NoCamera;
            ChangeCount = 0;
        }

        public void AddCamera(DungeonSceneFunction NewCamera)
        {
            if (ListCamera.Count < MaxCameraCount)
            {
                ListCamera.Add(NewCamera);
                ListInverseTransform.Add(Matrix.Invert(NewCamera.Transform));
            }
        }

        /// <summary>
        /// After an event, the camera of the player's place shows at once.
        /// </summary>
        public void ResetDelay()
        {
            ChangeCount = 0;
        }

        /// <summary>
        /// One frame with the player there; true when a camera of the house watches him.
        /// </summary>
        public bool Step(Vector3 PlayerPosition)
        {
            int WatchingCamera = FindCamera(PlayerPosition);
            if (ActiveCamera == NoCamera)
            {
                ActiveCamera = WatchingCamera;
            }

            if (WatchingCamera == NoCamera)
            {
                return false;
            }

            if (ChangeCount <= 0)
            {
                ActiveCamera = WatchingCamera;
                ChangeCount = 0;
            }

            if (WatchingCamera == ActiveCamera)
            {
                ChangeCount = ChangeDelay;
            }
            else
            {
                --ChangeCount;
            }

            return true;
        }

        /// <summary>
        /// Where the active camera stands: at its record's own matrix.
        /// </summary>
        public Vector3 GetEye()
        {
            if (ActiveCamera == NoCamera)
            {
                return Vector3.Zero;
            }

            return ListCamera[ActiveCamera].Transform.Translation;
        }

        private int FindCamera(Vector3 PlayerPosition)
        {
            int FoundCamera = NoCamera;
            for (int C = 0; C < ListCamera.Count; ++C)
            {
                if (ListCamera[C].LinkNumber == FallbackLink)
                {
                    FoundCamera = C;
                    continue;
                }

                Vector3 LocalPosition = Vector3.Transform(PlayerPosition, ListInverseTransform[C]);
                Vector4 Minimum = ListCamera[C].Parameters;
                Vector4 Maximum = ListCamera[C].Values;
                if (LocalPosition.X >= Minimum.X && LocalPosition.Y >= Minimum.Y && LocalPosition.Z >= Minimum.Z
                    && LocalPosition.X <= Maximum.X && LocalPosition.Y <= Maximum.Y && LocalPosition.Z <= Maximum.Z)
                {
                    return C;
                }
            }

            return FoundCamera;
        }

        #region Properties

        public bool HasCamera
        {
            get
            {
                return ListCamera.Count > 0;
            }
        }

        #endregion
    }
}
