using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The model of a rod, bent along the weights of the line's simulation (the end of RodStep): its joints sao to sao7 and the ring at its tip,
    /// ito, where the line starts.
    /// </summary>
    public class DarkCloud2RodModel
    {
        private const float CurveEnd = 0.99f;

        private static readonly string[] ArrayJointName = { "sao", "sao2", "sao3", "sao4", "sao5", "sao6", "sao7", "ito" };
        private static readonly string[] ArrayParentName = { "", "chn65", "chn66", "chn67", "chn68", "chn69", "chn70", "sao7" };

        public readonly CharacterModel Model;

        /// <summary>
        /// Where the joints are in the model at rest, their parents from the joint before, and how far along the rod they are.
        /// </summary>
        private readonly Matrix[] ArrayRest;
        private readonly Matrix[] ArrayRestLocal;
        private readonly Matrix[] ArrayParentLink;
        private readonly float[] ArrayShare;

        public DarkCloud2RodModel(CharacterModel Model)
        {
            this.Model = Model;
            int JointCount = ArrayJointName.Length;
            ArrayRest = new Matrix[JointCount];
            ArrayRestLocal = new Matrix[JointCount];
            ArrayParentLink = new Matrix[JointCount];
            ArrayShare = new float[JointCount];
            for (int J = 0; J < JointCount; ++J)
            {
                ArrayRest[J] = Model.GetNodeMatrix(ArrayJointName[J]);
                ArrayShare[J] = Vector3.Distance(ArrayRest[J].Translation, ArrayRest[0].Translation);
                if (J > 0)
                {
                    Matrix ParentRest = Model.GetNodeMatrix(ArrayParentName[J]);
                    ArrayRestLocal[J] = ArrayRest[J] * Matrix.Invert(ParentRest);
                    ArrayParentLink[J] = ParentRest * Matrix.Invert(ArrayRest[J - 1]);
                }
            }

            for (int J = 0; J < JointCount; ++J)
            {
                ArrayShare[J] = CurveEnd * ArrayShare[J] / ArrayShare[JointCount - 1];
            }
        }

        /// <summary>
        /// Where the first joint, the second one and the tip of the straight rod stand for a hand.
        /// </summary>
        public Vector3 GetStart(Matrix HandWorld)
        {
            return Vector3.Transform(ArrayRest[0].Translation, HandWorld);
        }

        public Vector3 GetSecond(Matrix HandWorld)
        {
            return Vector3.Transform(ArrayRest[1].Translation, HandWorld);
        }

        public Vector3 GetTip(Matrix HandWorld)
        {
            return Vector3.Transform(ArrayRest[ArrayRest.Length - 1].Translation, HandWorld);
        }

        /// <summary>
        /// The turn that brings a direction onto another by the shortest way.
        /// </summary>
        private static Matrix GetTurn(Vector3 From, Vector3 To)
        {
            Vector3 Axis = Vector3.Cross(From, To);
            float Sine = Axis.Length();
            if (Sine < 0.00001f)
            {
                return Matrix.Identity;
            }

            return Matrix.CreateFromAxisAngle(Axis / Sine, (float)Math.Atan2(Sine, Vector3.Dot(From, To)));
        }

        /// <summary>
        /// Bends the rod held at HandWorld along the line's weights.
        /// </summary>
        public void Bend(Matrix HandWorld, DarkCloud2FishingLine Line)
        {
            Matrix JointWorld = ArrayRest[0] * HandWorld;
            for (int J = 1; J < ArrayJointName.Length; ++J)
            {
                Matrix ParentWorld = ArrayParentLink[J] * JointWorld;
                Matrix RestWorld = ArrayRest[J] * HandWorld;
                Vector3 Start = Line.GetRodCurve(ArrayShare[J - 1]);
                Vector3 Direction = Line.GetRodCurve(ArrayShare[J]) - Start;
                JointWorld = RestWorld;
                JointWorld.Translation = Vector3.Zero;
                JointWorld *= GetTurn(Vector3.Normalize(RestWorld.Right), Vector3.Normalize(Direction));
                if (J == 1)
                {
                    JointWorld.Translation = RestWorld.Translation;
                }
                else
                {
                    JointWorld.Translation = Start;
                }

                Matrix Local = JointWorld * Matrix.Invert(ParentWorld);
                Model.SetNodeTransform(ArrayJointName[J], Local * Matrix.Invert(ArrayRestLocal[J]));
            }

            Model.ApplyNodeTransforms();
        }
    }
}
