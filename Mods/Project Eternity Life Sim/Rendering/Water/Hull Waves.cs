using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The waves a hull raises: the bow wave that wraps its front and opens behind it into the two arms of the wake, and the swell behind the
    // stern. The wake map draws them, and what floats reads their height from the same shape.
    public class HullWaves
    {
        readonly WaterWake Wake;
        readonly WakeBatch Batch;
        readonly WakeRibbon Ribbon;
        // The trail's points, then where the hull is now.
        readonly List<WaterPoint> ListPoint;
        // The absolute point the waves' places start from: where the hull is.
        Vector2 Origin;
        // The ground the waves cover, from the origin.
        Vector2 Lowest;
        Vector2 Highest;
        float ShapedTime;
        bool IsShaped;

        public HullWaves(WaterWake Wake)
        {
            this.Wake = Wake;
            Batch = new WakeBatch("Waves");
            Ribbon = new WakeRibbon(Batch);
            ListPoint = new List<WaterPoint>();
        }

        // Has the waves shaped again before they are next used, after the trail changed.
        public void Reshape()
        {
            IsShaped = false;
        }

        // Draws the waves on the wake map. HullPlace is where the hull lies on it.
        public void Draw(GraphicsDevice Device, Effect MapEffect, Vector2 HullPlace, float Now)
        {
            Shape(Now);
            MapEffect.Parameters["Corner"].SetValue(HullPlace);
            Batch.Draw(Device, MapEffect);
        }

        // How high the waves raise the water at an absolute point, as WavePS of Wake Map.fx draws them.
        public float GetHeight(Vector2 WorldAt, float Now)
        {
            Shape(Now);
            Vector2 Place = WorldAt - Origin;
            if (Batch.VertexCount == 0 || Place.X < Lowest.X || Place.Y < Lowest.Y || Place.X > Highest.X || Place.Y > Highest.Y)
            {
                return 0f;
            }

            float Height = 0f;
            for (int V = 0; V < Batch.VertexCount; V += 3)
            {
                Vector2 Corner = Batch.ArrayVertex[V].Position;
                Vector2 SecondSide = Batch.ArrayVertex[V + 1].Position - Corner;
                Vector2 ThirdSide = Batch.ArrayVertex[V + 2].Position - Corner;
                Vector2 Inside = Place - Corner;
                float Area = SecondSide.X * ThirdSide.Y - SecondSide.Y * ThirdSide.X;
                if (Area == 0f)
                {
                    continue;
                }

                float SecondShare = (Inside.X * ThirdSide.Y - Inside.Y * ThirdSide.X) / Area;
                float ThirdShare = (SecondSide.X * Inside.Y - SecondSide.Y * Inside.X) / Area;
                if (SecondShare >= 0f && ThirdShare >= 0f && SecondShare + ThirdShare < 1f)
                {
                    Height += GetBandHeight(V, SecondShare, ThirdShare);
                }
            }

            return Height;
        }

        // The height of a band inside the triangle that starts at FirstVertex. The shares tell how much the place takes of its other corners.
        float GetBandHeight(int FirstVertex, float SecondShare, float ThirdShare)
        {
            float FirstShare = 1f - SecondShare - ThirdShare;
            WakeVertex FirstCorner = Batch.ArrayVertex[FirstVertex];
            WakeVertex SecondCorner = Batch.ArrayVertex[FirstVertex + 1];
            WakeVertex ThirdCorner = Batch.ArrayVertex[FirstVertex + 2];
            Vector4 Across = FirstCorner.First * FirstShare + SecondCorner.First * SecondShare + ThirdCorner.First * ThirdShare;
            Vector4 Wave = FirstCorner.Second * FirstShare + SecondCorner.Second * SecondShare + ThirdCorner.Second * ThirdShare;
            float Inside = Math.Clamp(1f - Across.Y * Across.Y, 0f, 1f);
            return Wave.X * MathF.Cos(Across.X * Wave.Y) * Inside * Inside;
        }

        void Shape(float Now)
        {
            if (IsShaped && ShapedTime == Now)
            {
                return;
            }

            IsShaped = true;
            ShapedTime = Now;
            Batch.Clear();
            Origin = Wake.Head.At;
            ListPoint.Clear();
            ListPoint.AddRange(Wake.Points);
            ListPoint.Add(Wake.Head);
            float HighestShare = 0f;
            for (int P = 1; P < ListPoint.Count; P++)
            {
                HighestShare = Math.Max(HighestShare, WaterTrails.GetHullShare(ListPoint[P].Speed, Wake.HalfWidth));
            }

            if (HighestShare <= 0f)
            {
                return;
            }

            // A point right behind the hull would turn the bow wave with every small step.
            int Last = ListPoint.Count - 2;
            if (Last > 0 && Vector2.Distance(ListPoint[Last].At, Wake.Head.At) < Wake.HalfWidth)
            {
                ListPoint.RemoveAt(Last);
            }

            AddArm(Now, 1f);
            AddArm(Now, -1f);
            AddStern(Now);
            Lowest = Batch.ArrayVertex[0].Position;
            Highest = Lowest;
            for (int V = 1; V < Batch.VertexCount; V++)
            {
                Lowest = Vector2.Min(Lowest, Batch.ArrayVertex[V].Position);
                Highest = Vector2.Max(Highest, Batch.ArrayVertex[V].Position);
            }
        }

        // The way the owner went at a point of ListPoint.
        Vector2 GetHeading(int PointIndex)
        {
            Vector2 Path = ListPoint[Math.Min(PointIndex + 1, ListPoint.Count - 1)].At - ListPoint[Math.Max(PointIndex - 1, 0)].At;
            return Path / Math.Max(Path.Length(), 0.001f);
        }

        // The swell of the water closing behind the stern.
        void AddStern(float Now)
        {
            Ribbon.Begin();
            for (int P = ListPoint.Count - 1; P >= 0; P--)
            {
                WaterPoint ActivePoint = ListPoint[P];
                float SternAge = Now - ActivePoint.Born - GetPassageSeconds(ActivePoint);
                if (SternAge > 4f)
                {
                    break;
                }

                // Hollow right behind the hull, then a hump that settles.
                float Amplitude = -0.8f * MathF.Cos(MathHelper.TwoPi * SternAge / 1.1f) * MathF.Exp(-SternAge / 0.7f);
                if (SternAge < 0f)
                {
                    Amplitude = 0f;
                }

                Vector2 Heading = GetHeading(P);
                float Reach = Wake.HalfWidth * (1.4f + SternAge * 0.2f);
                Ribbon.AddPoint(ActivePoint.At - Origin, new Vector2(-Heading.Y, Heading.X), Reach, Reach, Amplitude * GetWaveHeight(ActivePoint), 0f, 0f);
            }
        }

        // How long half the hull takes to pass a point.
        float GetPassageSeconds(WaterPoint Point)
        {
            return Wake.HalfLength / Math.Max(Point.Speed, 1f);
        }

        float GetWaveHeight(WaterPoint Point)
        {
            return Wake.HalfWidth * 0.32f * WaterTrails.GetHullShare(Point.Speed, Wake.HalfWidth);
        }

        // One side of the bow wave and the arm that runs from it. Side is 1 to the right of the heading and -1 to the left.
        void AddArm(float Now, float Side)
        {
            float Wavelength = MathHelper.Clamp(Wake.HalfWidth * 4f, 48f, 192f);
            float StandOff = Wavelength * 0.2f;
            int Head = ListPoint.Count - 1;
            Vector2 Heading = GetHeading(Head);
            Vector2 Right = new Vector2(-Heading.Y, Heading.X) * Side;
            Vector2 Bow = Wake.Head.At - Origin + Heading * Wake.HalfLength;
            // The wave stops with the hull, and only its arms run on.
            float BowShare = MathF.Exp(-3f * (Now - Wake.Head.Born));
            float BowHeight = GetWaveHeight(Wake.Head) * BowShare;
            float BowFroth = WaterTrails.GetHullShare(Wake.Head.Speed, Wake.HalfWidth) * BowShare;
            float BowInner = Wake.HalfWidth;
            float WaveNumber = MathHelper.TwoPi / Wavelength;
            Ribbon.Begin();
            Ribbon.AddPoint(Bow + Heading * StandOff, Heading, BowInner, Wavelength * 0.7f, BowHeight, WaveNumber, BowFroth);
            Ribbon.AddPoint(Bow + Heading * StandOff * 0.75f + Right * Wake.HalfWidth * 0.65f, Vector2.Normalize(Heading * 0.8f + Right * 0.6f), BowInner, Wavelength * 0.7f, BowHeight, WaveNumber, BowFroth);
            Ribbon.AddPoint(Bow + Right * (Wake.HalfWidth + StandOff), Vector2.Normalize(Heading * 0.45f + Right * 0.9f), BowInner, Wavelength * 0.7f, BowHeight, WaveNumber, BowFroth);
            for (int P = Head; P >= 0; P--)
            {
                WaterPoint ActivePoint = ListPoint[P];
                float BowAge = Now - ActivePoint.Born + GetPassageSeconds(ActivePoint);
                if (BowAge > WaterTrails.Life)
                {
                    break;
                }

                // The arms run outward at a pace of their own, so the faster the hull the narrower the wake.
                float Pace = ActivePoint.Speed * 0.33f / (1f + ActivePoint.Speed * 0.0011f);
                float Away = Wake.HalfWidth + StandOff + Pace * BowAge;
                float Fade = 1f - BowAge / WaterTrails.Life;
                float Spread = Wavelength * (1f + BowAge * 0.12f);
                Vector2 PointHeading = GetHeading(P);
                Vector2 PointRight = new Vector2(-PointHeading.Y, PointHeading.X) * Side;
                Vector2 Outward = Vector2.Normalize(PointRight * Math.Max(ActivePoint.Speed, 1f) + PointHeading * Pace);
                float Height = GetWaveHeight(ActivePoint) * Fade / (1f + BowAge * 0.5f);
                float ArmFroth = WaterTrails.GetHullShare(ActivePoint.Speed, Wake.HalfWidth) * MathF.Pow(Math.Max(0f, 1f - BowAge / 2.4f), 1.5f);
                Ribbon.AddPoint(ActivePoint.At - Origin + PointRight * Away, Outward, Math.Min(Spread * 1.6f, Away), Spread * 0.7f, Height, MathHelper.TwoPi / Spread, ArmFroth);
            }
        }
    }
}
