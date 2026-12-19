using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light where a creature of an encounter stands. Outdoors it comes from the sun, from the moon at night, and none from a new moon.
    // A room under a roof is lit, and a cave under rock is dark. The light and the darkness of spells change it, and so do the lit items creatures carry.
    public static class EncounterLight
    {
        public enum LightLevels : byte { Darkness, Dim, Bright }

        // How far above the creature a floor or a roof must stand to cover it, so the floor under its feet never does.
        private const float CeilingClearance = PracticeMath.UnitsPerMeter;
        // Below the horizon, the sun still lights the sky dimly until it is this far down.
        private const float TwilightSunHeight = -0.12f;
        // The part of the moon's face lit from which moonlight is dim light.
        private const float MoonlightFullness = 0.25f;
        // The distance between the points of a line of sight that are checked for magical darkness.
        private const float SightStepFeet = 1f;

        // The light where the creature stands.
        public static LightLevels GetLightLevel(Skirmish Fight, PlayerCharacter Creature)
        {
            return GetLightLevelAt(Fight, Creature.Position, Creature.SharedMapContex.CurrentMapInfo, GetWorldLightLevel(Creature));
        }

        // The light at the point, in the frame of the map given: the world's light unless magical darkness keeps it out, raised by the lights of a higher rank
        // than the darkness, then lowered to dim light by the spells that dim bright light.
        public static LightLevels GetLightLevelAt(Skirmish Fight, Vector3 Position, MapInfo Frame, LightLevels WorldLight)
        {
            List<EncounterLightSource> ListSource = GetLightSources(Fight);
            int DarknessRank = GetMagicalDarknessRankAt(ListSource, Position, Frame);
            LightLevels Level = WorldLight;
            if (DarknessRank > 0)
            {
                Level = LightLevels.Darkness;
            }

            foreach (EncounterLightSource ActiveSource in ListSource)
            {
                if (ActiveSource.LightChange != SpellLight.LightChanges.ShedsBrightLight || (DarknessRank > 0 && ActiveSource.Rank <= DarknessRank))
                {
                    continue;
                }

                if (ActiveSource.Contains(Position, Frame))
                {
                    Level = LightLevels.Bright;
                }
                else if (Level == LightLevels.Darkness && ActiveSource.ContainsInDimLight(Position, Frame))
                {
                    Level = LightLevels.Dim;
                }
            }

            if (Level == LightLevels.Bright)
            {
                foreach (EncounterLightSource ActiveSource in ListSource)
                {
                    if (ActiveSource.LightChange == SpellLight.LightChanges.DimsBrightLight && ActiveSource.Contains(Position, Frame))
                    {
                        return LightLevels.Dim;
                    }
                }
            }

            return Level;
        }

        // The rank of the strongest magical darkness over the creature. 0 outside every magical darkness.
        public static int GetMagicalDarknessRank(Skirmish Fight, PlayerCharacter Creature)
        {
            return GetMagicalDarknessRankAt(GetLightSources(Fight), Creature.Position, Creature.SharedMapContex.CurrentMapInfo);
        }

        private static int GetMagicalDarknessRankAt(List<EncounterLightSource> ListSource, Vector3 Position, MapInfo Frame)
        {
            int HighestRank = 0;
            foreach (EncounterLightSource ActiveSource in ListSource)
            {
                if (ActiveSource.LightChange == SpellLight.LightChanges.MagicalDarkness && ActiveSource.Rank > HighestRank && ActiveSource.Contains(Position, Frame))
                {
                    HighestRank = ActiveSource.Rank;
                }
            }

            return HighestRank;
        }

        // True when the line of sight from the observer to the target, its ends included, passes through magical darkness that no stronger light lights.
        public static bool HasUnlitMagicalDarknessBetween(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            List<EncounterLightSource> ListSource = GetLightSources(Fight);
            MapInfo Frame = Observer.SharedMapContex.CurrentMapInfo;
            foreach (Vector3 SightPoint in GetSightPoints(Observer, Target))
            {
                if (GetMagicalDarknessRankAt(ListSource, SightPoint, Frame) > 0 && GetLightLevelAt(Fight, SightPoint, Frame, LightLevels.Darkness) == LightLevels.Darkness)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the line of sight from the observer to the target, its ends included, passes through magical darkness through which darkvision sees only concealed targets.
        public static bool HasDarknessConcealingFromDarkvisionBetween(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            List<EncounterLightSource> ListSource = GetLightSources(Fight);
            MapInfo Frame = Observer.SharedMapContex.CurrentMapInfo;
            foreach (Vector3 SightPoint in GetSightPoints(Observer, Target))
            {
                foreach (EncounterLightSource ActiveSource in ListSource)
                {
                    if (ActiveSource.ConcealsFromDarkvision && ActiveSource.Contains(SightPoint, Frame))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The points of the line of sight from the observer to the target, a foot apart, in the observer's frame.
        private static List<Vector3> GetSightPoints(PlayerCharacter Observer, PlayerCharacter Target)
        {
            Vector3 TargetPosition = ChunkOrigin.Rebase(Target.Position, Target.SharedMapContex.CurrentMapInfo, Observer.SharedMapContex.CurrentMapInfo);
            float StepUnits = PracticeMath.ToUnits(SightStepFeet);
            int StepCount = System.Convert.ToInt32(System.MathF.Ceiling(Vector3.Distance(Observer.Position, TargetPosition) / StepUnits));
            List<Vector3> ListSightPoint = new List<Vector3>();
            for (int S = 0; S <= StepCount; S++)
            {
                float Amount = 1f;
                if (StepCount > 0)
                {
                    Amount = S / System.Convert.ToSingle(StepCount);
                }

                ListSightPoint.Add(Vector3.Lerp(Observer.Position, TargetPosition, Amount));
            }

            return ListSightPoint;
        }

        // True when the creature stands in magical darkness through which darkvision sees only concealed targets.
        public static bool IsInDarknessConcealingFromDarkvision(Skirmish Fight, PlayerCharacter Creature)
        {
            foreach (EncounterLightSource ActiveSource in GetLightSources(Fight))
            {
                if (ActiveSource.ConcealsFromDarkvision && ActiveSource.Contains(Creature.Position, Creature.SharedMapContex.CurrentMapInfo))
                {
                    return true;
                }
            }

            return false;
        }

        // The light of the world where the creature stands, without spells. A creature outside the world, such as the body of a dungeon's occupant, stands in bright light.
        public static LightLevels GetWorldLightLevel(PlayerCharacter Creature)
        {
            NavMapGameManager Manager = Creature.SharedMapContex.RootMapContainer;
            if (Manager == null)
            {
                return LightLevels.Bright;
            }

            Vector3 ChunkShift = ChunkOrigin.Shift(Creature.SharedMapContex.CurrentMapInfo);
            float WorldX = Creature.Position.X + ChunkShift.X;
            float WorldZ = Creature.Position.Y + ChunkShift.Z;
            float CeilingHeight = Creature.Position.Z + CeilingClearance;
            if (WeatherDraw.IsUnderBuildingAt(WorldX, WorldZ, CeilingHeight))
            {
                return LightLevels.Bright;
            }

            if (RockCover.IsUnderRockAt(WorldX, WorldZ, CeilingHeight))
            {
                return LightLevels.Darkness;
            }

            return GetSkyLightLevel(Manager.Clock);
        }

        // The light outdoors at the hour of the clock: bright while the sun is up, dim at twilight and under a moon lit enough, dark otherwise.
        public static LightLevels GetSkyLightLevel(WorldClock Clock)
        {
            Vector3 SunDirection = CelestialBodies.GetSunDirection(Clock.Hour);
            if (SunDirection.Y > 0f)
            {
                return LightLevels.Bright;
            }

            if (SunDirection.Y > TwilightSunHeight)
            {
                return LightLevels.Dim;
            }

            if (CelestialBodies.GetMoonDirection(Clock.Day, Clock.Hour).Y > 0f && CelestialBodies.GetMoonFullness(Clock.Day, Clock.Hour) >= MoonlightFullness)
            {
                return LightLevels.Dim;
            }

            return LightLevels.Darkness;
        }

        // The places light and darkness come from on the field: the lasting spells of each creature and the lit items it carries.
        private static List<EncounterLightSource> GetLightSources(Skirmish Fight)
        {
            List<EncounterLightSource> ListSource = new List<EncounterLightSource>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Combatant.ActiveSpells.AddLightSourcesTo(ListSource);
                Combatant.Inventory.AddLightSourcesTo(ListSource);
            }

            return ListSource;
        }
    }
}
