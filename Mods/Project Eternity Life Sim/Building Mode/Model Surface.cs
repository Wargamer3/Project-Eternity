using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triangles a model draws, in a tree of boxes, so a line of sight learns quickly whether one of them stands in its way.
    public class ModelSurface
    {
        private const int LeafSize = 8;

        private readonly List<SurfaceTriangle> ListTriangle;
        private readonly List<SurfaceBranch> ListBranch;

        public ModelSurface(ModelRoot Root)
        {
            ListTriangle = new List<SurfaceTriangle>();
            ListBranch = new List<SurfaceBranch>();
            foreach (Node MeshNode in Node.Flatten(Root.DefaultScene))
            {
                if (MeshNode.Mesh != null)
                {
                    foreach (MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
                    {
                        AddTriangles(Primitive, MeshNode.WorldMatrix);
                    }
                }
            }

            if (ListTriangle.Count > 0)
            {
                AddBranch(0, ListTriangle.Count);
            }
        }

        // Whether something drawn hides what lies on this line, from From to From + Way * Reach. A triangle seen from behind is not drawn, unless its material has two sides.
        public bool Hides(Vector3 From, Vector3 Way, float Reach)
        {
            if (ListBranch.Count == 0)
            {
                return false;
            }

            return BranchHides(0, From, Way, Reach);
        }

        private bool BranchHides(int Index, Vector3 From, Vector3 Way, float Reach)
        {
            SurfaceBranch Branch = ListBranch[Index];
            if (!Branch.IsCrossed(From, Way, Reach))
            {
                return false;
            }

            if (Branch.FirstChild >= 0)
            {
                return BranchHides(Branch.FirstChild, From, Way, Reach) || BranchHides(Branch.SecondChild, From, Way, Reach);
            }

            for (int T = Branch.FirstTriangle; T < Branch.FirstTriangle + Branch.TriangleCount; T++)
            {
                if (ListTriangle[T].Hides(From, Way, Reach))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddTriangles(MeshPrimitive Primitive, System.Numerics.Matrix4x4 Pose)
        {
            Accessor Positions = Primitive.GetVertexAccessor("POSITION");
            if (Positions == null || Primitive.IndexAccessor == null || Primitive.DrawPrimitiveType != PrimitiveType.TRIANGLES)
            {
                return;
            }

            // The game also draws both sides of what lets light through.
            bool HasTwoSides = Primitive.Material != null && (Primitive.Material.DoubleSided || Primitive.Material.Alpha != AlphaMode.OPAQUE);
            IList<System.Numerics.Vector3> ListPosition = Positions.AsVector3Array();
            IList<uint> ListIndex = Primitive.IndexAccessor.AsIndicesArray();
            for (int I = 0; I + 2 < ListIndex.Count; I += 3)
            {
                Vector3 First = GetPoint(ListPosition, ListIndex[I], Pose);
                Vector3 Second = GetPoint(ListPosition, ListIndex[I + 1], Pose);
                Vector3 Third = GetPoint(ListPosition, ListIndex[I + 2], Pose);
                ListTriangle.Add(new SurfaceTriangle(First, Second, Third, HasTwoSides));
            }
        }

        private static Vector3 GetPoint(IList<System.Numerics.Vector3> ListPosition, uint Index, System.Numerics.Matrix4x4 Pose)
        {
            System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(ListPosition[Convert.ToInt32(Index)], Pose);
            return new Vector3(Placed.X, Placed.Y, Placed.Z);
        }

        // Adds the branch of these triangles and the ones under it, and returns its index.
        private int AddBranch(int FirstTriangle, int TriangleCount)
        {
            Vector3 Low = new Vector3(float.MaxValue);
            Vector3 High = new Vector3(float.MinValue);
            for (int T = FirstTriangle; T < FirstTriangle + TriangleCount; T++)
            {
                ListTriangle[T].Widen(ref Low, ref High);
            }

            int Index = ListBranch.Count;
            SurfaceBranch Branch = new SurfaceBranch(Low, High, FirstTriangle, TriangleCount);
            ListBranch.Add(Branch);
            if (TriangleCount > LeafSize)
            {
                int FirstCount = Split(FirstTriangle, TriangleCount, Low, High);
                Branch.FirstChild = AddBranch(FirstTriangle, FirstCount);
                Branch.SecondChild = AddBranch(FirstTriangle + FirstCount, TriangleCount - FirstCount);
            }

            return Index;
        }

        // Puts the triangles of one half of the box before those of the other half, and returns how many the first half has.
        private int Split(int FirstTriangle, int TriangleCount, Vector3 Low, Vector3 High)
        {
            Vector3 Axis = GetLongestSide(High - Low);
            float Border = Vector3.Dot((Low + High) * 0.5f, Axis);
            int FirstCount = 0;
            for (int T = FirstTriangle; T < FirstTriangle + TriangleCount; T++)
            {
                if (Vector3.Dot(ListTriangle[T].Middle, Axis) < Border)
                {
                    SurfaceTriangle Moved = ListTriangle[T];
                    ListTriangle[T] = ListTriangle[FirstTriangle + FirstCount];
                    ListTriangle[FirstTriangle + FirstCount] = Moved;
                    FirstCount++;
                }
            }

            // Triangles that share their middle cannot be told apart.
            if (FirstCount == 0 || FirstCount == TriangleCount)
            {
                return TriangleCount / 2;
            }

            return FirstCount;
        }

        private static Vector3 GetLongestSide(Vector3 BoxSize)
        {
            if (BoxSize.X >= BoxSize.Y && BoxSize.X >= BoxSize.Z)
            {
                return Vector3.UnitX;
            }

            if (BoxSize.Y >= BoxSize.Z)
            {
                return Vector3.UnitY;
            }

            return Vector3.UnitZ;
        }
    }
}
