using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SmithingTools
    {
        // Sample both clips first. Held tools then follow the interpolated hands;
        // independently interpolated prop keys can slip during a fast strike.
        public static void Pose(GltfModel Body, GltfModel Station)
        {
            string Clip = Body.ActiveAnimationName;
            bool HammerHeld;
            bool TongsHeld;
            switch (Clip)
            {
                case "Smithing Start":
                    HammerHeld = Body.AnimationSeconds >= .648d;
                    TongsHeld = Body.AnimationSeconds >= .72d;
                    break;

                case "Smithing Strike":
                    HammerHeld = true;
                    TongsHeld = true;
                    break;

                case "Smithing Finish":
                    HammerHeld = Body.AnimationSeconds <= 1.188d;
                    TongsHeld = Body.AnimationSeconds <= 1.206d;
                    break;

                default:
                    return;
            }
            if (HammerHeld)
            {
                Station.Armature.SetModelMatrix("Hammer", GetGrip(Body, "Right", .026f));
            }
            if (TongsHeld)
            {
                Station.Armature.SetModelMatrix("Tongs", GetGrip(Body, "Left", -.026f));
            }
        }

        static Matrix4x4 GetGrip(GltfModel Body, string Side, float PalmOffset)
        {
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            float Metres = Vector3.Distance(Point(ListNodes, "RightHandMiddle1"), Point(ListNodes, "RightHand")) / .10987182f;
            Vector3 Hand = Point(ListNodes, Side + "Hand");
            Vector3 Forward = Vector3.Normalize(Point(ListNodes, Side + "HandMiddle1") - Hand);
            Vector3 Radial = Point(ListNodes, Side + "HandIndex1") - Point(ListNodes, Side + "HandPinky1");
            Radial = Vector3.Normalize(Radial - Forward * Vector3.Dot(Radial, Forward));
            Vector3 Across = Vector3.Cross(-Forward, Radial);
            Vector3 Center = Hand / Metres + Forward * .120f + Across * PalmOffset;
            return new Matrix4x4(Across.X, Across.Y, Across.Z, 0f, Radial.X, Radial.Y, Radial.Z, 0f, Forward.X, Forward.Y, Forward.Z, 0f, Center.X, Center.Y, Center.Z, 1f);
        }

        static Vector3 Point(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            return ListNodes[SeatMotion.Find(ListNodes, Name)].ModelMatrix.Translation;
        }
    }
}
