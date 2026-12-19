using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class MiningTool
    {
        public const double ImpactSeconds = 4d / 3d;

        // Sample body and prop first. Both palms define the shaft; the prop supplies the head's roll.
        public static void Pose(GltfModel Body, GltfModel Rock)
        {
            switch (Body.ActiveAnimationName)
            {
                case "Mining Start":
                case "Mining Strike":
                case "Mining Finish":
                    break;

                default:
                    return;
            }
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            float Metres = Vector3.Distance(Point(ListNodes, "RightHandMiddle1"), Point(ListNodes, "RightHand")) / .10987182f;
            Vector3 Right = Grip(ListNodes, "Right", .026f, Metres);
            Vector3 Left = Grip(ListNodes, "Left", -.026f, Metres);
            NodeInstance Pickaxe = GetPickaxe(Rock);
            Matrix4x4 Authored = Pickaxe.ModelMatrix;
            Vector3 Shaft = Vector3.Normalize(Right - Left);
            Vector3 Across = new Vector3(Authored.M11, Authored.M12, Authored.M13);
            Across = Vector3.Normalize(Across - Shaft * Vector3.Dot(Across, Shaft));
            Vector3 Face = Vector3.Cross(Across, Shaft);
            Matrix4x4 Held = new Matrix4x4(Across.X, Across.Y, Across.Z, 0f, Shaft.X, Shaft.Y, Shaft.Z, 0f, Face.X, Face.Y, Face.Z, 0f, Right.X, Right.Y, Right.Z, 1f);
            Rock.Armature.SetModelMatrix("Pickaxe", Held);
        }

        static Vector3 Grip(IReadOnlyList<NodeInstance> ListNodes, string Side, float Offset, float Metres)
        {
            Vector3 Hand = Point(ListNodes, Side + "Hand");
            Vector3 Forward = Vector3.Normalize(Point(ListNodes, Side + "HandMiddle1") - Hand);
            Vector3 Radial = Point(ListNodes, Side + "HandIndex1") - Point(ListNodes, Side + "HandPinky1");
            Radial = Vector3.Normalize(Radial - Forward * Vector3.Dot(Radial, Forward));
            Vector3 Across = Vector3.Cross(-Forward, Radial);
            return Hand / Metres + Forward * .120f + Across * Offset;
        }

        static Vector3 Point(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            return ListNodes[SeatMotion.Find(ListNodes, Name)].ModelMatrix.Translation;
        }

        static NodeInstance GetPickaxe(GltfModel Rock)
        {
            foreach (NodeInstance RockNode in Rock.Armature.LogicalNodes)
            {
                if (RockNode.Name == "Pickaxe")
                {
                    return RockNode;
                }
            }
            return null;
        }
    }
}
