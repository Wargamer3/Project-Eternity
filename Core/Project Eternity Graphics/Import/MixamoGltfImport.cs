using System;
using System.Collections.Generic;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics.Importing
{
    /// <summary>Opt-in preparation for Mixamo FBX motions and exported Z-up character rigs.</summary>
    public static class MixamoGltfImport
    {
        public static GltfModelImportOptions CreateOptions(IReadOnlyList<string> ClipPaths = null, Action<int, int, string> Progress = null)
        {
            string[] ArrayClips = Array.Empty<string>();
            if (ClipPaths != null)
            {
                ArrayClips = new string[ClipPaths.Count];
                for (int C = 0; C < ClipPaths.Count; C++)
                {
                    ArrayClips[C] = ClipPaths[C];
                }
            }
            return new GltfModelImportOptions { PrepareModel = Root => {
                MixamoClips.Add(Root, ArrayClips, Progress);
                StandUpright(Root);
            } };
        }

        static void StandUpright(ModelRoot Root)
        {
            Node Hips = MixamoBone(Root, "Hips");
            Node Head = MixamoBone(Root, "Head");
            if (Head == null)
            {
                Head = MixamoBone(Root, "Spine2");
            }
            if (Head == null)
            {
                Head = MixamoBone(Root, "Spine");
            }
            if (Hips == null || Head == null)
            {
                return;
            }

            System.Numerics.Vector3 Up = Head.WorldMatrix.Translation - Hips.WorldMatrix.Translation;
            if (Up.LengthSquared() < 0.0001f)
            {
                return;
            }

            Up = System.Numerics.Vector3.Normalize(Up);
            if (Math.Abs(Up.Y) >= 0.75f || Math.Abs(Up.Z) < Math.Abs(Up.X) || Math.Abs(Up.Z) < 0.5f)
            {
                return;
            }

            Node Armature = Hips.VisualRoot;
            float Turn;
            if (Up.Z > 0f)
            {
                Turn = -MathF.PI / 2f;
            }
            else
            {
                Turn = MathF.PI / 2f;
            }
            Armature.LocalMatrix = System.Numerics.Matrix4x4.CreateRotationX(Turn) * Armature.LocalMatrix;
        }

        static Node MixamoBone(ModelRoot Root, string Bone)
        {
            foreach (Node Node in Root.LogicalNodes)
            {
                string Name = Node.Name;
                if (Name == Bone || (Name != null && Name.EndsWith(":" + Bone, StringComparison.Ordinal)))
                {
                    return Node;
                }
            }

            return null;
        }

    }
}
