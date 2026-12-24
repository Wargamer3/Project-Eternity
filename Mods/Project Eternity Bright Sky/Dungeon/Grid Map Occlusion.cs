using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A wall of a map's .cfg that hides the map's own parts behind it (OCCLUSION_PLANE, COcclusion): four corners around a row of houses.
    /// </summary>
    public class GridMapOcclusion
    {
        private const int CornerCount = 4;

        /// <summary>
        /// Nearer than this, the wall is seen on its edge and hides nothing.
        /// </summary>
        private const float EdgeDistance = 1f;

        private readonly Vector3[] ArrayCorner;
        private readonly Vector3 Center;

        /// <summary>
        /// The way the wall looks, away from the eye.
        /// </summary>
        private Vector3 Normal;
        private Vector3 Eye;

        /// <summary>
        /// The four planes through the eye and the sides of the wall, which look into it.
        /// </summary>
        private readonly Vector3[] ArraySideNormal;
        private bool IsHiding;

        public GridMapOcclusion(Vector3[] ArrayCorner)
        {
            this.ArrayCorner = ArrayCorner;
            Center = Vector3.Zero;
            foreach (Vector3 ActiveCorner in ArrayCorner)
            {
                Center += ActiveCorner / CornerCount;
            }

            Normal = Vector3.Zero;
            Eye = Vector3.Zero;
            ArraySideNormal = new Vector3[CornerCount];
            IsHiding = false;
        }

        /// <summary>
        /// COcclusion::Setup: where the wall is seen from.
        /// </summary>
        public void SetEye(Vector3 Eye)
        {
            this.Eye = Eye;
            Normal = Vector3.Normalize(Vector3.Cross(ArrayCorner[1] - ArrayCorner[0], ArrayCorner[CornerCount - 1] - ArrayCorner[0]));
            float Distance = Vector3.Dot(Normal, Center - Eye);
            if (Distance < 0f)
            {
                Normal = -Normal;
            }

            IsHiding = Math.Abs(Distance) >= EdgeDistance;
            if (!IsHiding)
            {
                return;
            }

            for (int C = 0; C < CornerCount; ++C)
            {
                Vector3 SideNormal = Vector3.Normalize(Vector3.Cross(ArrayCorner[C] - Eye, ArrayCorner[(C + 1) % CornerCount] - Eye));
                if (Vector3.Dot(SideNormal, Center - Eye) < 0f)
                {
                    SideNormal = -SideNormal;
                }

                ArraySideNormal[C] = SideNormal;
            }
        }

        /// <summary>
        /// COcclusion::CheckSphere: whether the whole sphere stands behind the wall.
        /// </summary>
        public bool IsHidden(BoundingSphere Sphere)
        {
            if (!IsHiding || Vector3.Dot(Normal, Sphere.Center - Center) < Sphere.Radius)
            {
                return false;
            }

            foreach (Vector3 ActiveSideNormal in ArraySideNormal)
            {
                if (Vector3.Dot(ActiveSideNormal, Sphere.Center - Eye) < Sphere.Radius)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
