using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the forest needs to know of a tree model before it is drawn: its height, its trunk, and whether it has the leaves of a broad tree.
    internal sealed class TreeModelShape
    {
        internal readonly float Height;
        internal readonly bool HasBroadLeaves;
        // Null for a tree people walk through.
        internal readonly TreeTrunkCollider Trunk;

        internal TreeModelShape(string ModelPath)
        {
            ModelRoot TreeAsset = ModelShapeReader.ReadWithMaterials(ModelPath);
            foreach (Material TreeMaterial in TreeAsset.LogicalMaterials)
            {
                if (TreeMaterial.DoubleSided && TreeMaterial.Alpha == AlphaMode.BLEND)
                {
                    HasBroadLeaves = true;
                }
            }

            Height = MeasureHeight(TreeAsset);
            Trunk = TreeTrunkCollider.Load(TreeAsset);
        }

        // Reads several trees at once. They come back in the order of their paths.
        internal static TreeModelShape[] ReadAll(List<string> ListModelPath)
        {
            Task<TreeModelShape>[] ArrayReading = new Task<TreeModelShape>[ListModelPath.Count];
            for (int T = 0; T < ArrayReading.Length; T++)
            {
                string ModelPath = ListModelPath[T];
                ArrayReading[T] = Task.Run(() => new TreeModelShape(ModelPath));
            }

            TreeModelShape[] ArrayShape = new TreeModelShape[ArrayReading.Length];
            for (int T = 0; T < ArrayReading.Length; T++)
            {
                ArrayShape[T] = ArrayReading[T].GetAwaiter().GetResult();
            }

            return ArrayShape;
        }

        // The height of the model's default scene, from its lowest to its highest point.
        internal static float MeasureHeight(ModelRoot TreeAsset)
        {
            float Lowest = float.MaxValue;
            float Highest = float.MinValue;
            foreach (Node SceneNode in Node.Flatten(TreeAsset.DefaultScene))
            {
                if (SceneNode.Mesh == null)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 World = SceneNode.WorldMatrix;
                foreach (MeshPrimitive ScenePrimitive in SceneNode.Mesh.Primitives)
                {
                    Accessor Positions = ScenePrimitive.GetVertexAccessor("POSITION");
                    if (Positions == null)
                    {
                        continue;
                    }

                    foreach (System.Numerics.Vector3 Position in Positions.AsVector3Array())
                    {
                        float Y = System.Numerics.Vector3.Transform(Position, World).Y;
                        Lowest = Math.Min(Lowest, Y);
                        Highest = Math.Max(Highest, Y);
                    }
                }
            }

            return Highest - Lowest;
        }
    }
}
