using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the planting tree brushes may put a tree: the steepest ground, the height range around a sampled level, clearance from
    // roads and lot doors, lots themselves and the exclusion zones. Counts the sites each rule turned away for the readout.
    sealed class TreeFilters
    {
        // AboveLevel plants only above the sampled level and BelowLevel only below it.
        public enum ElevationModes { Any, AboveLevel, BelowLevel }

        const float SlopeStep = 5f;
        const float AnySlope = 90f;
        // Extra distance a tree keeps from road pieces with Keep roads clear.
        const float RoadMargin = 24f;
        // Distance a tree keeps from a lot's door with Keep doors clear.
        const float DoorClearance = 64f;

        public float MaxSlope = AnySlope;
        public ElevationModes ElevationMode;
        public bool HasLevel;
        public float Level;
        // The next click on the ground samples the level instead of planting.
        public bool Sampling;
        public bool KeepRoadsClear = true;
        public bool KeepDoorsClear = true;
        public bool KeepOutOfLots;
        public readonly List<TreeExclusionZone> ListZones;
        public int SlopeRejections;
        public int ElevationRejections;
        public int ClearanceRejections;

        public TreeFilters()
        {
            ListZones = new List<TreeExclusionZone>();
        }

        public void ResetCounts()
        {
            SlopeRejections = 0;
            ElevationRejections = 0;
            ClearanceRejections = 0;
        }

        // The ground under a site passes the slope and elevation rules.
        public bool AllowsGround(float Height, float SlopeDegrees)
        {
            if (SlopeDegrees > MaxSlope)
            {
                SlopeRejections++;
                return false;
            }
            if (ElevationMode != ElevationModes.Any && HasLevel)
            {
                if ((ElevationMode == ElevationModes.AboveLevel && Height < Level) || (ElevationMode == ElevationModes.BelowLevel && Height > Level))
                {
                    ElevationRejections++;
                    return false;
                }
            }
            return true;
        }

        // The world site is outside the exclusion zones, lot doors and, with Keep out of lots, every lot.
        public bool AllowsSite(Vector2 Site)
        {
            foreach (TreeExclusionZone Zone in ListZones)
            {
                if (Zone.Contains(Site))
                {
                    ClearanceRejections++;
                    return false;
                }
            }

            LotWorld Lots = WorldStream.Lots;
            if (Lots == null || (!KeepDoorsClear && !KeepOutOfLots))
            {
                return true;
            }
            foreach (BuildingZone Lot in Lots.Lots)
            {
                if (KeepDoorsClear)
                {
                    double DoorX = Lot.OriginX + Lot.Door.X - Site.X;
                    double DoorY = Lot.OriginY + Lot.Door.Y - Site.Y;
                    if (DoorX * DoorX + DoorY * DoorY <= DoorClearance * DoorClearance)
                    {
                        ClearanceRejections++;
                        return false;
                    }
                }
                if (KeepOutOfLots && Lot.ContainsWorld(Site.X, Site.Y))
                {
                    ClearanceRejections++;
                    return false;
                }
            }
            return true;
        }

        // How much wider road pieces count when a tree's clearance is tested.
        public float GetRoadMargin()
        {
            if (KeepRoadsClear)
            {
                return RoadMargin;
            }
            return 0f;
        }

        public void CountClearanceRejection()
        {
            ClearanceRejections++;
        }

        public void ChangeMaxSlope(int Step)
        {
            MaxSlope = Math.Clamp(MaxSlope + Step * SlopeStep, SlopeStep, AnySlope);
        }

        public void CycleElevationMode()
        {
            switch (ElevationMode)
            {
                case ElevationModes.Any:
                    ElevationMode = ElevationModes.AboveLevel;
                    break;

                case ElevationModes.AboveLevel:
                    ElevationMode = ElevationModes.BelowLevel;
                    break;

                default:
                    ElevationMode = ElevationModes.Any;
                    break;
            }
        }

        public void SetLevel(float Height)
        {
            HasLevel = true;
            Level = Height;
            Sampling = false;
        }

        // Removes the zone under the site, or adds one there with the brush radius. Returns the status line.
        public string ToggleZone(Vector2 Site, float Radius)
        {
            for (int Z = 0; Z < ListZones.Count; Z++)
            {
                if (ListZones[Z].Contains(Site))
                {
                    ListZones.RemoveAt(Z);
                    return "Exclusion zone removed.";
                }
            }
            ListZones.Add(new TreeExclusionZone(Site, Radius));
            return "Exclusion zone added. Trees stay out of it for this session.";
        }

        public string GetSlopeLabel()
        {
            if (MaxSlope >= AnySlope)
            {
                return "Any slope";
            }
            return "Slope to " + MaxSlope.ToString("0");
        }

        public string GetElevationLabel()
        {
            if (Sampling)
            {
                return "Click to sample";
            }
            string LevelText = "no level";
            if (HasLevel)
            {
                LevelText = Level.ToString("0");
            }
            switch (ElevationMode)
            {
                case ElevationModes.AboveLevel:
                    return "Above " + LevelText;

                case ElevationModes.BelowLevel:
                    return "Below " + LevelText;

                default:
                    return "Any height";
            }
        }

        // The zones as red rings on the ground.
        public void DrawZones(CustomSpriteBatch Batch, EditorRing Ring)
        {
            foreach (TreeExclusionZone Zone in ListZones)
            {
                float Height;
                if (PathReadout.SampleGround(Zone.Center, out Height))
                {
                    Ring.Draw(Batch, new Vector3(Zone.Center.X, Height, Zone.Center.Y), Zone.Radius, Color.OrangeRed);
                }
            }
        }
    }
}
