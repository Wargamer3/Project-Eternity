using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which placed models give off chimney smoke, and where it leaves them. A roof module names its smoke in the wall catalog, and a loose
    // chimney piece is listed here by its model. The smoke leaves from the model's "Smoke Outlet N" or "SmokeAnchor" nodes, or from the
    // middle of the top of its meshes when it has neither.
    public static class ChimneySmoke
    {
        const string ModelsFolder = "Life Sim/Assets/Models/";
        const string OutletPrefix = "Smoke Outlet ";
        const string AnchorName = "SmokeAnchor";

        static readonly Dictionary<string, string> DicSmokeAnimationByModel;

        static ChimneySmoke()
        {
            // Keyed by the path under the models folder, since generated villages keep the full path of the running game.
            DicSmokeAnimationByModel = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DicSmokeAnimationByModel.Add("House Parts/Chimney.glb", "Hearthvale Chimney Smoke");
            DicSmokeAnimationByModel.Add("Imported/Medieval Tavern/Modular Parts/Chimney.glb", "Hearthvale Chimney Smoke");
        }

        // The smoke animations of the loose chimneys, which the roof modules share.
        public static IEnumerable<string> GetSmokeAnimations()
        {
            return DicSmokeAnimationByModel.Values;
        }

        // The smoke animation the model gives off, or null when it does not smoke.
        public static string GetSmokeAnimation(string Model)
        {
            if (string.IsNullOrEmpty(Model))
            {
                return null;
            }

            SurfaceItem Card = WallCatalog.FittedModel(Model);
            if (Card != null && !string.IsNullOrEmpty(Card.SmokeAnimation))
            {
                return Card.SmokeAnimation;
            }

            string ModelUnderFolder = Model.Replace('\\', '/');
            int FolderStart = ModelUnderFolder.IndexOf(ModelsFolder, StringComparison.OrdinalIgnoreCase);
            if (FolderStart >= 0)
            {
                ModelUnderFolder = ModelUnderFolder.Substring(FolderStart + ModelsFolder.Length);
            }

            string SmokeAnimation;
            if (DicSmokeAnimationByModel.TryGetValue(ModelUnderFolder, out SmokeAnimation))
            {
                return SmokeAnimation;
            }

            return null;
        }

        // The outlets in the model's own frame, in metres, each with its place, heading and authored scale.
        public static Matrix[] GetOutlets(string FilePath)
        {
            if (!File.Exists(FilePath))
            {
                return Array.Empty<Matrix>();
            }

            ModelRoot Model = ModelShapeReader.Read(FilePath);
            List<Matrix> ListOutlets = new List<Matrix>();
            foreach (Node Outlet in Node.Flatten(Model.DefaultScene))
            {
                if (Outlet.Name != null && (Outlet.Name.StartsWith(OutletPrefix, StringComparison.Ordinal) || Outlet.Name == AnchorName))
                {
                    ListOutlets.Add(GetMatrix(Outlet.WorldMatrix));
                }
            }

            if (ListOutlets.Count > 0)
            {
                return ListOutlets.ToArray();
            }

            // Without an authored outlet, the smoke rises from the middle of the top of the model.
            bool HasMesh = false;
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (Node Shape in Node.Flatten(Model.DefaultScene))
            {
                if (Shape.Mesh == null)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 World = Shape.WorldMatrix;
                foreach (MeshPrimitive Primitive in Shape.Mesh.Primitives)
                {
                    Accessor Positions = Primitive.GetVertexAccessor("POSITION");
                    if (Positions == null)
                    {
                        continue;
                    }

                    foreach (System.Numerics.Vector3 Vertex in Positions.AsVector3Array())
                    {
                        System.Numerics.Vector3 Point = System.Numerics.Vector3.Transform(Vertex, World);
                        Vector3 ModelPoint = new Vector3(Point.X, Point.Y, Point.Z);
                        Lowest = Vector3.Min(Lowest, ModelPoint);
                        Highest = Vector3.Max(Highest, ModelPoint);
                        HasMesh = true;
                    }
                }
            }

            if (HasMesh)
            {
                ListOutlets.Add(Matrix.CreateTranslation((Lowest.X + Highest.X) * .5f, Highest.Y, (Lowest.Z + Highest.Z) * .5f));
            }

            return ListOutlets.ToArray();
        }

        // Where one plume is drawn: at the outlet on the piece as it is drawn, turned with the outlet and the piece. The smoke animations
        // are authored in metres around the outlet, so the plume keeps that size in world units, times the outlet's own scale. The piece's
        // fit to its box moves the outlet but does not resize the plume, so a resized or stretched roof does not stretch its smoke.
        public static Matrix GetPlumeWorld(Matrix Outlet, Matrix Piece)
        {
            Vector3 OutletScale;
            Quaternion OutletTurn;
            Vector3 OutletPlace;
            Outlet.Decompose(out OutletScale, out OutletTurn, out OutletPlace);

            Vector3 PieceScale;
            Quaternion PieceTurn;
            Vector3 PiecePlace;
            Piece.Decompose(out PieceScale, out PieceTurn, out PiecePlace);

            Vector3 Mouth = Vector3.Transform(OutletPlace, Piece);
            return Matrix.CreateScale(OutletScale * PracticeMath.UnitsPerMeter) * Matrix.CreateFromQuaternion(OutletTurn) * Matrix.CreateFromQuaternion(PieceTurn) * Matrix.CreateTranslation(Mouth);
        }

        static Matrix GetMatrix(System.Numerics.Matrix4x4 Source)
        {
            return new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24,
                Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
        }
    }
}
