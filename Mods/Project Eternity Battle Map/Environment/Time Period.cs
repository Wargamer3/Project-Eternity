using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class TimePeriod
    {
        public enum WeatherTypes
        {
            Regular,
            Windy,
            SomeClouds,
            Cloudy,
            SmallRain,
            HeavyRain,
            Thunderstorm,
            LightSnow,
            HeavySnow,
            Sandstorm,
            HeatWave,
            Starfall,
            Distortion,
            CherryBlosom,
            FallingLeaves,
            Fireflies,
            Minovsky,
            Getter,
        }

        public enum SkyTypes { Disabled, Regular, Arctic, Warm, }
        public enum VisibilityTypes { Regular, FogOfWar }
        public enum ZoneUsages { Global, Relative, Absolute }


        public string Name;

        public double TimeStart;
        public double DayStart;

        public WeatherTypes WeatherType;
        public ZoneUsages WeatherUsage;
        public SkyTypes SkyType;
        public ZoneUsages SkyUsage;
        public VisibilityTypes VisibilityType;
        public ZoneUsages VisibilityUsage;

        public ZoneUsages WindUsage;
        public float WindSpeed;
        public float WindDirection;

        public float TransitionStartLength;
        public float TransitionEndLength;
        public float CrossfadeLength;

        // The weather's values, which SetWeather fills from the weather type and an editor can then change one by one.
        // How much of the sky the cloud layer covers, from 0 to 1.
        public float CloudCover;
        // How dark a storm makes the clouds and the sky under them, from 0 to 1.
        public float CloudDarkness;
        // The cloud layer's height above sea level, in metres.
        public float CloudHeight;
        // How hard rain falls, from 0 to 1.
        public float Rain;
        // How hard snow falls, from 0 to 1.
        public float Snow;
        // How thick the fog is, from 0 to 1.
        public float FogDensity;
        // Lightning strikes a minute.
        public float LightningRate;
        public string PassiveSkillPath;
        public BaseAutomaticSkill PassiveSkill;

        public TimePeriod(string Name)
        {
            this.Name = Name;

            TimeStart = 0;
            DayStart = 0;

            PassiveSkillPath = "None";

            WeatherType = WeatherTypes.Regular;
            SkyType = SkyTypes.Regular;
            VisibilityType = VisibilityTypes.Regular;

            WindDirection = 0;

            TransitionStartLength = 0;
            TransitionEndLength = 0;
            CrossfadeLength = 0;
            PassiveSkill = null;
            SetWeatherValues();
        }

        public TimePeriod(BinaryReader BR)
        {
            PassiveSkill = null;

            Load(BR);
        }

        public TimePeriod(TimePeriod Copy)
        {
            Name = Copy.Name;

            TimeStart = Copy.TimeStart;
            DayStart = Copy.DayStart;

            PassiveSkillPath = Copy.PassiveSkillPath;
            if (PassiveSkillPath != "None")
            {
                PassiveSkill = new BaseAutomaticSkill("Content/Characters/Skills/" + PassiveSkillPath + ".pecs", PassiveSkillPath, BaseSkillRequirement.DicDefaultRequirement, BaseEffect.DicDefaultEffect, AutomaticSkillTargetType.DicDefaultTarget);
            }

            WeatherType = Copy.WeatherType;
            WeatherUsage = Copy.WeatherUsage;

            SkyType = Copy.SkyType;
            SkyUsage = Copy.SkyUsage;

            VisibilityType = Copy.VisibilityType;
            VisibilityUsage = Copy.VisibilityUsage;

            WindUsage = Copy.WindUsage;
            WindSpeed = Copy.WindSpeed;
            WindDirection = Copy.WindDirection;

            TransitionStartLength = Copy.TransitionStartLength;
            TransitionEndLength = Copy.TransitionEndLength;
            CrossfadeLength = Copy.CrossfadeLength;

            CloudCover = Copy.CloudCover;
            CloudDarkness = Copy.CloudDarkness;
            CloudHeight = Copy.CloudHeight;
            Rain = Copy.Rain;
            Snow = Copy.Snow;
            FogDensity = Copy.FogDensity;
            LightningRate = Copy.LightningRate;
        }

        // Chooses the weather and visibility and gives the period their usual values: cloud, wind, rain, snow, fog and lightning.
        public void SetWeather(WeatherTypes NewWeatherType, VisibilityTypes NewVisibilityType)
        {
            WeatherType = NewWeatherType;
            VisibilityType = NewVisibilityType;
            SetWeatherValues();
        }

        void SetWeatherValues()
        {
            CloudDarkness = 0;
            CloudHeight = 1200;
            Rain = 0;
            Snow = 0;
            LightningRate = 0;
            FogDensity = 0;
            if (VisibilityType == VisibilityTypes.FogOfWar)
            {
                FogDensity = 1;
            }

            switch (WeatherType)
            {
                case WeatherTypes.Windy:
                    CloudCover = 0.38f;
                    WindSpeed = 7;
                    return;

                case WeatherTypes.SomeClouds:
                    CloudCover = 0.48f;
                    WindSpeed = 2.2f;
                    return;

                case WeatherTypes.Cloudy:
                    CloudCover = 0.72f;
                    WindSpeed = 2.2f;
                    return;

                case WeatherTypes.SmallRain:
                    CloudCover = 0.84f;
                    Rain = 0.45f;
                    WindSpeed = 4;
                    return;

                case WeatherTypes.HeavyRain:
                    CloudCover = 0.94f;
                    Rain = 0.8f;
                    WindSpeed = 6;
                    return;

                case WeatherTypes.Thunderstorm:
                    CloudCover = 0.94f;
                    CloudDarkness = 1;
                    Rain = 1;
                    WindSpeed = 9;
                    LightningRate = 6.7f;
                    return;

                case WeatherTypes.LightSnow:
                    CloudCover = 0.72f;
                    Snow = 0.35f;
                    WindSpeed = 4;
                    return;

                case WeatherTypes.HeavySnow:
                    CloudCover = 0.94f;
                    Snow = 1;
                    WindSpeed = 6;
                    return;

                case WeatherTypes.Sandstorm:
                    CloudCover = 0.84f;
                    WindSpeed = 10;
                    return;

                default:
                    CloudCover = 0.22f;
                    WindSpeed = 2.2f;
                    return;
            }
        }

        protected virtual void Load(BinaryReader BR)
        {
            Name = BR.ReadString();

            TimeStart = BR.ReadSingle();
            DayStart = BR.ReadSingle();

            PassiveSkillPath = BR.ReadString();
            if (PassiveSkillPath != "None")
            {
                PassiveSkill = new BaseAutomaticSkill("Content/Characters/Skills/" + PassiveSkillPath + ".pecs", PassiveSkillPath, BaseSkillRequirement.DicDefaultRequirement, BaseEffect.DicDefaultEffect, AutomaticSkillTargetType.DicDefaultTarget);
            }

            WeatherType = (WeatherTypes)BR.ReadByte();
            WeatherUsage = (ZoneUsages)BR.ReadByte();

            SkyType = (SkyTypes)BR.ReadByte();
            SkyUsage = (ZoneUsages)BR.ReadByte();

            VisibilityType = (VisibilityTypes)BR.ReadByte();
            VisibilityUsage = (ZoneUsages)BR.ReadByte();

            WindUsage = (ZoneUsages)BR.ReadByte();
            WindSpeed = BR.ReadSingle();
            WindDirection = BR.ReadSingle();

            TransitionStartLength = BR.ReadSingle();
            TransitionEndLength = BR.ReadSingle();
            CrossfadeLength = BR.ReadSingle();

            CloudCover = BR.ReadSingle();
            CloudDarkness = BR.ReadSingle();
            CloudHeight = BR.ReadSingle();
            Rain = BR.ReadSingle();
            Snow = BR.ReadSingle();
            FogDensity = BR.ReadSingle();
            LightningRate = BR.ReadSingle();
        }

        public virtual void Save(BinaryWriter BW)
        {
            BW.Write(Name);

            BW.Write((float)TimeStart);
            BW.Write((float)DayStart);

            BW.Write(PassiveSkillPath);

            BW.Write((byte)WeatherType);
            BW.Write((byte)WeatherUsage);

            BW.Write((byte)SkyType);
            BW.Write((byte)SkyUsage);

            BW.Write((byte)VisibilityType);
            BW.Write((byte)VisibilityUsage);

            BW.Write((byte)WindUsage);
            BW.Write(WindSpeed);
            BW.Write(WindDirection);

            BW.Write(TransitionStartLength);
            BW.Write(TransitionEndLength);
            BW.Write(CrossfadeLength);

            BW.Write(CloudCover);
            BW.Write(CloudDarkness);
            BW.Write(CloudHeight);
            BW.Write(Rain);
            BW.Write(Snow);
            BW.Write(FogDensity);
            BW.Write(LightningRate);
        }
    }
}
