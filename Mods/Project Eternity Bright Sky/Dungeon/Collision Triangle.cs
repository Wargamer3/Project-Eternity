using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A triangle of a map part, placed in the world, that blocks or carries the characters.
    /// </summary>
    public class CollisionTriangle
    {
        /// <summary>
        /// A triangle whose normal points up at least this much carries characters; a steeper one is a wall.
        /// </summary>
        public const float GroundNormalY = 0.5f;

        public readonly Vector3 A;
        public readonly Vector3 B;
        public readonly Vector3 C;
        public readonly Vector3 Normal;
        public readonly BoundingBox Bounds;

        /// <summary>
        /// The floor piece the triangle belongs to, counting from 1, or DungeonCollision.NoPiece for the fixed map.
        /// </summary>
        public readonly int PieceNumber;

        /// <summary>
        /// The query modes that pass through the triangle (CCPolyInfo's ignore mask).
        /// </summary>
        public readonly int IgnoreMask;

        /// <summary>
        /// The step sounds of the ground (CCPolyInfo's foot_sound).
        /// </summary>
        public readonly int FootSound;

        /// <summary>
        /// What the ground is made of (CCPolyInfo's ground_kind): 10 is the ground over a drop that only a hovering character reaches.
        /// </summary>
        public readonly int GroundKind;

        public bool IsGround
        {
            get
            {
                return Math.Abs(Normal.Y) >= GroundNormalY;
            }
        }

        public bool IsDegenerate
        {
            get
            {
                return Normal.LengthSquared() == 0f;
            }
        }

        public CollisionTriangle(Vector3 A, Vector3 B, Vector3 C, int PieceNumber, int IgnoreMask, int FootSound)
            : this(A, B, C, PieceNumber, IgnoreMask, FootSound, 0)
        {
        }

        public CollisionTriangle(Vector3 A, Vector3 B, Vector3 C, int PieceNumber, int IgnoreMask, int FootSound, int GroundKind)
        {
            this.A = A;
            this.B = B;
            this.C = C;
            this.PieceNumber = PieceNumber;
            this.IgnoreMask = IgnoreMask;
            this.FootSound = FootSound;
            this.GroundKind = GroundKind;
            Normal = Vector3.Cross(B - A, C - A);

            if (Normal.LengthSquared() > 0f)
            {
                Normal.Normalize();
            }

            Bounds = new BoundingBox(Vector3.Min(A, Vector3.Min(B, C)), Vector3.Max(A, Vector3.Max(B, C)));
        }

        /// <summary>
        /// Height of the triangle's plane under a point, when the point lies inside the triangle seen from above.
        /// </summary>
        public bool GetHeightAt(float X, float Z, out float Height)
        {
            Height = 0f;

            if (X < Bounds.Min.X || X > Bounds.Max.X || Z < Bounds.Min.Z || Z > Bounds.Max.Z || Math.Abs(Normal.Y) < 0.0001f)
            {
                return false;
            }

            float Side1 = GetSide(A, B, X, Z);
            float Side2 = GetSide(B, C, X, Z);
            float Side3 = GetSide(C, A, X, Z);
            bool HasNegative = Side1 < 0f || Side2 < 0f || Side3 < 0f;
            bool HasPositive = Side1 > 0f || Side2 > 0f || Side3 > 0f;

            if (HasNegative && HasPositive)
            {
                return false;
            }

            Height = A.Y - (Normal.X * (X - A.X) + Normal.Z * (Z - A.Z)) / Normal.Y;
            return true;
        }

        private static float GetSide(Vector3 Start, Vector3 End, float X, float Z)
        {
            return (End.X - Start.X) * (Z - Start.Z) - (End.Z - Start.Z) * (X - Start.X);
        }

        /// <summary>
        /// Closest point of the triangle to a point (Ericson, Real-Time Collision Detection 5.1.5).
        /// </summary>
        public Vector3 GetClosestPoint(Vector3 Point)
        {
            Vector3 AB = B - A;
            Vector3 AC = C - A;
            Vector3 AP = Point - A;
            float D1 = Vector3.Dot(AB, AP);
            float D2 = Vector3.Dot(AC, AP);
            if (D1 <= 0f && D2 <= 0f)
            {
                return A;
            }

            Vector3 BP = Point - B;
            float D3 = Vector3.Dot(AB, BP);
            float D4 = Vector3.Dot(AC, BP);
            if (D3 >= 0f && D4 <= D3)
            {
                return B;
            }

            float VC = D1 * D4 - D3 * D2;
            if (VC <= 0f && D1 >= 0f && D3 <= 0f)
            {
                return A + AB * (D1 / (D1 - D3));
            }

            Vector3 CP = Point - C;
            float D5 = Vector3.Dot(AB, CP);
            float D6 = Vector3.Dot(AC, CP);
            if (D6 >= 0f && D5 <= D6)
            {
                return C;
            }

            float VB = D5 * D2 - D1 * D6;
            if (VB <= 0f && D2 >= 0f && D6 <= 0f)
            {
                return A + AC * (D2 / (D2 - D6));
            }

            float VA = D3 * D6 - D5 * D4;
            if (VA <= 0f && (D4 - D3) >= 0f && (D5 - D6) >= 0f)
            {
                return B + (C - B) * ((D4 - D3) / ((D4 - D3) + (D5 - D6)));
            }

            float Denominator = 1f / (VA + VB + VC);
            return A + AB * (VB * Denominator) + AC * (VC * Denominator);
        }
    }
}
