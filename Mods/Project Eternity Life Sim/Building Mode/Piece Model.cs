using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A building model that carries its own shape. The boxes of its "Collision" scene and the triangles of its "Solid Surface" scene stop people,
    /// and they walk on the triangles of its "Walk Surface" scene.
    /// </summary>
    public static class PieceModel
    {
        // Lets buildings use every model of the folder and of the folders in it, with its real size and shape. The shapes are read several at once.
        public static void AddFolder(string Folder)
        {
            if (!Directory.Exists(Folder))
            {
                return;
            }

            List<string> ListModelPath = new List<string>();
            List<Task<SurfaceItem>> ListReading = new List<Task<SurfaceItem>>();
            foreach (string FilePath in Directory.GetFiles(Folder, "*.glb", SearchOption.AllDirectories))
            {
                // Buildings write the path of their model with these separators.
                string ModelPath = FilePath.Replace('\\', '/');
                if (WallCatalog.FittedModel(ModelPath) == null)
                {
                    ListModelPath.Add(ModelPath);
                    ListReading.Add(Task.Run(() => ReadSurface(ModelPath)));
                }
            }

            for (int M = 0; M < ListModelPath.Count; M++)
            {
                WallCatalog.AddFittedModel(ListModelPath[M], ListReading[M].GetAwaiter().GetResult());
            }
        }

        // Lets buildings use a model just written.
        internal static void AddFile(string ModelPath)
        {
            if (WallCatalog.FittedModel(ModelPath) == null)
            {
                WallCatalog.AddFittedModel(ModelPath, ReadSurface(ModelPath));
            }
        }

        private static SurfaceItem ReadSurface(string ModelPath)
        {
            ModelRoot Root = ModelShapeReader.ReadWithMaterials(ModelPath);
            BoundingBox Bounds = ReadBounds(Root);
            List<float> ListYaw = new List<float>();
            BoundingBox[] ArrayBox = WallCatalog.ReadCollisionBounds(Root, "Collision", ListYaw);
            PieceTriangle[] ArrayWalk = WallCatalog.ReadTriangleScene(Root, "Walk Surface");
            PieceTriangle[] ArraySolid = WallCatalog.ReadTriangleScene(Root, "Solid Surface");
            SurfaceItem Surface = new SurfaceItem();
            Surface.ModelSize = Bounds.Max - Bounds.Min;
            Surface.ModelStart = Bounds.Min;
            Surface.HasGlazing = IsGlass(Root);
            if (ArrayBox.Length > 0)
            {
                Surface.CollisionBounds = ArrayBox;
                Surface.ArrayCollisionYaw = ListYaw.ToArray();
                // A wall of the model is solid by these boxes, not by the box around it, which also holds its sills and shutters.
                Surface.Use = SurfaceUse.WallSection;
            }
            if (ArrayWalk.Length > 0)
            {
                Surface.WalkMesh = ArrayWalk;
            }
            if (ArraySolid.Length > 0)
            {
                Surface.SolidMesh = ArraySolid;
            }

            Surface.IsVeil = Surface.HasGlazing && ArrayBox.Length == 0 && ArrayWalk.Length == 0 && ArraySolid.Length == 0;
            return Surface;
        }

        // Whether the model draws nothing but clear materials, as the panes of a wall do.
        private static bool IsGlass(ModelRoot Root)
        {
            foreach (Node MeshNode in Node.Flatten(Root.DefaultScene))
            {
                if (MeshNode.Mesh == null)
                {
                    continue;
                }

                foreach (MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
                {
                    if (Primitive.Material == null || Primitive.Material.Alpha != AlphaMode.BLEND)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // The size of what the model draws, in its own meters.
        private static BoundingBox ReadBounds(ModelRoot Root)
        {
            List<Vector3> ListCorner = new List<Vector3>();
            foreach (Node MeshNode in Node.Flatten(Root.DefaultScene))
            {
                if (MeshNode.Mesh == null)
                {
                    continue;
                }

                foreach (MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
                {
                    foreach (System.Numerics.Vector3 Corner in Primitive.GetVertexAccessor("POSITION").AsVector3Array())
                    {
                        System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(Corner, MeshNode.WorldMatrix);
                        ListCorner.Add(new Vector3(Placed.X, Placed.Y, Placed.Z));
                    }
                }
            }

            return BoundingBox.CreateFromPoints(ListCorner);
        }
    }
}
