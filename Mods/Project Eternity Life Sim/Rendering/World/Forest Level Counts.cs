using System;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The index count of each clustered part's four levels for one kind of forest pass: the full mesh, two lighter levels and the far
    // level. The forest pass writes them into its draw arguments beside the instance counts its cull finds.
    public sealed class ForestLevelCounts
    {
        public const int LevelCount = 4;
        public readonly Effect PassEffect;
        public readonly bool Depth;
        public readonly bool Leaves;
        // The Low tree setting's leaf pass, whose leaves draw their merged facing levels.
        public readonly bool Facing;
        // The mesh parts' draws, followed by the impostor's when DrawsImpostor is set.
        public readonly int Parts;
        public readonly int MeshParts;
        // The model's whole-tree impostor replaces every part at the far level of this color pass.
        public readonly bool ImpostorReady;
        // This pass draws the impostor, as one more part whose near levels are empty.
        public readonly bool DrawsImpostor;
        // Parts * LevelCount counts.
        public readonly uint[] ArrayIndexCounts;

        public ForestLevelCounts(Effect PassEffect, bool Depth, bool Leaves, bool Facing, uint[] ArrayIndexCounts, bool ImpostorReady, bool DrawsImpostor)
        {
            this.PassEffect = PassEffect;
            this.Depth = Depth;
            this.Leaves = Leaves;
            this.Facing = Facing;
            this.ImpostorReady = ImpostorReady;
            this.DrawsImpostor = DrawsImpostor;
            this.ArrayIndexCounts = ArrayIndexCounts;
            Parts = ArrayIndexCounts.Length / LevelCount;
            MeshParts = Parts;
            if (DrawsImpostor)
            {
                MeshParts = Parts - 1;
            }
        }
    }
}
