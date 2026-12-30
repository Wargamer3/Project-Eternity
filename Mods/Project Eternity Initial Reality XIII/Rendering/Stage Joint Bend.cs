using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// How far a turn bends the axis of a joint to its two sides, and how far it rolls the joint around that axis, in radians.
    /// </summary>
    public readonly struct StageJointBend
    {
        // Keeps a turn of nothing from having no direction.
        private const float Nothing = 1e-12f;

        public readonly float FirstSide;
        public readonly float SecondSide;
        public readonly float Roll;

        public StageJointBend(float FirstSide, float SecondSide, float Roll)
        {
            this.FirstSide = FirstSide;
            this.SecondSide = SecondSide;
            this.Roll = Roll;
        }

        public StageJointBend(Quaternion Turn)
        {
            Quaternion RollTurn = Quaternion.Normalize(new Quaternion(Turn.X, 0, 0, Turn.W + Nothing));
            Quaternion BendTurn = Turn * Quaternion.Conjugate(RollTurn);
            FirstSide = GetAngle(BendTurn.Y, BendTurn.W);
            SecondSide = GetAngle(BendTurn.Z, BendTurn.W);
            Roll = GetAngle(RollTurn.X, RollTurn.W);
        }

        // Of the two ways to write a turn, the short one.
        private static float GetAngle(float Side, float Real)
        {
            if (Real < 0)
            {
                return 2 * MathF.Atan2(-Side, -Real);
            }

            return 2 * MathF.Atan2(Side, Real);
        }

        /// <summary>
        /// The bend to the first side, to the second one, then the roll.
        /// </summary>
        public float GetNumber(int NumberIndex)
        {
            switch (NumberIndex)
            {
                case 0:
                    return FirstSide;

                case 1:
                    return SecondSide;

                default:
                    return Roll;
            }
        }

        public Quaternion GetTurn()
        {
            Quaternion BendTurn = Quaternion.Normalize(new Quaternion(0, MathF.Tan(FirstSide / 2), MathF.Tan(SecondSide / 2), 1));
            return BendTurn * new Quaternion(MathF.Sin(Roll / 2), 0, 0, MathF.Cos(Roll / 2));
        }

        /// <summary>
        /// A part of the way it bends, without its roll.
        /// </summary>
        public Quaternion GetPartOfBend(float Share)
        {
            Quaternion BendTurn = new StageJointBend(FirstSide, SecondSide, 0).GetTurn();
            Vector3 Side = new Vector3(BendTurn.X, BendTurn.Y, BendTurn.Z);
            Side /= MathF.Max(Side.Length(), Nothing);
            float HalfAngle = Share * MathF.Acos(Math.Clamp(BendTurn.W, -1, 1));
            return new Quaternion(Side * MathF.Sin(HalfAngle), MathF.Cos(HalfAngle));
        }
    }
}
