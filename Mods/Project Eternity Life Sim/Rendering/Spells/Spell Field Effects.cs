using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spells leave on the field of a fight, as it is seen: the ground of a zone that burns or freezes, and the walls made of fire, wind, light, shadow or force. Each is
    // covered with small effects that start one after the other, again and again.
    public sealed class SpellFieldEffects
    {
        // The size a patch of ground and a piece of wall are made for.
        private const float PatchFeet = 10f;
        private const float WallPieceFeet = 5f;
        private const float WallPieceHighFeet = 10f;
        // A wide zone has wider patches instead of more of them.
        private const float MostPatches = 34f;
        private const float WallLightMeters = 4.5f;
        private const float WallLightStrength = .55f;
        private const float PatchLightMeters = 3f;
        private const float PatchLightStrength = .3f;
        // The next effect starts that long after the one beside it, in shares of a period.
        private const float TurnShare = .381966f;

        private float LastClock;

        // ListViewer: the combatants of the players who see the field.
        public void Play(Skirmish Fight, List<PlayerCharacter> ListViewer)
        {
            float Clock = SkyDraw.CloudClock;
            if (Clock == LastClock)
            {
                return;
            }

            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                bool IsShown = ActiveZone.SourceSpell.Look != null && ActiveZone.AlongBarrier == SpellZone.BarrierParts.None && !ActiveZone.FollowsCreature()
                    && !ActiveZone.FollowsSpellUser() && ActiveZone.IsPlaced();
                if (IsShown && EncounterSpellZoneOutlines.IsSeen(Fight, ActiveZone, ListViewer))
                {
                    PlayZone(ActiveZone, Clock);
                }
            }

            foreach (SpellBarrier RaisedBarrier in Fight.GetSpellBarriers())
            {
                SpellBarrierLook BarrierLook = EncounterSpellBarrierDrawing.GetLook(RaisedBarrier.Form.Look);
                if (BarrierLook.EffectName.Length > 0 && !RaisedBarrier.Form.IsDug)
                {
                    PlayBarrier(RaisedBarrier, BarrierLook, Clock);
                }
            }

            LastClock = Clock;
        }

        // True when the effect of that rank starts between the last frame and this one.
        private bool StartsNow(int Rank, float Clock)
        {
            float Shift = Rank * TurnShare;
            return MathF.Floor(Clock / LastingBurst.PeriodSeconds + Shift) > MathF.Floor(LastClock / LastingBurst.PeriodSeconds + Shift);
        }

        private void PlayZone(SpellZone ActiveZone, float Clock)
        {
            SpellLook Look = ActiveZone.SourceSpell.Look;
            string AnimationName = Look.GetAnimationName(SpellLook.Moments.Zone);
            int Rank = 0;
            foreach (SpellDamageArea AreaPiece in ActiveZone.GetPlacedArea().GetPieces())
            {
                Vector3 Shift = ChunkOrigin.Shift(AreaPiece.Frame);
                float Side = Math.Max(PracticeMath.ToUnits(PatchFeet), AreaPiece.Size * 2f / MathF.Sqrt(MostPatches));
                float Scale = Side / PracticeMath.ToUnits(PatchFeet);
                for (float X = -AreaPiece.Size + Side * .5f; X < AreaPiece.Size; X += Side)
                {
                    for (float Y = -AreaPiece.Size + Side * .5f; Y < AreaPiece.Size; Y += Side)
                    {
                        Rank++;
                        Vector3 Place = AreaPiece.Origin + new Vector3(X, Y, 0f);
                        if (!StartsNow(Rank, Clock) || !AreaPiece.Contains(Place))
                        {
                            continue;
                        }

                        WorldBurst NewBurst = new WorldBurst(AnimationName, ChunkOrigin.ModelWorld(Place, Shift), Matrix.CreateScale(Scale) * Matrix.CreateRotationY(Rank));
                        NewBurst.Light = Look.CreateLight(PatchLightMeters * Scale * PracticeMath.UnitsPerMeter, PatchLightStrength, Vector3.Up * 12f, 0f);
                        WorldBursts.Add(NewBurst);
                    }
                }
            }
        }

        private void PlayBarrier(SpellBarrier RaisedBarrier, SpellBarrierLook BarrierLook, float Clock)
        {
            Vector3 Shift = ChunkOrigin.Shift(RaisedBarrier.Frame);
            int Rank = 0;
            foreach (BarrierSection StandingSection in RaisedBarrier.ListSection)
            {
                if (StandingSection.IsDestroyed)
                {
                    continue;
                }

                foreach (BoxVolume Box in StandingSection.GetBoxes())
                {
                    int ColumnCount = Math.Max(1, Convert.ToInt32(MathF.Round(Box.Width / PracticeMath.ToUnits(WallPieceFeet))));
                    int RowCount = Math.Max(1, Convert.ToInt32(MathF.Round(Box.Height / PracticeMath.ToUnits(WallPieceHighFeet))));
                    Vector3 Size = new Vector3(Box.Width / (ColumnCount * PracticeMath.ToUnits(WallPieceFeet)), Box.Height / (RowCount * PracticeMath.ToUnits(WallPieceHighFeet)), 1f);
                    Matrix Turn = Matrix.CreateScale(Size) * Matrix.CreateRotationY(-Box.Angle);
                    Vector3 Along = new Vector3(MathF.Cos(Box.Angle), MathF.Sin(Box.Angle), 0f);
                    for (int C = 0; C < ColumnCount; C++)
                    {
                        for (int R = 0; R < RowCount; R++)
                        {
                            Rank++;
                            if (!StartsNow(Rank, Clock))
                            {
                                continue;
                            }

                            Vector3 Foot = Box.Position + Along * (Box.Width * ((C + .5f) / ColumnCount - .5f)) + new Vector3(0f, 0f, Box.Height * R / RowCount);
                            WorldBurst NewBurst = new WorldBurst("Spells/" + BarrierLook.EffectName + " Wall", ChunkOrigin.ModelWorld(Foot, Shift), Turn);
                            if (BarrierLook.LightColor != Vector3.Zero)
                            {
                                NewBurst.Light = new BurstLight(BarrierLook.LightColor * WallLightStrength, WallLightMeters * PracticeMath.UnitsPerMeter, Vector3.Up * 40f, 0f);
                            }

                            WorldBursts.Add(NewBurst);
                        }
                    }
                }
            }
        }
    }
}
