using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wind each forest vertex carries for Foliage.fx's three levels, as TreeWind describes it. A generated tree brings its own. The
    // other trees get theirs from their shape: a vertex's limb distance is how far it reaches beyond the trunk, and its limb phase turns
    // with its side of the trunk and its height, so nearby bark and leaves swing together without tearing apart. Each leaf card gets
    // its rim distances and a phase from its center.
    public sealed class ForestWind
    {
        // The wind values, in their own vertex stream beside the part's vertices.
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 6));
        // How far up the tree the trunk is measured, as a share of its height.
        private const float FootShare = 0.1f;
        // How many turns the limb phase makes from the foot to the top, on top of its one turn around the trunk.
        private const float PhaseTurnsUp = 1.3f;

        // The trunk's center and radius at its foot, and the tree's lowest point and height, in the tree's space.
        public readonly Vector2 TrunkAxis;
        public readonly float TrunkRadius;
        public readonly float Bottom;
        public readonly float Height;

        // Measures the trunk from the bark near the tree's foot. A tree without bark turns around the center of all its points.
        public ForestWind(List<Vector3> ListBarkPositions, List<Vector3> ListTreePositions)
        {
            float Top = float.MinValue;
            Bottom = float.MaxValue;
            Vector2 Least = new Vector2(float.MaxValue);
            Vector2 Most = new Vector2(float.MinValue);
            foreach (Vector3 TreePosition in ListTreePositions)
            {
                Bottom = Math.Min(Bottom, TreePosition.Y);
                Top = Math.Max(Top, TreePosition.Y);
                Least = Vector2.Min(Least, new Vector2(TreePosition.X, TreePosition.Z));
                Most = Vector2.Max(Most, new Vector2(TreePosition.X, TreePosition.Z));
            }

            Height = Math.Max(Top - Bottom, 0.0001f);
            TrunkAxis = (Least + Most) * 0.5f;
            List<Vector2> ListFootPoints = new List<Vector2>();
            foreach (Vector3 BarkPosition in ListBarkPositions)
            {
                if (BarkPosition.Y <= Bottom + Height * FootShare)
                {
                    ListFootPoints.Add(new Vector2(BarkPosition.X, BarkPosition.Z));
                }
            }

            if (ListFootPoints.Count == 0)
            {
                return;
            }

            Vector2 Sum = Vector2.Zero;
            foreach (Vector2 FootPoint in ListFootPoints)
            {
                Sum += FootPoint;
            }

            TrunkAxis = Sum / ListFootPoints.Count;
            float RadiusSum = 0f;
            foreach (Vector2 FootPoint in ListFootPoints)
            {
                RadiusSum += Vector2.Distance(FootPoint, TrunkAxis);
            }

            TrunkRadius = RadiusSum / ListFootPoints.Count;
        }

        // The wind of one part, from its vertices in the tree's space. MeshScale is how many tree units one unit of the part's mesh
        // covers, as the shader turns the distances into world units through the part's whole transform.
        public Vector4[] GetWind(Vector3[] ArrayTreePositions, int[] ArrayIndices, bool IsLeaf, float MeshScale)
        {
            Vector4[] ArrayWind = new Vector4[ArrayTreePositions.Length];
            for (int V = 0; V < ArrayTreePositions.Length; V++)
            {
                Vector3 TreePosition = ArrayTreePositions[V];
                Vector2 Outward = new Vector2(TreePosition.X, TreePosition.Z) - TrunkAxis;
                float Reach = Math.Max(0f, Outward.Length() - TrunkRadius);
                float Phase = MathF.Atan2(Outward.Y, Outward.X) / MathHelper.TwoPi + (TreePosition.Y - Bottom) / Height * PhaseTurnsUp;
                Phase -= MathF.Floor(Phase);
                ArrayWind[V] = new Vector4(Reach / MeshScale, Phase, 0f, 0f);
            }

            if (IsLeaf)
            {
                ForestLod.SetCardWind(ArrayTreePositions, ArrayIndices, ArrayWind, MeshScale);
            }

            return ArrayWind;
        }

        // The wind of a part whose leaves PrepareLeafGeometry mirrored: the back faces follow their front faces.
        public static Vector4[] GetMirroredWind(Vector4[] ArrayFrontWind)
        {
            Vector4[] ArrayBothWind = new Vector4[ArrayFrontWind.Length * 2];
            Array.Copy(ArrayFrontWind, ArrayBothWind, ArrayFrontWind.Length);
            Array.Copy(ArrayFrontWind, 0, ArrayBothWind, ArrayFrontWind.Length, ArrayFrontWind.Length);
            return ArrayBothWind;
        }
    }
}
