using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A part of a wall that goes into one model, with the stones fallen at its foot.
    internal sealed class CliffPiece
    {
        // How often a column has a stone, and how much of the wall must stand there.
        private const float StoneShare = 0.2f;
        private const float LeastPresence = 0.2f;
        // The radius of the stones in metres, and how many of them out of 100 are up to each size.
        private static readonly float[] ArrayStoneRadius = new float[] { 0.18f, 0.26f, 0.38f, 0.55f, 0.8f };
        private static readonly int[] ArrayStoneChance = new int[] { 32, 60, 82, 94, 100 };
        // Smaller stones are left out of the last level.
        private const float LeastFarRadius = 0.5f;

        private readonly CliffLine Bank;
        internal readonly CliffSurface[] ArraySurface;
        internal readonly int FirstColumn;
        internal readonly int LastColumn;
        // The stones stop before the columns shared with the next piece.
        private readonly int StoneColumns;

        internal CliffPiece(CliffLine Bank, CliffSurface[] ArraySurface, int FirstColumn, int LastColumn, int StoneColumns)
        {
            this.Bank = Bank;
            this.ArraySurface = ArraySurface;
            this.FirstColumn = FirstColumn;
            this.LastColumn = LastColumn;
            this.StoneColumns = StoneColumns;
        }

        internal void AddStones(CliffMesh Rock, CliffGround Ground, Vector3 Origin, int Level)
        {
            Random Dice = new Random(Convert.ToInt32(MathF.Floor(Bank.ArrayX[FirstColumn])) * 31 + Convert.ToInt32(MathF.Floor(Bank.ArrayZ[FirstColumn])));
            for (int C = FirstColumn; C < StoneColumns; C++)
            {
                // The dice are thrown for every column, so all the levels have the same stones.
                bool HasStone = Dice.NextSingle() < StoneShare;
                int Chance = Dice.Next(100);
                float Away = 0.15f + Dice.NextSingle() * 0.95f;
                float Buried = Dice.NextSingle() * 0.4f - 0.15f;
                int Seed = Dice.Next();
                if (!HasStone || Bank.ArrayPresence[C] <= LeastPresence)
                {
                    continue;
                }

                int Size = 0;
                while (ArrayStoneChance[Size] <= Chance)
                {
                    Size++;
                }

                float Radius = ArrayStoneRadius[Size];
                if (Level == 2 && Radius < LeastFarRadius)
                {
                    continue;
                }

                float Reach = (Bank.ArrayFootReach[C] + Away) * PracticeMath.UnitsPerMeter;
                float X = Bank.ArrayX[C] + Bank.ArrayOutX[C] * Reach;
                float Z = Bank.ArrayZ[C] + Bank.ArrayOutZ[C] * Reach;
                Vector3 Center = (new Vector3(X, Ground.GetHeight(X, Z), Z) - Origin) / PracticeMath.UnitsPerMeter;
                Center.Y += Radius * Buried;
                Rock.AddStone(Center, Radius, Seed, Level == 0);
            }
        }
    }
}
