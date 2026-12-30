using System.Numerics;

namespace ProjectEternity.Core.Graphics.Importing
{
    // What one bone of a Mixamo file does, away from its rest, once a frame.
    public sealed class MixamoBoneMotion
    {
        public readonly string Name;
        public readonly Quaternion RestRotation;
        public readonly Vector3 RestPosition;
        public readonly Quaternion[] ArrayTurn;
        // Null for every bone but the hips, the only ones that move away from their parent.
        public readonly Vector3[] ArrayMove;

        public MixamoBoneMotion(string Name, Quaternion RestRotation, Vector3 RestPosition, int FrameCount, bool Moves)
        {
            this.Name = Name;
            this.RestRotation = RestRotation;
            this.RestPosition = RestPosition;
            ArrayTurn = new Quaternion[FrameCount];
            if (Moves)
            {
                ArrayMove = new Vector3[FrameCount];
            }
        }

        // The rotation at Frame of a bone whose own rest is BindRotation.
        public Quaternion GetRotation(Quaternion BindRotation, int Frame, float Amount)
        {
            Quaternion Turn = ArrayTurn[Frame];
            if (Amount > 0f)
            {
                Turn = Quaternion.Slerp(Turn, ArrayTurn[Frame + 1], Amount);
            }

            return Quaternion.Normalize(BindRotation * Turn);
        }

        // The place at Frame of hips that rest at BindPosition, moved in proportion to how high they stand.
        public Vector3 GetPosition(Quaternion BindRotation, Vector3 BindPosition, int Frame, float Amount)
        {
            Vector3 Move = ArrayMove[Frame];
            if (Amount > 0f)
            {
                Move = Vector3.Lerp(Move, ArrayMove[Frame + 1], Amount);
            }

            float Unit = 1f;
            if (RestPosition.Length() > 0.001f)
            {
                Unit = BindPosition.Length() / RestPosition.Length();
            }

            return BindPosition + Vector3.Transform(Move, BindRotation * Quaternion.Inverse(RestRotation)) * Unit;
        }
    }
}
