using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One stroke's copy of the brush settings, applied to the samples of each chunk the stroke touches.
    // Changing the settings during a stroke does not change it.
    sealed class TerrainBrushStamp
    {
        // How close to a lot's door a sample stays untouched with Keep doorways.
        const float DoorClearance = 24f;

        readonly TerrainBrushSettings.Falloffs Falloff;
        readonly float Strength;
        readonly TerrainBrushSettings.LotMasks LotMask;
        readonly bool KeepDoorways;
        readonly TerrainBrushSettings.HeightMasks HeightMask;
        public readonly bool HasSampledLevel;
        public readonly float SampledLevel;
        readonly Vector4 Mix;
        // The lots the current stamp can reach, and the lot the stroke started in.
        readonly List<BuildingZone> ListNearbyLots;
        BuildingZone StartLot;
        bool StartLotFound;

        public TerrainBrushStamp(TerrainBrushSettings Settings)
        {
            Falloff = Settings.Falloff;
            Strength = Settings.Strength;
            LotMask = Settings.LotMask;
            KeepDoorways = Settings.KeepDoorways;
            HeightMask = Settings.HeightMask;
            HasSampledLevel = Settings.HasSampledLevel;
            SampledLevel = Settings.SampledLevel;
            Mix = Settings.GetMix();
            ListNearbyLots = new List<BuildingZone>();
        }

        public static float GetFalloff(TerrainBrushSettings.Falloffs Falloff, float Distance, float Radius)
        {
            float Along = Math.Clamp(Distance / Radius, 0f, 1f);
            switch (Falloff)
            {
                case TerrainBrushSettings.Falloffs.Smooth:
                    return 1f - Along * Along * (3f - 2f * Along);

                case TerrainBrushSettings.Falloffs.Sharp:
                    return (1f - Along) * (1f - Along);

                case TerrainBrushSettings.Falloffs.Flat:
                    if (Along < .8f)
                    {
                        return 1f;
                    }
                    return (1f - Along) * 5f;

                default:
                    return 1f - Along;
            }
        }

        // How much a stamp changes a place this far from its center, from 0 to 1.
        public float GetWeight(float Distance, float Radius)
        {
            return GetFalloff(Falloff, Distance, Radius) * Strength;
        }

        // Finds the lots and doors a stamp centered on this world point can reach. The first stamp also finds the lot the stroke starts in.
        public void GatherLots(double WorldX, double WorldY, float Radius)
        {
            ListNearbyLots.Clear();
            LotWorld Lots = WorldStream.Lots;
            if (Lots == null || (LotMask == TerrainBrushSettings.LotMasks.Off && !KeepDoorways))
            {
                return;
            }
            if (!StartLotFound)
            {
                StartLot = Lots.At(WorldX, WorldY);
                StartLotFound = true;
            }

            float Reach = Radius + DoorClearance;
            foreach (BuildingZone NearbyLot in Lots.Lots)
            {
                double MinX;
                double MinY;
                double MaxX;
                double MaxY;
                if (NearbyLot.Bounds(out MinX, out MinY, out MaxX, out MaxY) && MaxX >= WorldX - Reach && MinX <= WorldX + Reach && MaxY >= WorldY - Reach && MinY <= WorldY + Reach)
                {
                    ListNearbyLots.Add(NearbyLot);
                }
            }
        }

        // Applies the brush to the samples of one chunk within the radius of the chunk-local center.
        public void Apply(TerrainStroke Brush, MapInfo Chunk, float LocalX, float LocalY, float Radius, float Amount, float Level)
        {
            HeightField Field = Chunk.Heights;
            if (Field.Heights == null || Radius <= .01f)
            {
                return;
            }

            // Smoothing averages the heights from before this stamp.
            float[] ArraySourceHeights = null;
            if (Brush == TerrainStroke.Smooth)
            {
                ArraySourceHeights = new float[Field.Heights.Length];
                Array.Copy(Field.Heights, ArraySourceHeights, Field.Heights.Length);
            }
            Vector4 Paint = GetPaint(Brush);
            int MinX;
            int MaxX;
            int MinZ;
            int MaxZ;
            Field.Window(LocalX, LocalY, Radius, out MinX, out MaxX, out MinZ, out MaxZ);
            for (int R = MinZ; R <= MaxZ; R++)
            {
                for (int C = MinX; C <= MaxX; C++)
                {
                    float DX = C * Field.Spacing - LocalX;
                    float DY = R * Field.Spacing - LocalY;
                    float Distance = MathF.Sqrt(DX * DX + DY * DY);
                    if (Distance > Radius)
                    {
                        continue;
                    }

                    int Index = Field.Index(C, R);
                    double WorldX = Chunk.MapMapContainer.OffsetX + C * Field.Spacing;
                    double WorldY = Chunk.MapMapContainer.OffsetY + R * Field.Spacing;
                    if (IsMasked(Field.Heights[Index], WorldX, WorldY, Level))
                    {
                        continue;
                    }

                    float Weight = GetWeight(Distance, Radius);
                    switch (Brush)
                    {
                        case TerrainStroke.Raise:
                            Field.Heights[Index] += Amount * Weight;
                            break;

                        case TerrainStroke.Lower:
                            Field.Heights[Index] -= Amount * Weight;
                            break;

                        case TerrainStroke.Smooth:
                            Field.Heights[Index] = ArraySourceHeights[Index] + (GetNeighborAverage(Field, ArraySourceHeights, C, R) - ArraySourceHeights[Index]) * Weight;
                            break;

                        case TerrainStroke.Flatten:
                            Field.Heights[Index] += (Level - Field.Heights[Index]) * Weight;
                            break;

                        default:
                            Field.Blends[Index] = Vector4.Lerp(Field.Blends[Index], Paint, Weight);
                            break;
                    }
                }
            }
        }

        // A sample is protected by the height mask, by a door with Keep doorways, or by a lot the lot mask protects.
        public bool IsMasked(float Height, double WorldX, double WorldY, float Level)
        {
            if (HeightMask == TerrainBrushSettings.HeightMasks.AboveLevel && Height <= Level)
            {
                return true;
            }
            if (HeightMask == TerrainBrushSettings.HeightMasks.BelowLevel && Height >= Level)
            {
                return true;
            }

            foreach (BuildingZone NearbyLot in ListNearbyLots)
            {
                if (KeepDoorways)
                {
                    double DoorX = NearbyLot.OriginX + NearbyLot.Door.X - WorldX;
                    double DoorY = NearbyLot.OriginY + NearbyLot.Door.Y - WorldY;
                    if (DoorX * DoorX + DoorY * DoorY <= DoorClearance * DoorClearance)
                    {
                        return true;
                    }
                }
                bool Protected = LotMask == TerrainBrushSettings.LotMasks.AllLots || (LotMask == TerrainBrushSettings.LotMasks.OtherLots && NearbyLot != StartLot);
                if (Protected && NearbyLot.ContainsWorld(WorldX, WorldY))
                {
                    return true;
                }
            }
            return false;
        }

        static float GetNeighborAverage(HeightField Field, float[] ArraySourceHeights, int Column, int Row)
        {
            float Sum = 0f;
            int Count = 0;
            for (int R = Row - 1; R <= Row + 1; R++)
            {
                for (int C = Column - 1; C <= Column + 1; C++)
                {
                    if (Field.Inside(C, R))
                    {
                        Sum += ArraySourceHeights[Field.Index(C, R)];
                        Count++;
                    }
                }
            }
            return Sum / Count;
        }

        Vector4 GetPaint(TerrainStroke Brush)
        {
            switch (Brush)
            {
                case TerrainStroke.Grass:
                    return Vector4.UnitX;

                case TerrainStroke.Dirt:
                    return Vector4.UnitY;

                case TerrainStroke.Rock:
                    return Vector4.UnitZ;

                case TerrainStroke.Snow:
                    return Vector4.UnitW;

                default:
                    return Mix;
            }
        }
    }
}
