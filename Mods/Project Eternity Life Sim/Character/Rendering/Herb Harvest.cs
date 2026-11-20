using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class HerbHarvest
    {
        public const double PullSeconds = 1.92d;

        // Sample the character and patch first; the picked stems then follow the sampled palm.
        public static void Pose(GltfModel Body, GltfModel Patch)
        {
            if (Body.ActiveAnimationName != "Harvest Herbs" || Body.AnimationSeconds < PullSeconds)
            {
                return;
            }
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            float Metres = Vector3.Distance(Point(ListNodes, "RightHandMiddle1"), Point(ListNodes, "RightHand")) / .10987182f;
            Vector3 Hand = Point(ListNodes, "RightHand");
            Vector3 Forward = Vector3.Normalize(Point(ListNodes, "RightHandMiddle1") - Hand);
            Vector3 Radial = Point(ListNodes, "RightHandIndex1") - Point(ListNodes, "RightHandPinky1");
            Radial = Vector3.Normalize(Radial - Forward * Vector3.Dot(Radial, Forward));
            Vector3 Across = Vector3.Cross(-Forward, Radial);
            Vector3 Center = Hand / Metres + Forward * .120f + Across * .026f;
            Matrix4x4 Grip = new Matrix4x4(Across.X, Across.Y, Across.Z, 0f, Radial.X, Radial.Y, Radial.Z, 0f, Forward.X, Forward.Y, Forward.Z, 0f, Center.X, Center.Y, Center.Z, 1f);
            Patch.Armature.SetModelMatrix("Herb", Grip);
        }

        static Vector3 Point(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            return ListNodes[SeatMotion.Find(ListNodes, Name)].ModelMatrix.Translation;
        }
    }
}
