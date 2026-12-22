using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a building holds inside: the furniture under its own floors and roofs, away from its doors and windows, the box around that
    // furniture, and the occlusion query that tells whether any of the box showed the last time it was measured. Furniture standing
    // outdoors or in a doorway or window belongs to the facade and is always drawn.
    public sealed class StructureInterior : IDisposable
    {
        // An eye outside the building and farther than this from its inside never sees the furniture.
        const float InteriorReach = 20f * PracticeMath.UnitsPerMeter;
        // Models stand past their furniture boxes, so the measured box grows by this much on every side.
        const float FurnitureMargin = 0.5f * PracticeMath.UnitsPerMeter;

        private readonly OcclusionQuery Query;
        public readonly List<FurnitureItem> ListFacadeFurniture;
        // The floors, roofs and hulls of the building, whose footprints tell when the eye stands inside.
        private readonly List<BoxVolume> ListFootprint;
        // Structure-local X and Y on the ground, absolute height.
        private BoundingBox IndoorBounds;
        private bool HasIndoorFurniture;
        // The structure revision the furniture was sorted for.
        public int Revision = -1;
        private bool IsQueryRunning;
        // The last query answered that no pixel of the inside passed the depth test.
        private bool IsHidden;
        private int LastAskedFrame;
        // The last frame the building was among those drawn in detail.
        public int ListedFrame;
        // The inside was asked this frame and waits for MeasureInteriors to query it.
        public bool IsMeasured;
        private BoundingBox RenderBounds;

        public StructureInterior(GraphicsDevice Device)
        {
            Query = new OcclusionQuery(Device);
            ListFacadeFurniture = new List<FurnitureItem>();
            ListFootprint = new List<BoxVolume>();
        }

        // Sorts the building's furniture into its inside and its facade, and keeps the footprints of its floors, roofs and hulls.
        public void SortFurniture(Structure House)
        {
            Revision = House.Revision;
            ListFacadeFurniture.Clear();
            ListFootprint.Clear();
            HasIndoorFurniture = false;
            foreach (BuildingItem ShellPiece in House.Buildings)
            {
                BoxVolume Hull;
                if (ShellPiece.TryHull(out Hull))
                {
                    ListFootprint.Add(Hull);
                }
                else if (ShellPiece.Kind == BuildingKind.Floor || ShellPiece.Kind == BuildingKind.Roof || ShellPiece.Kind == BuildingKind.FlimsyFloor)
                {
                    ListFootprint.Add(ShellPiece.Body);
                }
            }

            foreach (FurnitureItem HeldFurniture in House.Furniture)
            {
                if (!IsIndoor(House, HeldFurniture))
                {
                    ListFacadeFurniture.Add(HeldFurniture);
                    continue;
                }

                BoundingBox FurnitureBounds = GetBounds(HeldFurniture.Body);
                if (HasIndoorFurniture)
                {
                    IndoorBounds = BoundingBox.CreateMerged(IndoorBounds, FurnitureBounds);
                }
                else
                {
                    IndoorBounds = FurnitureBounds;
                    HasIndoorFurniture = true;
                }
            }
        }

        // A floor or roof of the building covers the furniture, as WeatherDraw counts cover, and it stands in none of its doors or windows.
        static bool IsIndoor(Structure House, FurnitureItem SortedFurniture)
        {
            bool Covered = false;
            foreach (BuildingItem HousePiece in House.Buildings)
            {
                if ((HousePiece.Kind == BuildingKind.Door || HousePiece.Kind == BuildingKind.Window) && HousePiece.Body.FootprintOverlaps(SortedFurniture.Body))
                {
                    return false;
                }

                if (WeatherDraw.IsCover(HousePiece, SortedFurniture.Floor) && HousePiece.FootprintContains(SortedFurniture.Body.Position.X, SortedFurniture.Body.Position.Y))
                {
                    Covered = true;
                }
            }

            return Covered;
        }

        // The box around a furniture box turned by its angle, grown by FurnitureMargin.
        static BoundingBox GetBounds(BoxVolume Body)
        {
            float Cosine = Math.Abs(MathF.Cos(Body.Angle));
            float Sine = Math.Abs(MathF.Sin(Body.Angle));
            float HalfX = Cosine * Body.Width * 0.5f + Sine * Body.Length * 0.5f + FurnitureMargin;
            float HalfY = Sine * Body.Width * 0.5f + Cosine * Body.Length * 0.5f + FurnitureMargin;
            Vector3 Minimum = new Vector3(Body.Position.X - HalfX, Body.Position.Y - HalfY, Body.Position.Z - FurnitureMargin);
            Vector3 Maximum = new Vector3(Body.Position.X + HalfX, Body.Position.Y + HalfY, Body.Position.Z + Body.Height + FurnitureMargin);
            return new BoundingBox(Minimum, Maximum);
        }

        // The furniture to draw this frame. Shift places the building in render space, as for PlacedBoxDraw.Pieces, and Eye is in render
        // space. A query's answer is kept only while the inside is asked every frame, so an inside that comes back into view starts drawn.
        public List<FurnitureItem> GetShownFurniture(Structure House, Vector3 Shift, Vector3 Eye, BoundingFrustum Frustum, int Frame)
        {
            IsMeasured = false;
            if (IsQueryRunning && Query.IsComplete)
            {
                IsHidden = Query.PixelCount == 0;
                IsQueryRunning = false;
            }

            if (LastAskedFrame != Frame - 1)
            {
                IsHidden = false;
            }

            LastAskedFrame = Frame;
            if (!HasIndoorFurniture || HoldsPoint(new Vector3(Eye.X - Shift.X, Eye.Z - Shift.Z, Eye.Y - Shift.Y)))
            {
                IsHidden = false;
                return House.Furniture;
            }

            RenderBounds = new BoundingBox(new Vector3(IndoorBounds.Min.X + Shift.X, IndoorBounds.Min.Z + Shift.Y, IndoorBounds.Min.Y + Shift.Z),
                new Vector3(IndoorBounds.Max.X + Shift.X, IndoorBounds.Max.Z + Shift.Y, IndoorBounds.Max.Y + Shift.Z));
            if (Vector3.Distance(Eye, Vector3.Clamp(Eye, RenderBounds.Min, RenderBounds.Max)) > InteriorReach)
            {
                IsHidden = false;
                return ListFacadeFurniture;
            }

            if (!Frustum.Intersects(RenderBounds))
            {
                IsHidden = false;
                return House.Furniture;
            }

            IsMeasured = true;
            if (IsHidden)
            {
                return ListFacadeFurniture;
            }

            return House.Furniture;
        }

        // The eye stands over a floor, under a roof or in a hull of the building. Local is structure-local with the height in Z.
        bool HoldsPoint(Vector3 Local)
        {
            foreach (BoxVolume Footprint in ListFootprint)
            {
                if (Footprint.FootprintContains(Local.X, Local.Y))
                {
                    return true;
                }
            }

            return false;
        }

        // Queries the inside asked this frame, unless the previous query has not answered yet. The depth of everything in front of it
        // must already be drawn.
        public void Measure(Matrix View, Matrix Projection)
        {
            if (IsQueryRunning)
            {
                return;
            }

            Query.Begin();
            PlacedBoxDraw.DrawQueryBox(Query.GraphicsDevice, RenderBounds, View, Projection);
            Query.End();
            IsQueryRunning = true;
        }

        public void Dispose()
        {
            Query.Dispose();
        }
    }
}
