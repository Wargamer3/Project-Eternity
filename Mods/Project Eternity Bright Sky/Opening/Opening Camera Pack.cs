using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;
using SharpGLTF.Animations;
using SharpGLTF.Validation;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A camera pack of opdat/scene, read for its frames' motion alone: nothing of it is drawn, and one of them (0125cp) has no mesh at all.
    /// </summary>
    public class OpeningCameraPack
    {
        private readonly Animation Motion;
        private readonly ICurveSampler<float> FieldOfViewCurve;
        private readonly Dictionary<string, Node> DicNodeByName;

        public OpeningCameraPack(string PackPath)
        {
            ModelRoot Root = ModelRoot.Load(PackPath, new ReadSettings { Validation = ValidationMode.Skip });
            DicNodeByName = new Dictionary<string, Node>();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Name == null)
                {
                    continue;
                }

                string FrameName = DungeonCollisionMesh.GetBaseName(ActiveNode.Name);
                if (!DicNodeByName.ContainsKey(FrameName))
                {
                    DicNodeByName.Add(FrameName, ActiveNode);
                }
            }

            Motion = null;
            FieldOfViewCurve = null;
            if (Root.LogicalAnimations.Count > 0)
            {
                Motion = Root.LogicalAnimations[0];
                FieldOfViewCurve = CharacterModel.GetFieldOfViewCurve(Motion);
            }
        }

        /// <summary>
        /// Where a frame is at a time of the motion; false for a name the pack lacks.
        /// </summary>
        public bool GetFrame(string FrameName, float Seconds, out Matrix FrameWorld)
        {
            FrameWorld = Matrix.Identity;
            Node FrameNode;
            if (!DicNodeByName.TryGetValue(FrameName, out FrameNode))
            {
                return false;
            }

            System.Numerics.Matrix4x4 World = System.Numerics.Matrix4x4.Identity;
            while (FrameNode != null)
            {
                System.Numerics.Matrix4x4 Local = FrameNode.LocalMatrix;
                if (Motion != null)
                {
                    AffineTransform Transform = FrameNode.GetLocalTransform(Motion, Seconds);
                    Local = Transform.Matrix;
                }

                World = World * Local;
                FrameNode = FrameNode.VisualParent;
            }

            FrameWorld = new Matrix(World.M11, World.M12, World.M13, World.M14, World.M21, World.M22, World.M23, World.M24,
                World.M31, World.M32, World.M33, World.M34, World.M41, World.M42, World.M43, World.M44);
            return true;
        }

        /// <summary>
        /// The vertical field of view keyed at a time, in radians, or CharacterModel.NoFieldOfView.
        /// </summary>
        public float GetFieldOfView(float Seconds)
        {
            if (FieldOfViewCurve == null)
            {
                return CharacterModel.NoFieldOfView;
            }

            return FieldOfViewCurve.GetPoint(Seconds);
        }
    }
}
