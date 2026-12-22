using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part standing in the village (CEditParts): its place, its turn in steps of 15 degrees, its colours, who lives in it and what it stands on.
    /// </summary>
    public class VillagePlacedPart
    {
        public const int TurnCount = 24;
        public const int QuarterTurn = 6;
        public const int NoResident = 0;
        public const int NoPaint = -1;

        public readonly VillagePart Part;

        /// <summary>
        /// The name the map knows it by.
        /// </summary>
        public readonly string Name;

        /// <summary>
        /// It goes up and down with the ground under it (VillageMap.UpdateBalance).
        /// </summary>
        public Vector3 Position;
        public readonly int Turn;

        /// <summary>
        /// The colour of each paint of the part, NoPaint where it has its own.
        /// </summary>
        public readonly int[] ArrayPaint;
        public int Resident;

        /// <summary>
        /// EditPlaceLog: the parts it stands on.
        /// </summary>
        public readonly List<VillagePlacedPart> ListBase;

        public VillagePlacedPart(VillagePart Part, string Name, Vector3 Position, int Turn)
        {
            this.Part = Part;
            this.Name = Name;
            this.Position = Position;
            this.Turn = Turn;
            ArrayPaint = new int[Part.PaintCount];
            Array.Fill(ArrayPaint, NoPaint);
            Resident = NoResident;
            ListBase = new List<VillagePlacedPart>();
        }

        public bool IsPainted
        {
            get
            {
                foreach (int ActivePaint in ArrayPaint)
                {
                    if (ActivePaint != NoPaint)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public Matrix GetWorld()
        {
            return GetWorld(Position, Turn);
        }

        public static Matrix GetWorld(Vector3 Position, int Turn)
        {
            return GetTurnMatrix(Turn) * Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// CEditMap::GetRotMatrix: the quarter turns are exact.
        /// </summary>
        public static Matrix GetTurnMatrix(int Turn)
        {
            Matrix TurnMatrix = Matrix.Identity;
            switch (LimitTurn(Turn))
            {
                case 0:
                    return TurnMatrix;

                case QuarterTurn:
                    TurnMatrix.M11 = 0f;
                    TurnMatrix.M33 = 0f;
                    TurnMatrix.M13 = -1f;
                    TurnMatrix.M31 = 1f;
                    return TurnMatrix;

                case QuarterTurn * 2:
                    TurnMatrix.M11 = -1f;
                    TurnMatrix.M33 = -1f;
                    return TurnMatrix;

                case QuarterTurn * 3:
                    TurnMatrix.M11 = 0f;
                    TurnMatrix.M33 = 0f;
                    TurnMatrix.M13 = 1f;
                    TurnMatrix.M31 = -1f;
                    return TurnMatrix;

                default:
                    return Matrix.CreateRotationY(GetAngle(Turn));
            }
        }

        public static float GetAngle(int Turn)
        {
            return MathHelper.WrapAngle(MathHelper.TwoPi * LimitTurn(Turn) / TurnCount);
        }

        /// <summary>
        /// CEditMap::ConvEditAngle: the nearest step.
        /// </summary>
        public static int GetTurn(float Angle)
        {
            if (Angle < 0f)
            {
                Angle += MathHelper.TwoPi;
            }

            float Steps = Angle * TurnCount / MathHelper.TwoPi;
            int Turn = (int)Steps;
            if (Steps - Turn > 0.5f)
            {
                ++Turn;
            }

            return LimitTurn(Turn);
        }

        public static int LimitTurn(int Turn)
        {
            Turn %= TurnCount;
            if (Turn < 0)
            {
                Turn += TurnCount;
            }

            return Turn;
        }

        /// <summary>
        /// CEditParts::CheckTerritory: the other part stands in this one's surroundings.
        /// </summary>
        public bool IsInTerritory(VillagePlacedPart Other)
        {
            if (!Other.Part.IsInTerritory)
            {
                return false;
            }

            Vector3 Offset = Vector3.Transform(Other.Part.TerritoryCenter, Other.GetWorld()) - Vector3.Transform(Part.TerritoryCenter, GetWorld());
            float Distance = new Vector2(Offset.X, Offset.Z).Length();
            return Distance <= Part.TerritoryRadius + Other.Part.TerritoryRadius && Math.Abs(Offset.Y) <= Part.TerritoryHeight + Other.Part.TerritoryHeight;
        }
    }
}
