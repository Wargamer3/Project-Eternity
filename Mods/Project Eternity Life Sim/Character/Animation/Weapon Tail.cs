using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using Numerics = System.Numerics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A chain, a cord or a lash of a weapon: a row of joints that follow its handle, hang under it and lie on the ground.
    // Tools/Blender/weapon_modeling.py names its nodes: "Chain 1 Link 1", one for each piece, at the joint where the piece starts and with +Y along it, and "Chain 1 End".
    public sealed class WeaponTail
    {
        // Slack, springy as a whip, or stiff as a blade made of pieces.
        private enum Kinds { Chain, Lash, Spring }

        private const float GravityMeters = 9.81f;
        // How fast the air stops it, and how fast its swing under the handle dies, as shares of their speeds each second. It dies fast in the hand of someone who runs, whose arms would
        // make it turn around, and slowly after a Strike.
        private const float AirDrag = .6f;
        private const float CarriedDrag = 6.5f;
        private const float SwingDrag = 2.2f;
        private const float FloorDrag = 14f;
        private const float ThicknessMeters = .012f;
        // How fast a springy one goes back in line, as a share of its bend each second.
        private const float LashStraightening = .5f;
        // How fast a Strike sends it to its target, as a share of the way each second.
        private const float CastRate = 34f;
        // What hangs from its end pulls it more than it is pulled.
        private const float EndGive = .18f;
        private const int PassCount = 10;

        private readonly Kinds Kind;
        private readonly Vector3 ModelStart;
        private readonly List<string> ListLinkName;
        // In the units of the model.
        private readonly List<float> ListLength;
        // Its joints from the handle to its end, in absolute world units.
        private readonly List<Vector3> ListJoint;
        private readonly List<Vector3> ListPreviousJoint;
        private float PreviousSeconds;

        private WeaponTail(Kinds Kind, Vector3 ModelStart)
        {
            this.Kind = Kind;
            this.ModelStart = ModelStart;
            ListLinkName = new List<string>();
            ListLength = new List<float>();
            ListJoint = new List<Vector3>();
            ListPreviousJoint = new List<Vector3>();
        }

        public static bool HasTail(GltfModel WeaponModel)
        {
            foreach (NodeInstance ActiveNode in WeaponModel.Armature.LogicalNodes)
            {
                if (IsLink(ActiveNode))
                {
                    return true;
                }
            }

            return false;
        }

        // Those of a model that no motion has posed.
        public static List<WeaponTail> ReadTails(GltfModel WeaponModel)
        {
            List<WeaponTail> ListTail = new List<WeaponTail>();
            foreach (Kinds TailKind in Enum.GetValues<Kinds>())
            {
                int Number = 1;
                while (FindNode(WeaponModel, TailKind + " " + Number + " Link 1") != null)
                {
                    ListTail.Add(ReadTail(WeaponModel, TailKind, TailKind + " " + Number));
                    Number++;
                }
            }

            return ListTail;
        }

        // Leaves only the stiff part of the weapon, as each piece shrinks to the place where it starts.
        public static void Fold(GltfModel WeaponModel)
        {
            foreach (NodeInstance ActiveNode in WeaponModel.Armature.LogicalNodes)
            {
                if (IsLink(ActiveNode))
                {
                    NodeInstance FirstLink = FindNode(WeaponModel, ActiveNode.Name.Substring(0, ActiveNode.Name.IndexOf(" Link ", StringComparison.Ordinal)) + " Link 1");
                    Numerics.Matrix4x4 Folded = Numerics.Matrix4x4.CreateScale(0f) * Numerics.Matrix4x4.CreateTranslation(FirstLink.LocalMatrix.Translation);
                    ActiveNode.LocalMatrix = Folded;
                }
            }
        }

        // Straight down from the handle.
        public void Hang(Matrix WeaponWorld)
        {
            float MeterUnits = WeaponWorld.Up.Length();
            Vector3 Joint = WorldAnchor.Absolute(Vector3.Transform(ModelStart, WeaponWorld));
            ListJoint.Clear();
            ListJoint.Add(Joint);
            foreach (float Length in ListLength)
            {
                Joint += Vector3.Down * (Length * MeterUnits);
                ListJoint.Add(Joint);
            }

            ListPreviousJoint.Clear();
            ListPreviousJoint.AddRange(ListJoint);
            PreviousSeconds = 0f;
        }

        // Where its first joint was at the end of the last step.
        public Vector3 GetStart()
        {
            return ListJoint[0];
        }

        // Where the handle has it, in the frame of that matrix.
        public Vector3 GetHeldStart(Matrix WeaponWorld)
        {
            return Vector3.Transform(ModelStart, WeaponWorld);
        }

        // One step of its swing. Start: where the handle has it at the end of this step. Along: the way the handle points. Loose: 1 in a Strike, 0 when it is only carried.
        public void Swing(Vector3 Start, Vector3 Along, float MeterUnits, float FloorHeight, List<BodyCapsule> ListCapsule, float Seconds, float Loose)
        {
            Vector3 StartTravel = Start - ListJoint[0];
            // The steps aren't all as long.
            float Kept = 0f;
            if (PreviousSeconds > 0f)
            {
                Kept = MathF.Exp(-AirDrag * Seconds) * Seconds / PreviousSeconds;
            }

            PreviousSeconds = Seconds;
            float Followed = 1f - MathF.Exp(-MathHelper.Lerp(CarriedDrag, SwingDrag, Loose) * Seconds);
            Vector3 Fall = Vector3.Down * (GravityMeters * PracticeMath.UnitsPerMeter * Seconds * Seconds);
            ListPreviousJoint[0] = ListJoint[0];
            ListJoint[0] = Start;
            for (int J = 1; J < ListJoint.Count; J++)
            {
                Vector3 Travel = (ListJoint[J] - ListPreviousJoint[J]) * Kept;
                Travel += (StartTravel - Travel) * Followed;
                ListPreviousJoint[J] = ListJoint[J];
                ListJoint[J] += Travel + Fall;
            }

            if (Kind != Kinds.Chain)
            {
                Straighten(Along, MeterUnits, Seconds, Loose);
            }

            for (int P = 0; P < PassCount; P++)
            {
                KeepLengths(MeterUnits);
                KeepOut(ListCapsule, FloorHeight + ThicknessMeters * MeterUnits, MathF.Exp(-FloorDrag * Seconds));
            }

            CloseGaps(MeterUnits);
        }

        // A Strike sends this much of it to its target, from the handle on: these joints go toward their places on a line. What starts under the hand, as the chain of a
        // kusarigama, isn't what strikes.
        public void SendAhead(Vector3 Ahead, float MeterUnits, float SentShare, float Seconds)
        {
            if (ModelStart.Y <= 0f)
            {
                return;
            }

            float Share = 1f - MathF.Exp(-CastRate * Seconds);
            Vector3 Place = ListJoint[0];
            for (int J = 1; J <= SentShare * (ListJoint.Count - 1); J++)
            {
                Place += Ahead * (ListLength[J - 1] * MeterUnits);
                ListJoint[J] = Vector3.Lerp(ListJoint[J], Place, Share);
            }
        }

        // Puts the pieces of the model where the joints are.
        public void PoseModel(GltfModel WeaponModel, Matrix WeaponWorld)
        {
            Matrix ToModel = Matrix.Invert(WeaponWorld);
            Vector3 Side = Vector3.UnitX;
            for (int L = 0; L < ListLinkName.Count; L++)
            {
                Vector3 First = Vector3.Transform(WorldAnchor.Render(ListJoint[L]), ToModel);
                Vector3 Along = Vector3.Normalize(Vector3.Transform(WorldAnchor.Render(ListJoint[L + 1]), ToModel) - First);
                // Each piece turns as little as it can from the one before it.
                Side -= Along * Vector3.Dot(Side, Along);
                if (Side.LengthSquared() < .0001f)
                {
                    Side = Vector3.UnitZ - Along * Along.Z;
                }

                Side.Normalize();
                Vector3 Front = Vector3.Cross(Side, Along);
                WeaponModel.Armature.SetLocalMatrix(ListLinkName[L], new Numerics.Matrix4x4(Side.X, Side.Y, Side.Z, 0f, Along.X, Along.Y, Along.Z, 0f, Front.X, Front.Y, Front.Z, 0f,
                    First.X, First.Y, First.Z, 1f));
            }
        }

        // Each joint goes back toward the line of the two before it. A blade made of pieces is straight until a Strike lets it loose.
        private void Straighten(Vector3 Along, float MeterUnits, float Seconds, float Loose)
        {
            float Share = 1f - MathF.Exp(-LashStraightening * Seconds);
            if (Kind == Kinds.Spring)
            {
                Share = MathHelper.Lerp(1f, Share, Loose);
            }

            Vector3 Heading = Along;
            for (int J = 1; J < ListJoint.Count; J++)
            {
                Vector3 Straight = ListJoint[J - 1] + Heading * (ListLength[J - 1] * MeterUnits);
                ListJoint[J] = Vector3.Lerp(ListJoint[J], Straight, Share);
                Vector3 Piece = ListJoint[J] - ListJoint[J - 1];
                if (Piece.LengthSquared() > .0001f)
                {
                    Heading = Vector3.Normalize(Piece);
                }
            }
        }

        private void KeepLengths(float MeterUnits)
        {
            for (int J = 1; J < ListJoint.Count; J++)
            {
                Vector3 Piece = ListJoint[J] - ListJoint[J - 1];
                float Length = Piece.Length();
                if (Length < .0001f)
                {
                    continue;
                }

                Vector3 Missing = Piece * (1f - ListLength[J - 1] * MeterUnits / Length);
                float FirstGive = GetGive(J - 1);
                float SecondGive = GetGive(J);
                ListJoint[J - 1] += Missing * (FirstGive / (FirstGive + SecondGive));
                ListJoint[J] -= Missing * (SecondGive / (FirstGive + SecondGive));
            }
        }

        // A hand that moves fast leaves its first pieces too far apart: each one comes back to the end of the one before it.
        private void CloseGaps(float MeterUnits)
        {
            for (int J = 1; J < ListJoint.Count; J++)
            {
                Vector3 Piece = ListJoint[J] - ListJoint[J - 1];
                float Length = Piece.Length();
                if (Length > .0001f)
                {
                    ListJoint[J] = ListJoint[J - 1] + Piece * (ListLength[J - 1] * MeterUnits / Length);
                }
            }
        }

        // The handle has the first joint, and the piece at the end is the heavy one.
        private float GetGive(int JointIndex)
        {
            if (JointIndex == 0)
            {
                return 0f;
            }

            if (JointIndex >= ListJoint.Count - 2)
            {
                return EndGive;
            }

            return 1f;
        }

        private void KeepOut(List<BodyCapsule> ListCapsule, float LowestHeight, float KeptOnFloor)
        {
            for (int J = 1; J < ListJoint.Count; J++)
            {
                Vector3 Joint = ListJoint[J];
                foreach (BodyCapsule BodyPart in ListCapsule)
                {
                    Joint = BodyPart.PushOut(Joint);
                }

                // What pushes it out gives it no speed: a leg that runs would kick it up.
                ListPreviousJoint[J] += Joint - ListJoint[J];
                if (Joint.Y < LowestHeight)
                {
                    Joint.Y = LowestHeight;
                    // It drags on the ground.
                    Vector3 Slid = Vector3.Lerp(Joint, ListPreviousJoint[J], (1f - KeptOnFloor) / PassCount);
                    Joint = new Vector3(Slid.X, LowestHeight, Slid.Z);
                }

                ListJoint[J] = Joint;
            }
        }

        private static WeaponTail ReadTail(GltfModel WeaponModel, Kinds Kind, string Name)
        {
            Numerics.Vector3 Start = FindNode(WeaponModel, Name + " Link 1").LocalMatrix.Translation;
            WeaponTail NewTail = new WeaponTail(Kind, new Vector3(Start.X, Start.Y, Start.Z));
            Numerics.Vector3 PreviousJoint = Start;
            int Number = 1;
            NodeInstance Link = FindNode(WeaponModel, Name + " Link 1");
            while (Link != null)
            {
                NewTail.ListLinkName.Add(Link.Name);
                Number++;
                Link = FindNode(WeaponModel, Name + " Link " + Number);
                NodeInstance Next = Link;
                if (Next == null)
                {
                    Next = FindNode(WeaponModel, Name + " End");
                }

                NewTail.ListLength.Add(Numerics.Vector3.Distance(PreviousJoint, Next.LocalMatrix.Translation));
                PreviousJoint = Next.LocalMatrix.Translation;
            }

            return NewTail;
        }

        private static bool IsLink(NodeInstance ActiveNode)
        {
            return ActiveNode.Name != null && ActiveNode.Name.Contains(" Link ", StringComparison.Ordinal);
        }

        private static NodeInstance FindNode(GltfModel WeaponModel, string NodeName)
        {
            foreach (NodeInstance ActiveNode in WeaponModel.Armature.LogicalNodes)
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
