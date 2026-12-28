using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // The meshes of a kitbashed tree at each detail level, and the trunk's bark points its collider is built from. The first level
    // is also kept piece by piece, with the limb each piece hangs from, for the card level's bake.
    public sealed class TreeAssembly
    {
        public readonly List<TreeMaterialMesh>[] ArrayLevelMeshes;
        public readonly List<Vector3> ListTrunkPoints;
        public readonly List<TreeBakePiece> ListBakePieces;
        // How many limbs were placed, which numbers the next one.
        public int PlacedLimbs;

        public TreeAssembly(int LevelCount)
        {
            ArrayLevelMeshes = new List<TreeMaterialMesh>[LevelCount];
            for (int L = 0; L < LevelCount; L++)
            {
                ArrayLevelMeshes[L] = new List<TreeMaterialMesh>();
            }
            ListTrunkPoints = new List<Vector3>();
            ListBakePieces = new List<TreeBakePiece>();
        }

        public TreeMaterialMesh GetMesh(int Level, string MaterialName)
        {
            foreach (TreeMaterialMesh LevelMesh in ArrayLevelMeshes[Level])
            {
                if (LevelMesh.MaterialName == MaterialName)
                {
                    return LevelMesh;
                }
            }

            TreeMaterialMesh NewMesh = new TreeMaterialMesh(MaterialName);
            ArrayLevelMeshes[Level].Add(NewMesh);
            return NewMesh;
        }

        // Puts the ground the tree stands on at the origin, with its roots under it, and scales every level so the first one is TargetHeight tall, with the wind's distances.
        public void Normalize(float TargetHeight, float GroundY)
        {
            float Lowest = float.MaxValue;
            float Highest = float.MinValue;
            foreach (TreeMaterialMesh LevelMesh in ArrayLevelMeshes[0])
            {
                foreach (Vector3 Position in LevelMesh.ListPositions)
                {
                    Lowest = Math.Min(Lowest, Position.Y);
                    Highest = Math.Max(Highest, Position.Y);
                }
            }

            float Scale = TargetHeight / Math.Max(Highest - Lowest, 0.0001f);
            Vector3 Shift = new Vector3(0f, -GroundY, 0f);
            foreach (List<TreeMaterialMesh> ListMeshes in ArrayLevelMeshes)
            {
                foreach (TreeMaterialMesh LevelMesh in ListMeshes)
                {
                    for (int V = 0; V < LevelMesh.ListPositions.Count; V++)
                    {
                        LevelMesh.ListPositions[V] = (LevelMesh.ListPositions[V] + Shift) * Scale;
                        Vector4 Wind = LevelMesh.ListWind[V];
                        LevelMesh.ListWind[V] = new Vector4(Wind.X * Scale, Wind.Y, Wind.Z * Scale, Wind.W);
                    }
                }
            }
            for (int P = 0; P < ListTrunkPoints.Count; P++)
            {
                ListTrunkPoints[P] = (ListTrunkPoints[P] + Shift) * Scale;
            }
            foreach (TreeBakePiece BakePiece in ListBakePieces)
            {
                BakePiece.Normalize(Shift, Scale);
            }
        }
    }
}
