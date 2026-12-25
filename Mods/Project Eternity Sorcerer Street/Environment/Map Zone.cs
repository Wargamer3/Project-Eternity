using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class MapZoneSorcererStreet : MapZone
    {
        private static readonly PassiveSkillSource SkillChains = new PassiveSkillSource("SorcererStreet/Skill Chains", "Content/Sorcerer Street/Skill Chains/", ".pesc");

        private readonly SorcererStreetMap Map;
        private readonly Dictionary<TimePeriod, WeatherAbility> DicWeatherAbilityByTimePeriod;

        public MapZoneSorcererStreet(SorcererStreetMap Map, ZoneShape.ZoneShapeTypes ZoneShapeType)
            : base(ZoneShapeType, SkillChains)
        {
            this.Map = Map;
            DicWeatherAbilityByTimePeriod = new Dictionary<TimePeriod, WeatherAbility>();
        }

        public MapZoneSorcererStreet(BinaryReader BR, SorcererStreetMap Map)
            : base(BR, SkillChains)
        {
            this.Map = Map;
            DicWeatherAbilityByTimePeriod = new Dictionary<TimePeriod, WeatherAbility>();

            UpdateOverlayTypeOfSky();
            UpdateOverlayWeater();
            UpdateOverlayVisibility();
        }

        public MapZoneSorcererStreet(MapZoneSorcererStreet Copy)
            : base(Copy)
        {
            Map = Copy.Map;
            DicWeatherAbilityByTimePeriod = new Dictionary<TimePeriod, WeatherAbility>();

            UpdateOverlayTypeOfSky();
            UpdateOverlayWeater();
            UpdateOverlayVisibility();
        }

        public override void OnNewPlayerPhase()
        {
            //A full zone comes after the global one, so it replaces its ability.
            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Full)
            {
                Map.ActiveWeatherAbility = GetWeatherAbility(CurrentTimePeriod);
            }
        }

        private WeatherAbility GetWeatherAbility(TimePeriod AbilityTimePeriod)
        {
            if (AbilityTimePeriod.PassiveSkillPath == PassiveSkillSource.NoSkill || !Map.Weather.IsBoardWeatherUsed(AbilityTimePeriod))
            {
                return null;
            }

            if (!DicWeatherAbilityByTimePeriod.ContainsKey(AbilityTimePeriod))
            {
                string SkillChainPath = PassiveSkills.GetFilePath(AbilityTimePeriod.PassiveSkillPath);
                DicWeatherAbilityByTimePeriod.Add(AbilityTimePeriod, new WeatherAbility(AbilityTimePeriod, SkillChainPath, Map.SorcererStreetParams));
            }

            return DicWeatherAbilityByTimePeriod[AbilityTimePeriod];
        }

        protected override void UpdateOverlayTypeOfSky()
        {
            switch (CurrentTimePeriod.SkyType)
            {
                case TimePeriod.SkyTypes.Disabled:
                    OverlayTypeOfSky = null;
                    TimeOfDayColor = Color.Transparent;
                    break;

                case TimePeriod.SkyTypes.Regular:
                    OverlayTypeOfSky = new DayNightCycleColorOnly(Map, this);
                    break;
            }
        }

        protected override void UpdateOverlayWeater()
        {
            switch (CurrentTimePeriod.WeatherType)
            {
                // Draws the squares of a 2D board. BoardWeather shows the weather itself on every kind of board.
                default:
                    OverlayWeather = new DefaultWeather(Map, Shape);
                    break;
            }
        }

        protected override void UpdateOverlayVisibility()
        {
            switch (CurrentTimePeriod.VisibilityType)
            {
                case TimePeriod.VisibilityTypes.Regular:
                    OverlayVisibility = null;
                    break;
            }
        }

        public override MapZone Copy()
        {
            return new MapZoneSorcererStreet(this);
        }
    }
}
