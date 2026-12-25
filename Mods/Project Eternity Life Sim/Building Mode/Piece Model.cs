using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;
using SharpGLTF.Validation;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A building model that carries its own shape. The boxes of its "Collision" scene and the triangles of its "Solid Surface" scene stop people,
    /// and they walk on the triangles of its "Walk Surface" scene.
    /// </summary>
    public static class PieceModel
    {
        // Lets buildings use every model of the folder and of the folders in it, with its real size and shape.
        public static void AddFolder(string Folder)
        {
            foreach (string FilePath in Directory.GetFiles(Folder, "*.glb", SearchOption.AllDirectories))
            {
                // Buildings write the path of their model with these separators.
                string ModelPath = FilePath.Replace('\\', '/');
                if (WallCatalog.FittedModel(ModelPath) == null)
                {
                    WallCatalog.AddFittedModel(ModelPath, ReadSurface(ModelPath));
                }
            }
        }

        private static SurfaceItem ReadSurface(string ModelPath)
        {
            // The game checks the whole model when it loads it to draw it.
            ReadSettings ShapeOnly = new ReadSettings();
            ShapeOnly.Validation = ValidationMode.Skip;
            ModelRoot Root = ModelRoot.Load(ModelPath, ShapeOnly);
            BoundingBox Bounds = ReadBounds(Root);
            List<float> ListYaw = new List<float>();
            BoundingBox[] ArrayBox = WallCatalog.ReadCollisionBounds(Root, "Collision", ListYaw);
            PieceTriangle[] ArrayWalk = WallCatalog.ReadTriangleScene(Root, "Walk Surface");
            PieceTriangle[] ArraySolid = WallCatalog.ReadTriangleScene(Root, "Solid Surface");
            SurfaceItem Surface = new SurfaceItem();
            Surface.ModelSize = Bounds.Max - Bounds.Min;
            if (ArrayBox.Length > 0)
            {
                Surface.CollisionBounds = ArrayBox;
                Surface.ArrayCollisionYaw = ListYaw.ToArray();
            }
            if (ArrayWalk.Length > 0)
            {
                Surface.WalkMesh = ArrayWalk;
            }
            if (ArraySolid.Length > 0)
            {
                Surface.SolidMesh = ArraySolid;
            }

            return Surface;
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
