using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Replaces the global weather with a preset, as the Environment page's global weather does. Authored weather zones still apply
    // inside their bounds.
    public class SetWeatherTrigger : WorldTrigger
    {
        private WorldWeather.Presets _Weather;

        public SetWeatherTrigger(WorldLogic Logic)
            : base(Logic, "Set weather", new string[] { "Run" }, new string[] { "Done" })
        {
            _Weather = WorldWeather.Presets.LightRain;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(System.Convert.ToByte(_Weather));
        }

        public override void Load(BinaryReader BR)
        {
            _Weather = System.Enum.GetValues<WorldWeather.Presets>()[BR.ReadByte()];
        }

        public override void Update(int Index)
        {
            Logic.SetGlobalWeather(_Weather);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            SetWeatherTrigger NewTrigger = new SetWeatherTrigger(Logic);
            NewTrigger._Weather = _Weather;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Weather"),
        DescriptionAttribute("The weather the world changes to outside authored weather zones."),
        DefaultValueAttribute(WorldWeather.Presets.LightRain)]
        public WorldWeather.Presets Weather
        {
            get
            {
                return _Weather;
            }
            set
            {
                _Weather = value;
            }
        }

        #endregion
    }
}
