using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using NVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class GroundBodyContacts
    {
        public const float SandDepth = GroundFootprints.SandDepth * 1.5f;
        static readonly ConditionalWeakTable<GltfModel, ContactState> DicContacts;

        sealed class ContactState
        {
            public string Clip;
            public float Seconds;
            public bool Stamped;
            public int Attempts;
            public Vector3 LastPosition;
            public Matrix LastRotation;
            public MapInfo LastMap;
            public readonly List<Vector3> ListTriangles;

            public ContactState()
            {
                ListTriangles = new List<Vector3>();
            }

        }

        static GroundBodyContacts()
        {
            DicContacts = new ConditionalWeakTable<GltfModel, ContactState>();
        }


        public static void Update(PlayerCharacter Owner, float Seconds)
        {
            if (Owner.Animation.BodyModel == null || Owner.SharedMapContex == null || Owner.SharedMapContex.CurrentMapInfo == null)
            {
                return;
            }
            ContactState State;
            if (!DicContacts.TryGetValue(Owner.Animation.BodyModel, out State))
            {
                State = new ContactState();
                DicContacts.Add(Owner.Animation.BodyModel, State);
            }
            string Clip = Owner.Animation.BodyModel.ActiveAnimationName;
            bool Resting = !string.IsNullOrEmpty(Clip) && (Clip.IndexOf("Sitting", StringComparison.OrdinalIgnoreCase) >= 0 || Clip.IndexOf("Laying", StringComparison.OrdinalIgnoreCase) >= 0
                || Clip.IndexOf("Lying", StringComparison.OrdinalIgnoreCase) >= 0 || Clip.IndexOf("Sleeping", StringComparison.OrdinalIgnoreCase) >= 0);
            if (!Resting || Owner.Movement.BedRest.Active || Owner.Movement.Seating.Chair != null || Owner.Movement.Seating.Transition || Owner.Movement.Swimming.Active
                || Owner.Movement.CurrentPose == Pose.MidAir)
            {
                State.Clip = null;
                State.Seconds = 0f;
                State.Stamped = false;
                State.Attempts = 0;
                return;
            }
            MapInfo Map = Owner.SharedMapContex.CurrentMapInfo;
            if (State.Clip != Clip || State.LastMap != Map || Vector3.DistanceSquared(State.LastPosition, Owner.Position) > 1f || State.LastRotation != Owner.RotationMatrix)
            {
                State.Clip = Clip;
                State.Stamped = false;
                State.Attempts = 0;
                State.Seconds = 0f;
                State.LastPosition = Owner.Position;
                State.LastRotation = Owner.RotationMatrix;
                State.LastMap = Map;
            }
            State.Seconds += Seconds;
            if (State.Stamped || State.Attempts >= 4 || State.Seconds < 0.25f || Map.Heights == null)
            {
                return;
            }
            State.Seconds = 0f;
            State.Attempts++;
            Vector3 Shift = ChunkOrigin.Near(Map);
            GroundContact Ground = Owner.Movement.TownGround(Owner.Position.X, Owner.Position.Y);
            Vector3 Center = ChunkOrigin.ModelWorld(new Vector3(Owner.Position.X, Owner.Position.Y, Ground.Height), Shift);
            BoundingBox ContactBounds = new BoundingBox(Center - new Vector3(64f, 24f, 64f), Center + new Vector3(64f, 24f, 64f));
            Owner.Animation.BodyModel.CopyBodyContactTriangles(State.ListTriangles, Owner.Rendering.GetBodyWorld(Shift), ContactBounds);
            State.Stamped = Stamp(Map, State.ListTriangles, Shift);
        }

        public static bool Stamp(MapInfo Map, List<Vector3> ListTriangles, Vector3 RenderShift)
        {
            if (Map.Heights == null || ListTriangles.Count == 0)
            {
                return false;
            }
            List<NVector3> ListContact = new List<NVector3>();
            NVector3 Minimum = new NVector3(float.MaxValue);
            NVector3 Maximum = new NVector3(float.MinValue);
            for (int T = 0; T + 2 < ListTriangles.Count; T += 3)
            {
                Vector3 First = ListTriangles[T];
                Vector3 Second = ListTriangles[T + 1];
                Vector3 Third = ListTriangles[T + 2];
                Vector3 Center = (First + Second + Third) / 3f - RenderShift;
                float Height;
                float Sand;
                if (!ReadGround(Map, Center.X, Center.Z, out Height, out Sand))
                {
                    continue;
                }
                float Lowest = Math.Min(First.Y, Math.Min(Second.Y, Third.Y)) - RenderShift.Y;
                float Highest = Math.Max(First.Y, Math.Max(Second.Y, Third.Y)) - RenderShift.Y;
                if (Lowest > Height + SandDepth || Highest < Height - SandDepth * 2f)
                {
                    continue;
                }
                for (int V = T; V < T + 3; V++)
                {
                    Vector3 Point = ListTriangles[V];
                    NVector3 Projected = new NVector3(-(Point.X - RenderShift.X), Point.Z - RenderShift.Z, Point.Y - RenderShift.Y);
                    Minimum = NVector3.Min(Minimum, Projected);
                    Maximum = NVector3.Max(Maximum, Projected);
                    ListContact.Add(Projected);
                }
            }
            if (ListContact.Count == 0)
            {
                return false;
            }
            GroundContactMask Mask = new GroundContactMask();
            Mask.Span = Math.Max(Maximum.X - Minimum.X, Maximum.Y - Minimum.Y) * 1.12f;
            if (Mask.Span < 0.01f)
            {
                return false;
            }
            NVector3 ContactCenter = (Minimum + Maximum) * 0.5f;
            float[] ArraySurface = new float[GroundContactMask.Resolution * GroundContactMask.Resolution];
            Array.Fill(ArraySurface, float.MaxValue);
            for (int C = 0; C < ListContact.Count; C += 3)
            {
                GroundContactMask.Rasterize(ListContact[C], ListContact[C + 1], ListContact[C + 2], ContactCenter, Mask.Span, ArraySurface);
            }
            int Touching = 0;
            int Size = GroundContactMask.Resolution;
            for (int R = 4; R < Size - 4; R++)
            {
                for (int C = 4; C < Size - 4; C++)
                {
                    int Pixel = R * Size + C;
                    if (ArraySurface[Pixel] == float.MaxValue)
                    {
                        continue;
                    }
                    float X = -(ContactCenter.X + (C / Convert.ToSingle(Size - 1) - 0.5f) * Mask.Span);
                    float Y = ContactCenter.Y + (R / Convert.ToSingle(Size - 1) - 0.5f) * Mask.Span;
                    float Height;
                    float Sand;
                    if (!ReadGround(Map, X, Y, out Height, out Sand) || Height <= Ocean.Level + 0.15f)
                    {
                        continue;
                    }
                    float Gap = ArraySurface[Pixel] - Height;
                    if (Sand < 0.5f || Gap < -SandDepth * 2f || Gap > SandDepth)
                    {
                        continue;
                    }
                    Mask.ArrayPressure[Pixel] = MathHelper.Clamp(1f - Gap / SandDepth, 0f, 1f) * Sand;
                    Touching++;
                }
            }
            if (Touching < 4)
            {
                return false;
            }
            // Spread the pressure edge and keep the displaced sand lip low.
            // This is baked once per resting contact, not filtered every frame.
            Mask.SoftenPressure(32);
            Mask.PrepareSurface(.25f);
            Vector2 At = new Vector2(-ContactCenter.X, ContactCenter.Y);
            MapInfo ContactMap = Map;
            if (ChunkCross.Outside(Map, At.X, At.Y))
            {
                Vector3 Origin = ChunkOrigin.Shift(Map);
                ContactMap = ChunkCross.At(At.X + Origin.X, At.Y + Origin.Z);
                if (ContactMap == null || ContactMap.Heights == null)
                {
                    return false;
                }
                Vector3 ContactOrigin = ChunkOrigin.Shift(ContactMap);
                At += new Vector2(Origin.X - ContactOrigin.X, Origin.Z - ContactOrigin.Z);
            }
            GroundFootprints.Add(ContactMap, At, Vector2.UnitY, Mask, 1f, SandDepth);
            return true;
        }

        static bool ReadGround(MapInfo SourceMap, float X, float Y, out float Height, out float Sand)
        {
            MapInfo GroundMap = SourceMap;
            Height = 0f;
            Sand = 0f;
            if (ChunkCross.Outside(SourceMap, X, Y))
            {
                Vector3 Origin = ChunkOrigin.Shift(SourceMap);
                GroundMap = ChunkCross.At(X + Origin.X, Y + Origin.Z);
                if (GroundMap == null || GroundMap.Heights == null)
                {
                    return false;
                }
                Vector3 GroundOrigin = ChunkOrigin.Shift(GroundMap);
                X += Origin.X - GroundOrigin.X;
                Y += Origin.Z - GroundOrigin.Z;
            }
            float SlopeX;
            float SlopeY;
            if (!GroundMap.Heights.Sample(X, Y, out Height, out SlopeX, out SlopeY))
            {
                return false;
            }
            float NormalY = 1f / MathF.Sqrt(1f + SlopeX * SlopeX + SlopeY * SlopeY);
            Vector4 Soil = TerrainMaterials.SoilMix(Height, NormalY, Climate.Now.WetGround, TerrainMaterials.GetShoreScale(GroundMap.Heights));
            Sand = GroundMap.Heights.ReadBlend(X, Y).Y * (Soil.Y + Soil.Z + Soil.W);
            Vector3 OriginAt = ChunkOrigin.Shift(GroundMap);
            float Snow = SnowCover.Height(X + OriginAt.X, Y + OriginAt.Z, Height, NormalY);
            Height += Snow;
            if (Snow >= 0.125f)
            {
                Sand = 1f;
            }
            return true;
        }
    }
}
