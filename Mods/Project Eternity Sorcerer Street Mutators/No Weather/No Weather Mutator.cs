namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class NoWeatherMutator : SorcererStreetMutator
    {
        public NoWeatherMutator()
            : base("No Weather", "The map loses its weather and the abilities that come with it. Day and night still follow each other.")
        {
        }

        public override void AddToMap(SorcererStreetMap Map)
        {
            Map.Weather.WeatherChoice = MatchWeather.WeatherChoices.None;
        }
    }
}
