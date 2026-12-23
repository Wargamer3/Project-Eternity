using System;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The parts of a bow model that move when it is drawn: the string goes to the fingers and keeps its length, so the limbs turn toward it.
    // Tools/Life Sim/split_bow_model.py makes them. The bow is along Y, with its string on the side of +X.
    public static class BowString
    {
        private const string UpperLimbName = "Upper Limb";
        private const string LowerLimbName = "Lower Limb";
        private const string UpperStringName = "Upper String";
        private const string LowerStringName = "Lower String";
        // A string pulled farther than the limbs can turn stretches the rest of the way.
        private const float LargestTurn = .5f;

        // False for a model in one piece, which stays as it is when it is drawn.
        public static bool HasString(GltfModel Bow)
        {
            return GetNode(Bow, UpperLimbName) != null && GetNode(Bow, LowerLimbName) != null && GetNode(Bow, UpperStringName) != null && GetNode(Bow, LowerStringName) != null;
        }

        // The middle of the string of a bow at rest.
        public static Vector3 GetMiddle(GltfModel Bow)
        {
            return new Vector3(GetNode(Bow, UpperStringName).LocalMatrix.Translation.X, 0f, 0f);
        }

        // Fingers: where the string is held, behind its middle at rest.
        public static void Pull(GltfModel Bow, Vector3 Fingers)
        {
            float Turn = GetLimbTurn(Bow, Fingers.X);
            PullHalf(Bow, UpperLimbName, UpperStringName, -Turn, Fingers);
            PullHalf(Bow, LowerLimbName, LowerStringName, Turn, Fingers);
        }

        public static void Release(GltfModel Bow)
        {
            Bow.Armature.SetPoseTransforms();
        }

        // How far each limb turns for the string to reach that far behind the bow. Both turn as much, even when the fingers aren't at the middle of the string.
        private static float GetLimbTurn(GltfModel Bow, float Reach)
        {
            Vector3 Hinge = GetNode(Bow, UpperLimbName).LocalMatrix.Translation;
            Vector3 Tip = GetNode(Bow, UpperStringName).LocalMatrix.Translation;
            Vector2 Limb = new Vector2(Tip.X - Hinge.X, Tip.Y - Hinge.Y);
            Vector2 Held = new Vector2(Reach - Hinge.X, -Hinge.Y);

            // The limb, half of the string and the way from the hinge to the fingers are the sides of a triangle.
            float LimbLength = Limb.Length();
            float HeldLength = Held.Length();
            float HingeCosine = (LimbLength * LimbLength + HeldLength * HeldLength - Tip.Y * Tip.Y) / (2f * LimbLength * HeldLength);
            float PulledAngle = MathF.Atan2(Held.Y, Held.X) + MathF.Acos(Math.Clamp(HingeCosine, -1f, 1f));
            return Math.Clamp(MathF.Atan2(Limb.Y, Limb.X) - PulledAngle, 0f, LargestTurn);
        }

        private static void PullHalf(GltfModel Bow, string LimbName, string StringName, float Turn, Vector3 Fingers)
        {
            Vector3 Hinge = GetNode(Bow, LimbName).LocalMatrix.Translation;
            Vector3 Tip = GetNode(Bow, StringName).LocalMatrix.Translation;
            Matrix4x4 LimbTurn = Matrix4x4.CreateRotationZ(Turn);
            Vector3 PulledTip = Hinge + Vector3.Transform(Tip - Hinge, LimbTurn);
            Bow.Armature.SetLocalMatrix(LimbName, LimbTurn * Matrix4x4.CreateTranslation(Hinge));

            Vector3 RestHalf = new Vector3(0f, -Tip.Y, 0f);
            Vector3 PulledHalf = Fingers - PulledTip;
            Matrix4x4 Stretch = Matrix4x4.CreateScale(1f, PulledHalf.Length() / RestHalf.Length(), 1f);
            Matrix4x4 StringTurn = Matrix4x4.CreateFromQuaternion(GetTurn(Vector3.Normalize(RestHalf), Vector3.Normalize(PulledHalf)));
            Bow.Armature.SetLocalMatrix(StringName, Stretch * StringTurn * Matrix4x4.CreateTranslation(PulledTip));
        }

        // The shortest turn from one direction to another, which are never opposite.
        private static Quaternion GetTurn(Vector3 From, Vector3 To)
        {
            Vector3 Axis = Vector3.Cross(From, To);
            return Quaternion.Normalize(new Quaternion(Axis, 1f + Vector3.Dot(From, To)));
        }

        private static NodeInstance GetNode(GltfModel Bow, string NodeName)
        {
            foreach (NodeInstance ActiveNode in Bow.Armature.LogicalNodes)
            {
                if (ActiveNode.Name == NodeName)
                {
                    return ActiveNode;
                }
            }

            return null;
        }
    }
}
