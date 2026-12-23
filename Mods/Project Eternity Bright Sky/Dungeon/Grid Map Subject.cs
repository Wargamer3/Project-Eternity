using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Something of a PARTS template Max's camera takes an idea from (a FUNC_DATA "invent" with its FUNC_INVENT_DATA): the idea's number, the box the
    /// middle of the picture has to be on, how far from it the photo still counts and from which side.
    /// </summary>
    public class GridMapSubject
    {
        private const float DefaultRange = 400f;
        private const int RangeArgument = 8;
        private const int AngleArgument = 9;

        public readonly int IdeaNumber;
        public readonly BoundingBox Box;
        public readonly float Range;

        /// <summary>
        /// How far the camera may stand from straight before it, in radians; at 0 or less it may stand on any side.
        /// </summary>
        public readonly float Angle;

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

        public GridMapSubject(GridMapStatement SubjectStatement)
        {
            IdeaNumber = SubjectStatement.GetInteger(0);
            Vector3 Corner = new Vector3(SubjectStatement.GetNumber(1), SubjectStatement.GetNumber(2), SubjectStatement.GetNumber(3));
            Vector3 OtherCorner = new Vector3(SubjectStatement.GetNumber(4), SubjectStatement.GetNumber(5), SubjectStatement.GetNumber(6));
            Box = new BoundingBox(Vector3.Min(Corner, OtherCorner), Vector3.Max(Corner, OtherCorner));
            Range = SubjectStatement.GetNumber(RangeArgument);
            if (Range == 0f)
            {
                Range = DefaultRange;
            }

            Angle = MathHelper.ToRadians(SubjectStatement.GetNumber(AngleArgument));
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
        }
    }
}
