using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A lightning from the hands of a spell user, or from a target it already struck, to the next one: pieces end to end that never lie in a straight line, and jump about.
    public sealed class SpellBolt
    {
        private const float LastingSeconds = .5f;
        private const float PieceMeters = 1.1f;
        private const int MostPieces = 16;
        // How far its bends go from the straight line, for a long one.
        private const float SwayMeters = .3f;
        // It bends another way this often.
        private const float BendSeconds = .07f;
        // One piece out of this many lights what is around it.
        private const int LitPieceStep = 3;
        private const float LightMeters = 5f;
        private const float LightStrength = .9f;
        private const float LightSeconds = .4f;

        // The creature it leaves. Null for one that leaves the hands, from HandPlace.
        private readonly PlayerCharacter Source;
        private readonly Vector3 HandPlace;
        // Null for one sent to a place.
        private readonly PlayerCharacter Target;
        private readonly Vector3 Place;
        private readonly List<WorldBurst> ListPiece;
        private float ElapsedSeconds;

        public bool HasEnded { get { return ElapsedSeconds >= LastingSeconds; } }

        // The places are in absolute space.
        public SpellBolt(string AnimationName, SpellLook Look, Vector3 HandPlace, PlayerCharacter Source, PlayerCharacter Target, Vector3 Place, float DelaySeconds)
        {
            this.HandPlace = HandPlace;
            this.Source = Source;
            this.Target = Target;
            this.Place = Place;
            ListPiece = new List<WorldBurst>();
            float LengthMeters = Vector3.Distance(GetStart(), GetEnd()) / PracticeMath.UnitsPerMeter;
            int PieceCount = Math.Max(1, Math.Min(MostPieces, Convert.ToInt32(LengthMeters / PieceMeters)));
            for (int P = 0; P < PieceCount; P++)
            {
                WorldBurst Piece = new WorldBurst(AnimationName, GetStart(), Matrix.Identity);
                if (P % LitPieceStep == 0)
                {
                    Piece.Light = Look.CreateLight(LightMeters * PracticeMath.UnitsPerMeter, LightStrength, Vector3.Zero, LightSeconds);
                }

                ListPiece.Add(Piece);
                WorldBursts.Add(Piece, DelaySeconds);
            }

            Bend();
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
            Bend();
        }

        private Vector3 GetStart()
        {
            if (Source != null)
            {
                return Source.Animation.GetAbsoluteBonePosition(BodyBurst.ChestBoneName);
            }

            return HandPlace;
        }

        private Vector3 GetEnd()
        {
            if (Target != null)
            {
                return Target.Animation.GetAbsoluteBonePosition(BodyBurst.ChestBoneName);
            }

            return Place;
        }

        private void Bend()
        {
            Vector3 Start = GetStart();
            Vector3 Way = GetEnd() - Start;
            float Length = Way.Length();
            if (Length < 1f)
            {
                return;
            }

            Matrix Turn = SpellFlight.GetTurn(Way / Length);
            float Sway = Math.Min(SwayMeters * PracticeMath.UnitsPerMeter, Length * .12f);
            Vector3 PieceStart = Start;
            for (int P = 0; P < ListPiece.Count; P++)
            {
                Vector3 PieceEnd = Start + Way * ((P + 1f) / ListPiece.Count);
                if (P < ListPiece.Count - 1)
                {
                    PieceEnd += Turn.Right * (Sway * GetBend(P, 0)) + Turn.Backward * (Sway * GetBend(P, 1));
                }

                Vector3 PieceWay = PieceEnd - PieceStart;
                float PieceLength = PieceWay.Length();
                // The effect is made one metre long.
                ListPiece[P].MoveTo(PieceStart, Matrix.CreateScale(1f, PieceLength / PracticeMath.UnitsPerMeter, 1f) * SpellFlight.GetTurn(PieceWay / PieceLength), PieceLength);
                PieceStart = PieceEnd;
            }
        }

        // From -1 to 1, another one for each piece, each side and each moment. The dice of the rules stay out of what is only seen.
        private float GetBend(int Piece, int Side)
        {
            float Moment = MathF.Floor(ElapsedSeconds / BendSeconds);
            return MathF.Sin(Piece * 12.9f + Side * 78.2f + Moment * 37.7f);
        }
    }
}
