using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ReadingScroll
    {
        // Sample both animations at the same time before attaching the prop.
        public static Matrix GetWorld(GltfModel Body, GltfModel Scroll, Matrix BodyWorld)
        {
            float Scale;
            Matrix Grip = HandFrame(Body, "Right", out Scale);
            Vector3 Contact = Point(Scroll.Armature.LogicalNodes, "RightGrip");
            return Matrix.CreateTranslation(-Contact) * Matrix.CreateScale(Scale) * Grip * BodyWorld;
        }

        public static Vector3 GetHandContact(GltfModel Body, string Side, Matrix BodyWorld)
        {
            float Scale;
            Matrix Grip = HandFrame(Body, Side, out Scale);
            return Vector3.Transform(Grip.Translation, BodyWorld);
        }

        public static Vector3 GetRollContact(GltfModel Scroll, string Side, Matrix ScrollWorld)
        {
            return Vector3.Transform(Point(Scroll.Armature.LogicalNodes, Side + "Grip"), ScrollWorld);
        }

        static Matrix HandFrame(GltfModel Body, string Side, out float Scale)
        {
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            Vector3 Hand = Point(ListNodes, Side + "Hand");
            Vector3 Palm = Point(ListNodes, Side + "HandMiddle1") - Hand;
            Scale = Palm.Length() / .10987182f;
            Palm.Normalize();
            Vector3 Right = Point(ListNodes, Side + "HandIndex1") - Point(ListNodes, Side + "HandPinky1");
            Right -= Palm * Vector3.Dot(Right, Palm);
            Right.Normalize();
            float Offset = .02f;
            if (Side == "Left")
            {
                Right = -Right;
                Offset = -.02f;
            }
            Vector3 AcrossPalm = Vector3.Cross(Right, Palm);
            Vector3 Up = Vector3.Normalize(Palm - AcrossPalm);
            Vector3 Backward = Vector3.Cross(Right, Up);
            Matrix Grip = Matrix.Identity;
            Grip.Right = Right;
            Grip.Up = Up;
            Grip.Backward = Backward;
            Grip.Translation = Hand + (Right * Offset + Palm * .075f + Backward * .03f) * Scale;
            return Grip;
        }

        static Vector3 Point(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            NodeInstance Selected = null;
            foreach (NodeInstance ArmatureNode in ListNodes)
            {
                if (ArmatureNode.Name == Name || ArmatureNode.Name == "mixamorig:" + Name)
                {
                    Selected = ArmatureNode;
                    break;
                }
            }
            System.Numerics.Vector3 Position = Selected.ModelMatrix.Translation;
            return new Vector3(Position.X, Position.Y, Position.Z);
        }
    }
}
