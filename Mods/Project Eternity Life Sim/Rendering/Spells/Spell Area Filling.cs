using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The magic that fills the area of a spell as it goes off. Each effect is made at one size and grows or shrinks to that of the area, but a line, laid piece by piece.
    public static class SpellAreaFilling
    {
        private const float ConeFeet = 30f;
        private const float BurstFeet = 20f;
        private const float AuraFeet = 10f;
        private const float WaveFeet = 40f;
        private const float LongestAuraFeet = 20f;
        private const float LinePieceFeet = 30f;
        // The next piece of a line follows the last one after this long.
        private const float LinePieceSeconds = .07f;
        // The light of an area reaches that much farther than it, and never farther than this.
        private const float LightShare = 1.7f;
        private const float LongestLightMeters = 16f;
        private const float LightStrength = 1.7f;
        private const float LightSeconds = .75f;

        // IsSent: the area is placed somewhere, as a ball of fire that bursts, instead of spreading from a creature.
        public static void Add(SpellLook Look, Spell CastSpell, SpellDamageArea Area, bool IsSent)
        {
            Vector3 Shift = ChunkOrigin.Shift(Area.Frame);
            foreach (SpellDamageArea AreaPiece in Area.GetPieces())
            {
                Vector3 Ground = ChunkOrigin.ModelWorld(AreaPiece.Origin, Shift);
                switch (AreaPiece.Shape)
                {
                    case SpellDamageArea.Shapes.Cone:
                        AddScaled(Look, Look.GetAnimationName(CastSpell, SpellLook.Moments.Cone), GetChest(Ground), AreaPiece, ConeFeet, .5f);
                        break;

                    case SpellDamageArea.Shapes.Line:
                        AddLine(Look, Look.GetAnimationName(CastSpell, SpellLook.Moments.Line), GetChest(Ground), AreaPiece);
                        break;

                    case SpellDamageArea.Shapes.Cube:
                        AddScaled(Look, Look.GetAnimationName(CastSpell, SpellLook.Moments.Burst), Ground, AreaPiece, BurstFeet, 0f);
                        break;

                    default:
                        AddSphere(Look, CastSpell, Ground, AreaPiece, IsSent);
                        break;
                }
            }
        }

        private static void AddSphere(SpellLook Look, Spell CastSpell, Vector3 Ground, SpellDamageArea AreaPiece, bool IsSent)
        {
            if (IsSent)
            {
                AddScaled(Look, Look.GetAnimationName(CastSpell, SpellLook.Moments.Burst), Ground, AreaPiece, BurstFeet, 0f);
            }
            else if (AreaPiece.Size <= PracticeMath.ToUnits(LongestAuraFeet))
            {
                AddScaled(Look, Look.GetAnimationName(CastSpell, SpellLook.Moments.Aura), Ground, AreaPiece, AuraFeet, 0f);
            }
            else
            {
                AddScaled(Look, Look.GetAnimationName(CastSpell, SpellLook.Moments.Wave), Ground, AreaPiece, WaveFeet, 0f);
            }
        }

        // MadeFeet: the size of the effect as it is made. LightAlong: how far along the area its light is, in shares of its length.
        private static void AddScaled(SpellLook Look, string AnimationName, Vector3 Place, SpellDamageArea AreaPiece, float MadeFeet, float LightAlong)
        {
            Matrix Turn = Matrix.CreateScale(AreaPiece.Size / PracticeMath.ToUnits(MadeFeet)) * GetTurn(AreaPiece.Direction);
            WorldBurst NewBurst = new WorldBurst(AnimationName, Place, Turn, AreaPiece.Size * 1.5f);
            Vector3 LightOffset = Vector3.Up * BodyBurst.ChestUnits + new Vector3(AreaPiece.Direction.X, 0f, AreaPiece.Direction.Y) * (AreaPiece.Size * LightAlong);
            NewBurst.Light = Look.CreateLight(Math.Min(AreaPiece.Size * LightShare, LongestLightMeters * PracticeMath.UnitsPerMeter), LightStrength, LightOffset, LightSeconds);
            WorldBursts.Add(NewBurst);
        }

        private static void AddLine(SpellLook Look, string AnimationName, Vector3 Start, SpellDamageArea AreaPiece)
        {
            float PieceUnits = PracticeMath.ToUnits(LinePieceFeet);
            int PieceCount = Math.Max(1, Convert.ToInt32(MathF.Round(AreaPiece.Size / PieceUnits)));
            float Stretch = AreaPiece.Size / (PieceCount * PieceUnits);
            Matrix Turn = Matrix.CreateScale(1f, 1f, Stretch) * GetTurn(AreaPiece.Direction);
            Vector3 Way = Turn.Backward * PieceUnits;
            for (int P = 0; P < PieceCount; P++)
            {
                WorldBurst NewBurst = new WorldBurst(AnimationName, Start + Way * P, Turn, PieceUnits * 1.5f);
                NewBurst.Light = Look.CreateLight(PieceUnits, LightStrength, Way * .5f, LightSeconds);
                WorldBursts.Add(NewBurst, P * LinePieceSeconds);
            }
        }

        private static Vector3 GetChest(Vector3 Ground)
        {
            return Ground + Vector3.Up * BodyBurst.ChestUnits;
        }

        // The +Z of the effect goes along the direction of the area, which is on the ground.
        private static Matrix GetTurn(Vector3 Direction)
        {
            return Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
        }
    }
}
